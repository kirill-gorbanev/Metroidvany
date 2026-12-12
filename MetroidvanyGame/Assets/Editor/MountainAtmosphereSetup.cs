using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Fortress.Rendering;

namespace Fortress.EditorTools
{
    /// <summary>«Атмосфера (слои)» в «Горе 01»: объект с <see cref="MountainAtmosphere"/> и его ссылками (солнце, готовые
    /// текстуры HDRP). Уровни слоёв, уже выставленные в сцене, не трогает — только досоздаёт и чинит ссылки.</summary>
    public static class MountainAtmosphereSetup
    {
        public const string ObjName = "Атмосфера (слои)";
        const string CloudMapPath = "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/Texture/DefaultCloudMap.png";
        const string MatDir = "Assets/Location/Mountain/Materials";

        [MenuItem("Fortress/Mountain/Atmosphere (слои: свет, туман, пост, снег, ветер)")]
        public static void Menu() { Debug.Log(Place()); }

        public static string Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[Atmo] выйди из Play";
            var go = GameObject.Find(ObjName);
            bool created = !go;
            if (created) go = new GameObject(ObjName);
            var a = go.GetComponent<MountainAtmosphere>();
            if (!a) { a = go.AddComponent<MountainAtmosphere>(); a.lightSky = MountainAtmosphere.Level.High; }
            if (!go.GetComponent<MountainDevicePreset>()) go.AddComponent<MountainDevicePreset>();   // пресет «Слабое устройство» рядом со слоями
            if (!a.sun) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { a.sun = l; break; }
            a.cloudMap = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudMapPath);
            a.flakeMaterial = ParticleMat("Снежинка", 0.95f, new Vector2(0.5f, 1.4f));
            a.driftMaterial = ParticleMat("Позёмка", 0.8f, new Vector2(0.3f, 1.0f));
            a.cloudPuffMaterial = CloudMat();
            a.frostMaterial = FrostMat();
            EditorUtility.SetDirty(a);
            a.Apply();
            EditorSceneManager.MarkSceneDirty(go.scene);
            return $"[Atmo] {(created ? "создан" : "обновлён")} «{ObjName}»: солнце {(a.sun ? a.sun.name : "нет")}, облака {(a.cloudMap ? "есть" : "НЕТ")}, свет {a.lightSky}";
        }

        /// <summary>Материал клубов облаков ниже вершины (Fortress/CloudPuff) с текстурой клуба из шума.</summary>
        /// <summary>Иней на камере (Fortress/FrostScreen) на текстурах ассета автора «Frost Effect» (Assets/Frost, в git не лежит);
        /// нет ассета — материал без текстур, слой сам выключится.</summary>
        static Material FrostMat()
        {
            string path = $"{MatDir}/Иней.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Fortress/FrostScreen");
            if (!m) { m = new Material(sh) { name = "Иней" }; AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetTexture("_BlendTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Frost/Ice.tga"));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Frost/Ice_N.tga"));
            EditorUtility.SetDirty(m);
            return m;
        }

        public static bool PuffRebuild;
        static Material CloudMat()
        {
            string path = $"{MatDir}/Облако.mat", tp = "Assets/Location/Mountain/Textures/T_CloudPuff.png";
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>(tp) || PuffRebuild)
            {
                System.IO.File.WriteAllBytes(tp, PuffTexture(256).EncodeToPNG());
                AssetDatabase.ImportAsset(tp);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tp);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.sRGBTexture = false; ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Fortress/CloudPuff");
            if (!m) { m = new Material(sh) { name = "Облако" }; AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
            m.SetColor("_Lit", new Color(1.0f, 0.97f, 0.92f)); m.SetColor("_Shade", new Color(0.62f, 0.68f, 0.80f));   // верх на солнце / складки в тени
            m.SetFloat("_SoftDepth", 4f); m.SetVector("_NearFade", new Vector4(2f, 10f, 0f, 0f));
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Клуб «цветная капуста»: плоское основание и 9 круглых шапок сверху, край изъеден шумом.
        /// r — плотность, g — светотень (верх и левый край к солнцу светлее, складки между шапками темнее), a — прозрачность с чётким краем.</summary>
        static Texture2D PuffTexture(int n)
        {
            var rnd = new System.Random(7);
            var blobs = new System.Collections.Generic.List<Vector3> { new Vector3(0f, -0.25f, 0.55f) };   // (x, y, радиус); основание
            for (int k = 0; k < 9; k++)
            {
                float x = (float)rnd.NextDouble() * 1.1f - 0.55f, r = 0.2f + (float)rnd.NextDouble() * 0.22f;
                float y = -0.15f + (0.55f - Mathf.Abs(x)) * 0.6f + (float)rnd.NextDouble() * 0.15f;
                blobs.Add(new Vector3(x, y, r));
            }
            float D(float u, float v)
            {
                float d = 0f;
                foreach (var b in blobs) { float q = Mathf.Sqrt((u - b.x) * (u - b.x) + (v - b.y) * (v - b.y) * (v < -0.25f ? 3.5f : 1f)) / b.z; d = Mathf.Max(d, 1f - q * q); }   // гладкая шапка: без «пупка» в центре
                float f = 0f, amp = 0.5f, fr = 3f;
                for (int o = 0; o < 4; o++) { f += amp * Mathf.PerlinNoise(u * fr + 11.7f + o * 31f, v * fr + 3.3f + o * 17f); amp *= 0.5f; fr *= 2.1f; }
                return d + (f - 0.47f) * 0.35f;
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
            var px = new Color[n * n];
            float e = 2.5f / n;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float d = D(u, v);
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.98f, 0.78f, Mathf.Sqrt(u * u + v * v)));   // к краю квадрата — ноль, без прямых обрезов
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.4f, d)) * edge;   // край мягкий, клуб плотнеет к середине
                    float grad = (D(u - e * 0.6f, v + e) - d) / e;                 // к солнцу (вверх-влево) плотность растёт → там тень, иначе свет
                    float lit = Mathf.Clamp01(0.62f - grad * 0.09f + v * 0.25f - Mathf.Clamp01(d - 0.35f) * 0.35f);
                    px[y * n + x] = new Color(Mathf.Clamp01(d), lit, 0f, Mathf.Clamp01(a));
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        /// <summary>Материал частиц атмосферы (Fortress/SnowFlake) с мягкой точкой из встроенных ресурсов Unity.</summary>
        static Material ParticleMat(string name, float brightness, Vector2 nearFade)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Fortress/SnowFlake");
            if (!m) { m = new Material(sh) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetTexture("_MainTex", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            m.SetFloat("_Brightness", brightness);
            m.SetVector("_NearFade", new Vector4(nearFade.x, nearFade.y, 0f, 0f));
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
