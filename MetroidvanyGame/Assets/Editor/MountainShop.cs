using System.Collections.Generic;
using System.IO;
using Fortress.Platformer;
using Fortress.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>СПАСАТЕЛЬНЫЙ МЕДПУНКТ у калитки (автор 2026-12-12: «нужен мед центр спасательный — работает и с роботами, и с альпинистами, профи;
    /// средневековый домик не годится — качай нормальную модель»). Модули Quaternius Modular Sci-Fi MegaKit (CC0, Standard) в Assets/Kits/QSciFi:
    /// белый пластик, окно-витрина, дверной проём. Масштаб здания Scale = 0.4: герой 0.55 м, тело 1 м, калитка 0.63 м — дверь 1.6 м, этаж 2 м
    /// (раньше стены 3 м и дверь 2 м были вчетверо больше героя). Маршрут и карта не меняются. Стоит за калиткой, фасадом к ней.</summary>
    public static class MountainShop
    {
        public const string Root = "Гора: медпункт (приёмная тел)";
        const string K = "Assets/Kits/QSciFi/", PricePath = "Assets/Location/Mountain/BodyPrice_Treatment.asset";
        public static float Scale = 0.4f, GateGap = 2.0f, ZoneDepth = 1.8f;

        // ---------- материалы по именам из FBX ----------
        static Texture2D Tex(string n, bool normal = false, bool srgb = true)
        {
            string p = K + "Textures/" + n; var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti != null) { bool ch = false; if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ch = true; } if (ti.sRGBTexture != srgb && !normal) { ti.sRGBTexture = srgb; ch = true; } if (ch) ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        /// <summary>HDRP-маска из ORM Quaternius: R=металл (B), G=окклюзия (R), B=0, A=гладкость (1−G).</summary>
        static Texture2D Mask(string trim)
        {
            string mp = K + "Textures/" + trim + "_Mask.png";
            if (!File.Exists(mp))
            {
                var src = Tex(trim + "_ORM.png", false, false); if (!src) return null;
                string sp = K + "Textures/" + trim + "_ORM.png";
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(File.ReadAllBytes(sp));
                var px = t.GetPixels32();
                for (int i = 0; i < px.Length; i++) { var c = px[i]; px[i] = new Color32(c.b, c.r, 0, (byte)(255 - c.g)); }
                t.SetPixels32(px); File.WriteAllBytes(mp, t.EncodeToPNG()); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(mp);
            }
            var ti = (TextureImporter)AssetImporter.GetAtPath(mp); if (ti.sRGBTexture) { ti.sRGBTexture = false; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(mp);
        }
        static Material Lit(string name, string trim, Color tint, bool detail = true)
        {
            string p = K + "Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m) { FortRender.SetDoubleSided(m, true); FortRender.Validate(m); return m; }
            if (!AssetDatabase.IsValidFolder(K + "Materials")) AssetDatabase.CreateFolder(K.TrimEnd('/'), "Materials");
            m = FortRender.NewLit(tint, 0.5f, name);
            m.SetTexture("_BaseColorMap", Tex(trim + "_BaseColor.png"));
            m.SetTexture("_NormalMap", Tex(trim + "_Normal.png", true));
            var mk = Mask(trim); if (mk) m.SetTexture("_MaskMap", mk);
            m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 1f); m.SetFloat("_AORemapMin", 0f); m.SetFloat("_AORemapMax", 1f);
            m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 1f);
            FortRender.SetDoubleSided(m, true); AssetDatabase.CreateAsset(m, p); FortRender.Validate(m); return m;
        }
        static Material Flat(string name, Color c, float smooth, Color? emit = null, bool glass = false)
        {
            string p = K + "Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m) { FortRender.SetDoubleSided(m, true); FortRender.Validate(m); return m; }
            if (!AssetDatabase.IsValidFolder(K + "Materials")) AssetDatabase.CreateFolder(K.TrimEnd('/'), "Materials");
            m = FortRender.NewLit(c, smooth, name);
            if (emit.HasValue) { m.SetColor("_EmissiveColor", emit.Value); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            FortRender.SetDoubleSided(m, true); if (glass) FortRender.SetTransparent(m, true);
            AssetDatabase.CreateAsset(m, p); FortRender.Validate(m); return m;
        }
        static Dictionary<string, Material> Mats()
        {
            var t1 = Lit("QS_Trim_01", "T_Trim_01", Color.white); var t2 = Lit("QS_Trim_02", "T_Trim_02", Color.white);
            var t3 = Lit("QS_Trim_03", "T_Trim_03", Color.white); var pad = Lit("QS_Padded", "T_PaddedWall", Color.white);
            var white = Flat("QS_DecalWhite", new Color(0.92f, 0.95f, 0.95f), 0.3f, new Color(0.6f, 0.65f, 0.65f) * 2f);
            var red = Flat("QS_DecalRed", new Color(0.8f, 0.08f, 0.06f), 0.3f, new Color(0.8f, 0.08f, 0.06f) * 2f);
            var d = new Dictionary<string, Material>
            {
                ["MI_Trim_01"] = t1, ["MI_Trim_01_Floor"] = t1, ["MI_Trim_02"] = t2, ["MI_Trim_02_Variation"] = t2, ["MI_Trim_03"] = t3,
                ["MI_Trim_03_Dark"] = Flat("QS_Dark", new Color(0.12f, 0.13f, 0.15f), 0.5f), ["MI_Trim_03_Cables"] = t3, ["MI_PaddedWall"] = pad,
                ["M_Decal_White"] = white, ["MI_Decal_Red"] = red, ["MI_Decal_Grey"] = Flat("QS_DecalGrey", new Color(0.5f, 0.52f, 0.54f), 0.3f),
                ["M_Decal_Screen"] = Flat("QS_Screen", new Color(0.1f, 0.5f, 0.35f), 0.6f, new Color(0.2f, 1f, 0.6f) * 2f),
                ["MI_Props_Batch2"] = Lit("QS_Props2", "T_Props_Batch2", Color.white), ["MI_Props_Crates"] = Lit("QS_Props1", "T_Props_Batch1", Color.white),
                ["M_Light"] = Flat("QS_Light", Color.white, 0.5f, Color.white * 6f), ["M_Black"] = Flat("QS_Black", new Color(0.03f, 0.03f, 0.03f), 0.4f),
                ["M_Glass"] = Flat("QS_Glass", new Color(0.55f, 0.8f, 0.9f, 0.25f), 0.95f, null, true),
            };
            return d;
        }

        static GameObject Piece(Dictionary<string, Material> mats, string model, Transform parent, string name, Vector3 lp, float yaw, bool collider = true, float pitch = 0f)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(K + "Models/" + model + ".fbx"), parent);
            g.name = name; g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] && mats.TryGetValue(ms[i].name, out var m)) ms[i] = m;
                r.sharedMaterials = ms;
                if (collider && r.GetComponent<MeshFilter>() && r.GetComponent<Collider>() == null && !ms[0].name.Contains("Glass") && !ms[0].name.Contains("Decal")) r.gameObject.AddComponent<MeshCollider>();
            }
            return g;
        }

        static void Prop(Dictionary<string, Material> mats, string model, Transform parent, Vector3 lp, float yaw)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(K + "Essentials/Models/" + model + ".fbx"), parent);
            g.name = model; g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] && mats.TryGetValue(ms[i].name, out var m)) ms[i] = m; r.sharedMaterials = ms; }
        }

        [MenuItem("Fortress/Mountain/Build Body Shop (медпункт, приёмная тел)")]
        public static void BuildMenu() { Debug.Log(Build()); }

        public static string Build()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Shop] нет террейна";
            GameObject gate = null;
            foreach (var t in Object.FindObjectsByType<PfClimberGate>(FindObjectsInactive.Include)) gate = t.gameObject;
            var hero = GameObject.Find("HeroArm2"); if (!gate || !hero) return "[Shop] нет калитки или героя";
            foreach (var n in new[] { Root, "Гора: приёмная тел" }) { var old = GameObject.Find(n); if (old) Object.DestroyImmediate(old); }
            var mats = Mats();

            Vector3 G = gate.transform.position; G.y = 0f; Vector3 Cc = hero.transform.position; Cc.y = 0f;
            Vector3 outward = (G - Cc).normalized, toGate = -outward;
            float frontHalf = 4f * Scale;                                        // от центра здания до фасада (z-полуразмер 4 модуля-метра)
            Quaternion fq0 = Quaternion.LookRotation(toGate, Vector3.up);
            // дверной проём (локальный x = +2 м набора) — на оси калитки: выйти из калитки — прямо ко входу
            Vector3 centre = G + outward * (GateGap + frontHalf) - fq0 * Vector3.right * (2f * Scale);
            float Hgt(Vector3 p) => terrain.SampleHeight(p) + terrain.transform.position.y;
            float lo = 1e9f, hi = -1e9f;
            Quaternion fq = Quaternion.LookRotation(toGate, Vector3.up);
            for (float ix = -3.4f; ix <= 3.4f; ix += 0.2f) for (float iz = -1.8f; iz <= 1.8f; iz += 0.2f) { float h = Hgt(centre + fq * new Vector3(ix, 0, iz)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            centre.y = hi + 0.01f;          // пол выше самой высокой точки рельефа под зданием (раньше бугры торчали сквозь пол)

            var shopRoot = new GameObject(Root).transform;
            shopRoot.SetPositionAndRotation(centre, Quaternion.LookRotation(toGate, Vector3.up));   // локальный +z — к калитке
            var bld = new GameObject("здание").transform; bld.SetParent(shopRoot, false); bld.localScale = Vector3.one * Scale;

            // сетка 4 м × 4 м (в метрах набора): 4 клетки по x, 2 по z; фасад на z = +4
            float[] xs = { -6f, -2f, 2f, 6f }; float[] zs = { -2f, 2f };
            foreach (float x in xs) foreach (float z in zs)
            {
                Piece(mats, "Platforms/Platform_Metal", bld, "пол", new Vector3(x, 0.02f, z), 0f);
                Piece(mats, "Platforms/Platform_Simple", bld, "потолок", new Vector3(x, 5.06f, z), 0f, false, 180f);
            }
            // углы: (знак x, знак z) → поворот; угловой модуль стоит на углу клетки (+x и −z рёбра при повороте 0)
            void Corner(float x, float z, float yaw)
            {
                Piece(mats, "Walls/WallAstra_Corner_Square_Outer", bld, "угол", new Vector3(x, 0, z), yaw);
                Piece(mats, "Walls/TopPlastic_Corner_Outer", bld, "угол верх", new Vector3(x, 0, z), yaw, false);
            }
            foreach (float z in zs)
            {
                Piece(mats, "Walls/WallAstra_Straight", bld, "стена справа", new Vector3(6f, 0, z), 0f);
                Piece(mats, "Walls/TopPlastic_Straight", bld, "стена справа верх", new Vector3(6f, 0, z), 0f, false);
                Piece(mats, "Walls/WallAstra_Straight", bld, "стена слева", new Vector3(-6f, 0, z), 180f);
                Piece(mats, "Walls/TopPlastic_Straight", bld, "стена слева верх", new Vector3(-6f, 0, z), 180f, false);
            }
            // задняя стена (z = −4): два модуля
            foreach (float x in new[] { -6f, -2f, 2f, 6f })
            {
                Piece(mats, "Walls/WallAstra_Straight", bld, "задняя стена", new Vector3(x, 0, -2f), 90f);
                Piece(mats, "Walls/TopPlastic_Straight", bld, "задняя стена верх", new Vector3(x, 0, -2f), 90f, false);
            }
            // фасад (z = +4): слева витрина, справа дверной проём
            Piece(mats, "Walls/WallAstra_Straight_Window", bld, "фасад: витрина", new Vector3(-2f, 0, 2f), -90f);
            Piece(mats, "Walls/TopWindow_Straight", bld, "фасад: витрина верх", new Vector3(-2f, 0, 2f), -90f, false);
            foreach (float x in new[] { -6f, 6f })
            {
                Piece(mats, "Walls/WallAstra_Straight", bld, "фасад: боковой модуль", new Vector3(x, 0, 2f), -90f);
                Piece(mats, "Walls/TopPlastic_Straight", bld, "фасад: боковой модуль верх", new Vector3(x, 0, 2f), -90f, false);
            }
            Piece(mats, "Platforms/Door_Frame_Square", bld, "фасад: вход", new Vector3(2f, 0, 4f), 0f);

            // угловые столбы: стены-листы сходятся клином, в стыке была щель
            foreach (float cx in new[] { -8f, 8f }) foreach (float cz in new[] { -4f, 4f })
                Piece(mats, "Columns/Column_Round", bld, "угловой столб", new Vector3(cx, 0, cz), 0f);
            // начинка: приёмная стойка за витриной, аптечки, шкафы, стеллаж (готовые модели Sci-Fi Essentials, тот же набор текстур)
            Prop(mats, "Prop_Desk_Medium", bld, new Vector3(-2f, 0, 2.9f), 0f);
            Prop(mats, "Prop_HealthPack", bld, new Vector3(-2.8f, 0.94f, 2.9f), 0f);
            Prop(mats, "Prop_HealthPack", bld, new Vector3(-1.6f, 0.94f, 2.9f), 20f);
            Prop(mats, "Prop_HealthPack_Tube", bld, new Vector3(-2.2f, 0.94f, 3.1f), 0f);
            foreach (float x in new[] { -6.2f, -4.9f, 0.6f, 1.9f }) Prop(mats, "Prop_Locker", bld, new Vector3(x, 0, -3.6f), 0f);
            Prop(mats, "Prop_Shelves_WideShort", bld, new Vector3(7.5f, 0, 0f), -90f);
            Prop(mats, "Prop_Shelves_WideShort", bld, new Vector3(7.5f, 0, -2.5f), -90f);

            // зона сдачи — вне масштаба здания (метры мира): коробка перед витриной
            var zo = new GameObject("зона сдачи"); zo.transform.SetParent(shopRoot, false);
            zo.transform.localPosition = new Vector3(0f, 0f, frontHalf + ZoneDepth * 0.5f);
            var box = zo.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = new Vector3(0, 1.0f, 0); box.size = new Vector3(6.4f, 2.0f, ZoneDepth);
            var shop = shopRoot.gameObject.AddComponent<PfBodyShop>();
            var price = AssetDatabase.LoadAssetAtPath<PfBodyPrice>(PricePath);
            if (!price) { price = ScriptableObject.CreateInstance<PfBodyPrice>(); price.amount = 1000; AssetDatabase.CreateAsset(price, PricePath); }
            shop.dropoffs = new[] { new PfBodyShop.Dropoff { name = "сдать труп", zone = box, price = price } };       // дальше — Fortress/Mountain/Add Shop Interior
            EditorSceneManager.MarkSceneDirty(shopRoot.gameObject.scene);
            return $"[Shop] медпункт в {centre:F1}, склон под ним {lo:F2}..{hi:F2} м, масштаб {Scale}, цена {price.amount}";
        }
    }
}
