using Fortress.Platformer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>ПРИЁМНАЯ ТЕЛ у калитки (автор 2026-12-12: «загрузи домик с окном-витриной — в него будем сгружать тело; деньги в SO — 1000»).
    /// Целого домика в наборах нет — собирается из модулей Kits/Prefabs/Village (стены 2 м, угол, окно, дверь, крыша), без своих моделей.
    /// Стоит снаружи забора, за калиткой напротив неё, витриной к калитке; маршрут и карта не меняются.</summary>
    public static class MountainShop
    {
        public const string Root = "Гора: приёмная тел";
        const string V = "Assets/Kits/Prefabs/Village/", PricePath = "Assets/Location/Mountain/BodyPrice.asset";
        public static float GateGap = 4.0f, ZoneDepth = 2.6f;

        static GameObject Piece(string kit, Transform parent, string name, Vector3 lp, float yaw, bool collider)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(kit), parent);
            g.name = name; g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (!collider) foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return g;
        }

        [MenuItem("Fortress/Mountain/Build Body Shop (приёмная тел)")]
        public static void BuildMenu() { Debug.Log(Build()); }

        public static string Build()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Shop] нет террейна";
            GameObject gate = null;
            foreach (var t in Object.FindObjectsByType<PfClimberGate>(FindObjectsInactive.Include)) gate = t.gameObject;
            var hero = GameObject.Find("HeroArm2"); if (!gate || !hero) return "[Shop] нет калитки или героя";
            var old = GameObject.Find(Root); if (old) Object.DestroyImmediate(old);

            Vector3 G = gate.transform.position; G.y = 0f; Vector3 Cc = hero.transform.position; Cc.y = 0f;
            Vector3 outward = (G - Cc).normalized, toGate = -outward;          // от калитки наружу; фасад смотрит к калитке
            Vector3 centre = G + outward * (GateGap + 2.2f);
            float Hgt(Vector3 p) => terrain.SampleHeight(p) + terrain.transform.position.y;
            float lo = 1e9f, hi = -1e9f;
            for (int ix = -2; ix <= 2; ix++) for (int iz = -2; iz <= 2; iz++)
            { float h = Hgt(centre + new Vector3(ix, 0, iz)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            centre.y = lo;

            var root = new GameObject(Root).transform;
            root.SetPositionAndRotation(centre, Quaternion.LookRotation(toGate, Vector3.up));    // локальный +z — к калитке
            // дом 4 × 4 м: фасад (+z): витрина и дверь; боковые и задняя стены глухие
            Piece(V + "Wall_Plaster_Window_Wide_Flat.prefab", root, "фасад: витрина", new Vector3(-1f, 0, 2f), 0f, true);
            Piece(V + "Wall_Plaster_Door_Flat.prefab", root, "фасад: дверь", new Vector3(1f, 0, 2f), 0f, true);
            foreach (float x in new[] { -1f, 1f })
                Piece(V + "Wall_Plaster_Straight.prefab", root, "задняя стена", new Vector3(x, 0, -2f), 180f, true);
            foreach (float z in new[] { -1f, 1f })
            {
                Piece(V + "Wall_Plaster_Straight.prefab", root, "стена слева", new Vector3(-2f, 0, z), -90f, true);
                Piece(V + "Wall_Plaster_Straight.prefab", root, "стена справа", new Vector3(2f, 0, z), 90f, true);
            }
            foreach (var cx in new[] { -2f, 2f }) foreach (var cz in new[] { -2f, 2f })
                Piece(V + "Corner_Exterior_Wood.prefab", root, "угол", new Vector3(cx, 0, cz), 0f, false);
            Piece(V + "Window_Wide_Flat1.prefab", root, "витрина: рама", new Vector3(-1f, 0, 2f), 0f, false);
            Piece(V + "Roof_RoundTiles_4x4.prefab", root, "крыша", new Vector3(0, 3.1f, 0), 0f, false);
            Piece(V + "Roof_Front_Brick4.prefab", root, "фронтон", new Vector3(0, 3.1f, 2f), 0f, false);
            Piece(V + "Roof_Front_Brick4.prefab", root, "фронтон", new Vector3(0, 3.1f, -2f), 180f, false);

            // зона сдачи: коробка перед витриной (локальный +z — наружу фасада к калитке)
            var z0 = new GameObject("зона сдачи"); z0.transform.SetParent(root, false);
            z0.transform.localPosition = new Vector3(0f, 0f, 2.2f + ZoneDepth * 0.5f);
            var box = z0.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = new Vector3(0, 1.0f, 0); box.size = new Vector3(4.0f, 2.0f, ZoneDepth);
            var shop = root.gameObject.AddComponent<PfBodyShop>(); shop.zone = box;
            var price = AssetDatabase.LoadAssetAtPath<PfBodyPrice>(PricePath);
            if (!price) { price = ScriptableObject.CreateInstance<PfBodyPrice>(); price.amount = 1000; AssetDatabase.CreateAsset(price, PricePath); }
            shop.price = price;
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Shop] приёмная в {centre:F1}, склон под домом {lo:F2}..{hi:F2} м, цена {price.amount}";
        }
    }
}
