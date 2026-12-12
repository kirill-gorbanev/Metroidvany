using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>ПЕРСОНАЛ МЕДПУНКТА — современные люди: «Doctor» (бирюзовая форма, белый халат) и «Construction Worker» (светоотражающий жилет, каска)
    /// от vinish.dev, CC BY 4.0 (https://vinish.dev/free-3d-models/people; указано в CREDITS.md). GLB → FBX Блендером (blender/people/convert_glb.py:
    /// без заглушки Icosphere, текстуры в Textures, цвета в *.mats.json). Здесь: материалы HDRP по json, префаб с аниматором (петля Idle).</summary>
    public static class MedicBuilder
    {
        const string Dir = "Assets/Characters/Medics/";
        public static readonly string[] Names = { "doctor", "construction-worker" };

        [System.Serializable] class Mat { public float[] color, tint; public float rough, metal; public string @base, normal; }

        static Texture2D Tex(string n, bool normal)
        {
            string p = Dir + "Textures/" + n; var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) return null;
            bool ch = false;
            if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ch = true; }
            if (ch) ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        [MenuItem("Fortress/Characters/Build Medics (врач, спасатель)")]
        public static void BuildMenu() { Debug.Log(Build()); }

        public static string Build()
        {
            AssetDatabase.Refresh(); string log = "";
            foreach (var n in Names)
            {
                string fbx = Dir + n + ".fbx";
                var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                if (imp == null) { log += $"нет {fbx}; "; continue; }
                var clips = imp.defaultClipAnimations; foreach (var c in clips) c.loopTime = true; imp.clipAnimations = clips; imp.SaveAndReimport();

                var js = new Dictionary<string, Mat>();
                string json = File.ReadAllText(fbx + ".mats.json");
                // JsonUtility не читает словари — разбираем вручную по ключам
                var raw = MiniJson(json);
                var mats = new Dictionary<string, Material>();
                foreach (var kv in raw)
                {
                    var m = kv.Value; Color c = m.color != null && m.color.Length >= 3 ? new Color(m.color[0], m.color[1], m.color[2]) : Color.white;
                    if (m.tint != null && m.tint.Length >= 3) c = new Color(m.tint[0], m.tint[1], m.tint[2]);
                    string mp = Dir + "Materials/" + n + "_" + kv.Key + ".mat";
                    if (!AssetDatabase.IsValidFolder(Dir + "Materials")) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
                    if (!mat)
                    {
                        mat = Fortress.Rendering.FortRender.NewLit(c, 1f - m.rough, n + "_" + kv.Key);
                        if (!string.IsNullOrEmpty(m.@base)) { mat.SetTexture("_BaseColorMap", Tex(m.@base, false)); }
                        if (!string.IsNullOrEmpty(m.normal)) mat.SetTexture("_NormalMap", Tex(m.normal, true));
                        mat.SetFloat("_Metallic", m.metal); mat.SetFloat("_Smoothness", 1f - m.rough);
                        AssetDatabase.CreateAsset(mat, mp); Fortress.Rendering.FortRender.Validate(mat);
                    }
                    mats[kv.Key] = mat;
                }
                foreach (var kv in mats) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);     // материалы модели — наши (HDRP, цвета и текстуры из glb)
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; imp.SaveAndReimport();
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(src); g.name = "Medic_" + n;
                // порядок слотов рендерера = порядок материалов меша в Блендере (convert_glb.py пишет *.slots.txt): по нему и ставим наши
                var order = new List<string>(File.ReadAllLines(fbx + ".slots.txt"));
                foreach (var r in g.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) { string key = i < order.Count ? order[i] : ms[i] ? ms[i].name : ""; if (mats.TryGetValue(key, out var mm)) ms[i] = mm; }
                    r.sharedMaterials = ms;
                }
                AnimationClip idle = null; foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx)) if (o is AnimationClip ac && !ac.name.StartsWith("__preview__")) idle = ac;     // в FBX одна запись — Idle из glb (Блендер называет её «Scene»)
                if (idle != null)
                {
                    string cp = Dir + "Medic_" + n + ".controller"; AssetDatabase.DeleteAsset(cp);
                    var ctl = AnimatorController.CreateAnimatorControllerAtPath(cp);
                    var st = ctl.layers[0].stateMachine.AddState("Idle"); st.motion = idle; ctl.layers[0].stateMachine.defaultState = st;
                    var an = g.GetComponentInChildren<Animator>(); if (an) { an.runtimeAnimatorController = ctl; an.applyRootMotion = false; }
                }
                string pp = Dir + "Medic_" + n + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(g, pp); Object.DestroyImmediate(g);
                log += $"{n}: материалов {mats.Count}, Idle {(idle != null ? idle.length.ToString("F2") + " с" : "нет")}; ";
            }
            AssetDatabase.SaveAssets();
            return "[Medics] " + log;
        }

        // минимальный разбор {"имя": {"color":[...], "rough":x, "metal":y, "base":"f.png", "normal":"f.png", "tint":[...]}}
        static Dictionary<string, Mat> MiniJson(string s)
        {
            var res = new Dictionary<string, Mat>();
            int i = s.IndexOf('{') + 1;
            while (true)
            {
                int q1 = s.IndexOf('"', i); if (q1 < 0) break; int q2 = s.IndexOf('"', q1 + 1); string name = s.Substring(q1 + 1, q2 - q1 - 1);
                int b1 = s.IndexOf('{', q2); int b2 = s.IndexOf('}', b1); if (b1 < 0 || b2 < 0) break;
                string body = s.Substring(b1, b2 - b1 + 1);
                res[name] = JsonUtility.FromJson<Mat>(body.Replace("\"base\"", "\"base\"")); i = b2 + 1;
                if (s.IndexOf('"', i) < 0) break;
            }
            return res;
        }
    }
}
