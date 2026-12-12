using Fortress.Platformer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>НАЧИНКА МЕДПУНКТА (автор 2026-12-12: «дальше надо людей и внутрь — стол, куда сложить тела — на лечение или сдать труп»).
    /// Кусок 1: стол для тел и два человека-персонала (готовые персонажи Quaternius из Assets/Characters/Assembled, стоят в позе покоя);
    /// зона сдачи переехала на стол внутри здания. Здание и его место НЕ трогаются (автор двигал его сам) — добавляется только группа «интерьер».
    /// Размеры: герой 0.55 м, тело 1 м → люди 1.1 м (масштаб 0.58), стол 1.1 × 0.8 м высотой 0.38 м (две стойки набора).</summary>
    public static class MountainShopInterior
    {
        const string Group = "интерьер: стол и персонал";
        /// <summary>Люди выключены: в наборах проекта нет одетых современных персонажей (база Quaternius — в нижнем белье, «Assembled» — средневековье; автор 12.12: «уже не средние века»).</summary>
        public static bool WithStaff = false;
        const float S = 0.4f, StaffScale = 0.58f;

        static Material SuitMaterial(bool male)
        {
            string path = "Assets/Characters/Quaternius/Base/Medic_" + (male ? "M" : "F") + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m) return m;
            string B = "Assets/Characters/Quaternius/Base/Textures/";
            m = Fortress.Rendering.FortRender.NewLit(Color.white, 0.45f, "Medic_" + (male ? "M" : "F"));
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture>(B + (male ? "T_Superhero_Male_Ligh.png" : "T_Superhero_Female_Light_BaseColor.png")));
            m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture>(B + (male ? "T_Superhero_Male_Normal.png" : "T_Superhero_Female_Normal.png")));
            AssetDatabase.CreateAsset(m, path); Fortress.Rendering.FortRender.Validate(m); return m;
        }

        /// <summary>Современный персонал: базовые тела Quaternius (комбинезон, лицо, причёска) в светлой расцветке — не средневековье. Рейнджеры из «Assembled» не используются.</summary>
        static GameObject Staff(bool male, Transform parent, Vector3 lp, float yaw)
        {
            string n = male ? "Superhero_Male_FullBody" : "Superhero_Female_FullBody";
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Quaternius/Base/" + n + ".fbx");
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            g.name = "персонал: " + (male ? "медик" : "медик (жен.)"); g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); g.transform.localScale = Vector3.one * StaffScale;
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.Contains("Superhero")) ms[i] = SuitMaterial(male);
                r.sharedMaterials = ms;
            }
            var an = g.GetComponentInChildren<Animator>();
            if (an) { an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Rig/Anim/HumanNPC.controller"); an.applyRootMotion = false; }
            return g;
        }

        /// <summary>Рельеф под зданием: бугры торчали сквозь пол (автор сдвинул здание на неровное место). Под полом площадка ровно под плиты, края сглажены на 0.9 м.</summary>
        static string FlattenUnder(Transform root)
        {
            var terrain = Terrain.activeTerrain; var td = terrain.terrainData; int res = td.heightmapResolution;
            float floorY = root.position.y + 0.02f * S, target = floorY - 0.03f;
            const float hx = 3.3f, hz = 1.7f, margin = 0.9f;
            Vector3 tp = terrain.transform.position; float sx = td.size.x, sz = td.size.z, sy = td.size.y;
            float rad = Mathf.Sqrt((hx + margin) * (hx + margin) + (hz + margin) * (hz + margin));
            int x0 = Mathf.Max(0, Mathf.FloorToInt((root.position.x - rad - tp.x) / sx * (res - 1))), x1 = Mathf.Min(res - 1, Mathf.CeilToInt((root.position.x + rad - tp.x) / sx * (res - 1)));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((root.position.z - rad - tp.z) / sz * (res - 1))), z1 = Mathf.Min(res - 1, Mathf.CeilToInt((root.position.z + rad - tp.z) / sz * (res - 1)));
            var h = td.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1); int changed = 0;
            for (int j = 0; j < h.GetLength(0); j++) for (int i = 0; i < h.GetLength(1); i++)
            {
                var w = new Vector3(tp.x + (x0 + i) / (res - 1f) * sx, 0f, tp.z + (z0 + j) / (res - 1f) * sz);
                var l = root.InverseTransformPoint(w);
                float dx = Mathf.Max(Mathf.Abs(l.x) - hx, 0f), dz = Mathf.Max(Mathf.Abs(l.z) - hz, 0f), d = Mathf.Sqrt(dx * dx + dz * dz);
                float k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / margin)); if (k <= 0f) continue;
                float cur = h[j, i] * sy + tp.y, nw = Mathf.Lerp(cur, target, k);
                if (Mathf.Abs(nw - cur) > 1e-4f) changed++;
                h[j, i] = (nw - tp.y) / sy;
            }
            td.SetHeights(x0, z0, h); EditorUtility.SetDirty(td);
            return $"рельеф под зданием выровнен ({changed} точек) до {target:F3}";
        }

        [MenuItem("Fortress/Mountain/Add Shop Interior (стол и персонал)")]
        public static void Menu() { Debug.Log(Add()); }

        public static string Add()
        {
            var shop = Object.FindAnyObjectByType<PfBodyShop>(); if (!shop) return "[Shop] нет медпункта в сцене";
            var root = shop.transform; var bld = root.Find("здание"); if (!bld) return "[Shop] нет здания";
            var old = root.Find(Group); if (old) Object.DestroyImmediate(old.gameObject);
            for (int i0 = bld.childCount - 1; i0 >= 0; i0--) if (bld.GetChild(i0).name == "стол для тел") Object.DestroyImmediate(bld.GetChild(i0).gameObject);
            var grp = new GameObject(Group).transform; grp.SetParent(root, false);

            // стол для тел: две стойки набора рядом (метры набора, внутри здания; центр стола (4, −0.5))
            var table = new GameObject("стол для тел").transform; table.SetParent(bld, false);
            foreach (float z in new[] { -1.0f, 0.03f })
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kits/QSciFi/Essentials/Models/Prop_Desk_Medium.fbx"), table);
                g.name = "стол: плита"; g.transform.localPosition = new Vector3(4f, 0f, z); g.transform.localRotation = Quaternion.identity;
                foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>();
            }
            Vector3 tableW = new Vector3(4f, 0f, -0.485f) * S;                         // центр стола в осях корня (метры мира)

            // персонал: у витрины (лицом к ней, к калитке) и у стола (лицом к столу)
            if (WithStaff) Staff(false, grp, new Vector3(-0.8f, 0f, 0.55f), 0f);
            if (WithStaff) Staff(true, grp, tableW + new Vector3(-0.95f, 0f, 0f), 90f);

            // зона сдачи — на столе и вокруг него, внутри здания
            var zt = shop.zone.transform; zt.SetParent(root, false); zt.localPosition = tableW; zt.localRotation = Quaternion.identity;
            shop.zone.center = new Vector3(0f, 0.55f, 0f); shop.zone.size = new Vector3(1.9f, 1.1f, 1.7f);
            EditorUtility.SetDirty(shop.zone); EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Shop] интерьер: стол в {tableW:F2}, два человека, зона на столе; " + FlattenUnder(root);
        }
    }
}
