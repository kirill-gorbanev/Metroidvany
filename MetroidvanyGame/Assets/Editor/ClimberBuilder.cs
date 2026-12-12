using Fortress.Platformer;
using UnityEditor;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>АЛЬПИНИСТ «Traveler» (ep10, design/ep10_models.md) — одна сборка для «Горы 01» (MountainBuilder.PlaceClimber) и
    /// лаборатории площадок (PlatformLabBuilder.Climber). Модель готовая: maxpanysh, Sketchfab, CC BY 4.0; лежит ничком в позе покоя,
    /// рост стоя 0.85 м, масштаб 1, без Animator.
    /// Шаг 1 (12.12): модель вместо заглушки-рейнджера, на прежней одной коробке и прежнем PfClimber (без рэгдолла).</summary>
    public static class ClimberBuilder
    {
        public const string Fbx = "Assets/Location/Mountain/Models/Climber_Traveler.fbx";
        const string Dir = "Assets/Location/Mountain/Models/", MatPath = "Assets/Location/Mountain/Materials/Альпинист.mat";
        public const float Mass = 12f;

        /// <summary>Материал HDRP Lit по текстурам модели (непрозрачный; в исходнике был «hashed» — не нужен).</summary>
        public static Material Mat()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (m) return m;
            void Tex(string n, bool normal, bool srgb)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + n); if (ti == null) return;
                bool ch = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ch = true; }
                if (!normal && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; ch = true; }
                if (ch) ti.SaveAndReimport();
            }
            Tex("T_Climber_BaseColor.jpg", false, true); Tex("T_Climber_Normal.jpg", true, false); Tex("T_Climber_MaskMap.png", false, false);
            m = Fortress.Rendering.FortRender.NewLit(Color.white, 0.5f, "Альпинист");
            Texture T(string n) => AssetDatabase.LoadAssetAtPath<Texture>(Dir + n);
            m.SetTexture("_BaseColorMap", T("T_Climber_BaseColor.jpg"));
            m.SetTexture("_NormalMap", T("T_Climber_Normal.jpg"));
            m.SetTexture("_MaskMap", T("T_Climber_MaskMap.png"));
            m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 1f);
            m.SetFloat("_AORemapMin", 0f); m.SetFloat("_AORemapMax", 1f);
            Fortress.Rendering.FortRender.Validate(m);
            AssetDatabase.CreateAsset(m, MatPath);
            return m;
        }

        /// <summary>Рамка вершин модели в осях holder (по запечённому мешу — рамка рендерера в мире раздувается от поворота).</summary>
        static Bounds LocalBounds(Transform holder, GameObject body)
        {
            bool any = false; Bounds b = default;
            foreach (var sr in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh(); sr.BakeMesh(mesh, true);
                foreach (var v in mesh.vertices)
                {
                    Vector3 p = holder.InverseTransformPoint(sr.transform.TransformPoint(v));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
                Object.DestroyImmediate(mesh);
            }
            return b;
        }

        /// <summary>Поставить альпиниста в holder (поворот holder — куда он лежит; низ модели — на высоте holder + 1 см).</summary>
        public static string Build(Transform holder)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx); if (!pf) return "нет модели " + Fbx;
            var body = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder); body.name = "тело";
            foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var a in body.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a);      // поза — в самой модели
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.transform.localScale = Vector3.one;
            var mat = Mat(); foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            var bb = LocalBounds(holder, body);
            body.transform.localPosition = new Vector3(-bb.center.x, -bb.min.y + 0.01f, -bb.center.z);
            bb = LocalBounds(holder, body);
            // ШАГ 1: прежняя схема — одна коробка по рамке модели, одно тело, PfClimber
            var cc = holder.gameObject.AddComponent<BoxCollider>(); cc.center = bb.center; cc.size = bb.size;
            var crb = holder.gameObject.AddComponent<Rigidbody>(); crb.mass = Mass; crb.interpolation = RigidbodyInterpolation.Interpolate;
            crb.linearDamping = 0.2f; crb.angularDamping = 1.5f;
            var pc = holder.gameObject.AddComponent<PfClimber>(); pc.longAlongX = cc.size.x >= cc.size.z;
            pc.backSlot = new Vector3(0f, Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + cc.size.y * 0.5f + 0.01f, -0.03f);
            return $"альпинист «Traveler»: коробка {cc.size.x:F2} × {cc.size.y:F2} × {cc.size.z:F2} м, {Mass} кг";
        }
    }
}
