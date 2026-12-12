using System.Collections.Generic;
using Fortress.Platformer;
using UnityEditor;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>АЛЬПИНИСТ «Traveler» (ep10, design/ep10_models.md) — одна сборка для «Горы 01» (MountainBuilder.PlaceClimber) и
    /// лаборатории площадок (PlatformLabBuilder.Climber). Модель готовая: maxpanysh, Sketchfab, CC BY 4.0; лежит ничком в позе покоя,
    /// рост стоя 0.85 м, масштаб 1, без Animator.
    /// Шаг 1 (12.12): модель вместо заглушки-рейнджера. Шаг 2: рэгдолл — 11 тел на костях (таз, грудь, голова, плечи, предплечья,
    /// бёдра, голени), коробки и капсулы по вершинам модели, суставы CharacterJoint с пределами; PfClimber держит таз (root).</summary>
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

        // ---------- РЭГДОЛЛ (шаг 2): сегменты по таблице design/ep10_models.md ----------
        // Оси персонажа в осях модели (лежит ничком, голова к +Z): вправо +X, «вверх» по позвоночнику +Z, лицом −Y. Пределы суставов —
        // как у мастера Unity (Ragdoll…) в этих осях, от позы покоя.
        struct Seg
        {
            public string name, bone, parent; public float mass; public bool box; public float lo, hi, s1, s2; public int axis;   // axis: 0 вправо, 1 по позвоночнику, 2 сгиб локтя
            public Seg(string n, string b, string p, float m, bool bx, float lo, float hi, float s1, float s2, int ax) { name = n; bone = b; parent = p; mass = m; box = bx; this.lo = lo; this.hi = hi; this.s1 = s1; this.s2 = s2; axis = ax; }
        }
        static readonly Seg[] Segs = {
            new Seg("таз", "HIPS", null, 2.4f, true, 0, 0, 0, 0, 0),
            new Seg("грудь", "spine.003", "HIPS", 3.6f, true, -20, 20, 10, 10, 0),
            new Seg("голова", "HEAD", "spine.003", 0.96f, false, -40, 25, 25, 25, 0),
            new Seg("плечо L", "upper_arm.L", "spine.003", 0.36f, false, -70, 10, 50, 50, 1),
            new Seg("плечо R", "upper_arm.R", "spine.003", 0.36f, false, -70, 10, 50, 50, 1),
            new Seg("предплечье L", "forearm.L", "upper_arm.L", 0.30f, false, -20, 70, 0, 0, 2),
            new Seg("предплечье R", "forearm.R", "upper_arm.R", 0.30f, false, -20, 70, 0, 0, 2),
            new Seg("бедро L", "thigh.L", "HIPS", 1.20f, false, -20, 70, 30, 30, 0),
            new Seg("бедро R", "thigh.R", "HIPS", 1.20f, false, -20, 70, 30, 30, 0),
            new Seg("голень L", "shin.L", "thigh.L", 0.66f, false, -80, 0, 0, 0, 0),
            new Seg("голень R", "shin.R", "thigh.R", 0.66f, false, -80, 0, 0, 0, 0) };
        public const string ColliderPrefix = "рэгдолл: ";
        /// <summary>Кость кисти/стопы → сегмент, на теле которого её коллайдер.</summary>
        static readonly Dictionary<string, string> Ends = new Dictionary<string, string> { { "hand.L", "forearm.L" }, { "hand.R", "forearm.R" }, { "foot.L", "shin.L" }, { "foot.R", "shin.R" } };

        /// <summary>УКЛАДКА: поза модели — не та, в которой рэгдолл лежит (торс «парит» на 7 см на руках и носках). Рэгдолл роняется
        /// физикой прямо в редакторе (все прочие тела сцены на это время неподвижны и возвращаются как были), и сохраняется уже лёгшим —
        /// в игре он не оседает на старте. Возвращает, на сколько сдвинулся таз и сколько шагов понадобилось до покоя.</summary>
        public static float SettleSeconds = 4f;
        public static string Settle(Transform holder, float seconds = 4f)
        {
            var mine = new HashSet<Rigidbody>(holder.GetComponentsInChildren<Rigidbody>());
            var others = new List<Rigidbody>(); foreach (var r in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude)) if (!mine.Contains(r) && !r.isKinematic) { others.Add(r); r.isKinematic = true; }
            // сфера флажка-сейва в игре — триггер (PfCheckpoint ставит при запуске), в редакторе — сплошная: на время укладки — как в игре
            var flags = new List<Collider>(); foreach (var cp in Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Exclude)) foreach (var c in cp.GetComponents<Collider>()) if (!c.isTrigger) { c.isTrigger = true; flags.Add(c); }
            var mode = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
            Rigidbody pelvis = null; foreach (var r in mine) if (!r.GetComponent<Joint>()) pelvis = r;
            Vector3 p0 = pelvis ? pelvis.position : Vector3.zero; int steps = 0; float dt = Time.fixedDeltaTime;
            var cols = holder.GetComponentsInChildren<Collider>(); Physics.SyncTransforms(); int ign = PfClimber.IgnoreOverlaps(cols);
            try
            {
                Physics.SyncTransforms();
                for (float t = 0f; t < seconds; t += dt)
                {
                    Physics.Simulate(dt); steps++;
                    float v = 0f; foreach (var r in mine) v = Mathf.Max(v, r.linearVelocity.magnitude);
                    if (t > 0.5f && v < 0.002f) break;
                }
                foreach (var r in mine) { r.linearVelocity = Vector3.zero; r.angularVelocity = Vector3.zero; }
            }
            finally
            {
                Physics.simulationMode = mode; foreach (var r in others) if (r) r.isKinematic = false; foreach (var c in flags) if (c) c.isTrigger = false;
                foreach (var a in cols) foreach (var b in cols) if (a != b) Physics.IgnoreCollision(a, b, false);      // в игре пары задаст PfClimber.Awake по уже лёгшей позе
            }
            return $"уложен физикой за {steps} шагов ({steps * dt:F2} с), таз сдвинулся на {(pelvis ? (pelvis.position - p0).magnitude * 100f : 0f):F1} см, пар частей без столкновений {ign}";
        }

        static Transform Find(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var r = Find(c, n); if (r) return r; } return null; }
        static float Pct(List<float> v, float q) { if (v.Count == 0) return 0f; v.Sort(); return v[Mathf.Clamp(Mathf.RoundToInt(q * (v.Count - 1)), 0, v.Count - 1)]; }

        static string Ragdoll(Transform body, out Rigidbody pelvis)
        {
            pelvis = null;
            var bones = new Dictionary<string, Transform>(); foreach (var s in Segs) { var t = Find(body, s.bone); if (!t) return "нет кости " + s.bone; bones[s.bone] = t; }
            // вершины модели по сегментам: каждая — к кости с наибольшим весом, кость — к ближайшему сегменту вверх по иерархии
            // (spine.001 — к тазу, spine.002 и рюкзак — к груди, кисть и пальцы — к предплечью, стопа — к голени)
            var pts = new Dictionary<string, List<Vector3>>(); foreach (var s in Segs) pts[s.bone] = new List<Vector3>(); foreach (var e in Ends.Keys) pts[e] = new List<Vector3>();
            foreach (var sr in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh(); sr.BakeMesh(mesh, true); var vs = mesh.vertices; var bw = sr.sharedMesh.boneWeights; var sb = sr.bones;
                var segOf = new string[sb.Length];
                for (int i = 0; i < sb.Length; i++)
                    for (var t = sb[i]; t; t = t.parent)
                    {
                        if (t.name == "spine.002") { segOf[i] = "spine.003"; break; }
                        if (Ends.ContainsKey(t.name)) { segOf[i] = t.name; break; }          // кисть и стопа — свои коллайдеры на теле предплечья и голени
                        if (pts.ContainsKey(t.name)) { segOf[i] = t.name; break; }
                    }
                for (int v = 0; v < vs.Length && v < bw.Length; v++)
                {
                    var w = bw[v]; int bi = w.boneIndex0; float bm = w.weight0;
                    if (w.weight1 > bm) { bi = w.boneIndex1; bm = w.weight1; } if (w.weight2 > bm) { bi = w.boneIndex2; bm = w.weight2; } if (w.weight3 > bm) { bi = w.boneIndex3; }
                    if (bi < 0 || bi >= segOf.Length || segOf[bi] == null) continue;
                    pts[segOf[bi]].Add(body.InverseTransformPoint(sr.transform.TransformPoint(vs[v])));
                }
                Object.DestroyImmediate(mesh);
            }
            Vector3 R = body.right, U = body.forward, F = -body.up;        // оси персонажа в мире
            var rbs = new Dictionary<string, Rigidbody>(); var log = new System.Text.StringBuilder(); float total = 0f;
            foreach (var s in Segs)
            {
                var bone = bones[s.bone]; var P = pts[s.bone]; if (P.Count < 10) return $"у сегмента {s.name} {P.Count} вершин";
                var g = new GameObject(ColliderPrefix + s.name).transform; g.SetParent(bone, false);
                float k = 1f / Mathf.Max(1e-4f, bone.lossyScale.x); g.localScale = Vector3.one * k;
                if (s.box)
                {
                    // коробка в осях модели по 3–97 % вершин (без торчащей палки), низ — по 1 % (чтобы лежал на земле, а не тонул)
                    var xs = new List<float>(); var ys = new List<float>(); var zs = new List<float>(); foreach (var p in P) { xs.Add(p.x); ys.Add(p.y); zs.Add(p.z); }
                    Vector3 mn = new Vector3(Pct(xs, 0.03f), Pct(ys, 0.01f), Pct(zs, 0.03f)), mx = new Vector3(Pct(xs, 0.97f), Pct(ys, 0.97f), Pct(zs, 0.97f));
                    g.SetPositionAndRotation(body.TransformPoint((mn + mx) * 0.5f), body.rotation);
                    var bc = g.gameObject.AddComponent<BoxCollider>(); bc.size = mx - mn;
                    log.Append($"{s.name}: коробка {bc.size.x:F2}×{bc.size.y:F2}×{bc.size.z:F2}; ");
                }
                else
                {
                    // капсула вдоль кости: от сустава к следующему суставу (у конечных сегментов — к середине их вершин); длина — по 3–97 %
                    // проекций вершин на ось, радиус — по 70 % расстояний от оси (как в таблице)
                    Vector3 head = body.InverseTransformPoint(bone.position), dir;
                    Transform next = null; foreach (var o in Segs) if (o.parent == s.bone && !o.box) next = bones[o.bone];
                    if (next) dir = body.InverseTransformPoint(next.position) - head;
                    else { Vector3 m = Vector3.zero; foreach (var p in P) m += p; dir = m / P.Count - head; }
                    dir.Normalize();
                    var ts = new List<float>(); var rs = new List<float>();
                    foreach (var p in P) { float t = Vector3.Dot(p - head, dir); ts.Add(t); rs.Add((p - head - dir * t).magnitude); }
                    float t0 = Pct(ts, 0.03f), t1 = Pct(ts, 0.97f), r = Pct(rs, 0.7f);
                    g.SetPositionAndRotation(body.TransformPoint(head + dir * ((t0 + t1) * 0.5f)), Quaternion.LookRotation(body.TransformDirection(dir), body.up));
                    var cc = g.gameObject.AddComponent<CapsuleCollider>(); cc.direction = 2; cc.radius = r; cc.height = Mathf.Max(t1 - t0, 2f * r);
                    log.Append($"{s.name}: капсула r {r:F3} дл {cc.height:F2}; ");
                }
                // кисть (варежка) и стопа (ботинок): лёжа ничком они ниже оси предплечья и голени — без своих коллайдеров уходили в снег на 16–19 см
                foreach (var e in Ends) if (e.Value == s.bone)
                {
                    var eb = Find(body, e.Key); var EP = pts[e.Key]; if (!eb || EP.Count < 10) continue;
                    Vector3 o = body.InverseTransformPoint(eb.position), fw = (Mean(EP) - o).normalized, upm = Vector3.ProjectOnPlane(Vector3.up, fw).normalized;
                    if (upm.sqrMagnitude < 1e-4f) upm = Vector3.forward;
                    var q = Quaternion.LookRotation(fw, upm); var qi = Quaternion.Inverse(q);
                    var xs = new List<float>(); var ys = new List<float>(); var zs = new List<float>(); foreach (var p in EP) { var l = qi * (p - o); xs.Add(l.x); ys.Add(l.y); zs.Add(l.z); }
                    Vector3 mn = new Vector3(Pct(xs, 0.05f), Pct(ys, 0.05f), Pct(zs, 0.05f)), mx = new Vector3(Pct(xs, 0.95f), Pct(ys, 0.95f), Pct(zs, 0.95f));
                    var eg = new GameObject(ColliderPrefix + (e.Key.StartsWith("hand") ? "кисть " : "стопа ") + e.Key.Substring(e.Key.Length - 1)).transform; eg.SetParent(bone, false);
                    eg.localScale = Vector3.one * k;
                    eg.SetPositionAndRotation(body.TransformPoint(o + q * ((mn + mx) * 0.5f)), body.rotation * q);
                    var ebc = eg.gameObject.AddComponent<BoxCollider>(); ebc.size = mx - mn;
                    log.Append($"{eg.name.Substring(ColliderPrefix.Length)}: коробка {ebc.size.x:F2}×{ebc.size.y:F2}×{ebc.size.z:F2}; ");
                }
                var rb = bone.gameObject.AddComponent<Rigidbody>(); rb.mass = s.mass; total += s.mass;
                rb.interpolation = RigidbodyInterpolation.Interpolate; rb.linearDamping = 0.1f; rb.angularDamping = 0.6f;
                rb.solverIterations = 12; rb.solverVelocityIterations = 4;
                rbs[s.bone] = rb; if (s.parent == null) { pelvis = rb; continue; }
                var j = bone.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = rbs[s.parent];
                j.anchor = Vector3.zero; j.autoConfigureConnectedAnchor = true; j.enableCollision = false;
                Vector3 ax = s.axis == 0 ? R : U, sw = F;
                if (s.axis == 2)
                {   // локоть: шарнир поперёк плоскости, в которой согнута рука (руки не в Т-позе); «+» — сгиб сильнее
                    Vector3 up = (bone.position - bones[s.parent].position).normalized, fo = (body.TransformPoint(pts[s.bone].Count > 0 ? Mean(pts[s.bone]) : Vector3.zero) - bone.position).normalized;
                    ax = Vector3.Cross(up, fo); if (ax.sqrMagnitude < 1e-4f) ax = R; ax.Normalize(); sw = fo;
                }
                j.axis = bone.InverseTransformDirection(ax); j.swingAxis = bone.InverseTransformDirection(sw);
                j.lowTwistLimit = new SoftJointLimit { limit = s.lo }; j.highTwistLimit = new SoftJointLimit { limit = s.hi };
                j.swing1Limit = new SoftJointLimit { limit = s.s1 }; j.swing2Limit = new SoftJointLimit { limit = s.s2 };
                j.enableProjection = true; j.projectionDistance = 0.02f; j.projectionAngle = 10f;
            }
            return $"рэгдолл: {Segs.Length} тел, {Segs.Length - 1} суставов, {total:F1} кг (масштаб костей {bones["HIPS"].lossyScale.x:F3}); {log}";
        }
        static Vector3 Mean(List<Vector3> P) { Vector3 m = Vector3.zero; foreach (var p in P) m += p; return m / Mathf.Max(1, P.Count); }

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
            var body = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
            // распаковать: кости, коллайдеры и суставы рэгдолла — обычные объекты сцены, без правок поверх модели (имя «тело» и сдвиг
            // у неотпакованного экземпляра после перезагрузки сцены терялись)
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); body.name = "тело";
            foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var a in body.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a);      // поза — в самой модели
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.transform.localScale = Vector3.one;
            var mat = Mat(); foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            var bb = LocalBounds(holder, body);
            body.transform.localPosition = new Vector3(-bb.center.x, -bb.min.y + 0.01f, -bb.center.z);
            bb = LocalBounds(holder, body);
            // ШАГ 2: рэгдолл — тела, коллайдеры и суставы на костях; общей коробки и тела на корне нет (иначе тело дралось бы с частями)
            string rag = Ragdoll(body.transform, out var pelvis);
            foreach (var sr in body.GetComponentsInChildren<SkinnedMeshRenderer>()) sr.updateWhenOffscreen = true;   // корень модели не едет с костями — рамку считать по костям
            var pc = holder.gameObject.AddComponent<PfClimber>(); pc.root = pelvis;
            pc.longAlongX = bb.size.x >= bb.size.z;
            if (pelvis)
            {
                // ШАГ 3: на спине оси модели совпадают с осями героя (голова вперёд, лицом вниз, рюкзак вверх); на место на спине
                // садится центр таза так, чтобы низ туловища (таз + грудь) лёг на верх корпуса героя, а середина туловища — над серединой
                pc.rootInModel = Quaternion.Inverse(body.transform.rotation) * pelvis.rotation;
                Bounds Box(string seg) { foreach (var x in body.GetComponentsInChildren<BoxCollider>()) if (x.name == ColliderPrefix + seg) { var bnd = new Bounds(body.transform.InverseTransformPoint(x.transform.TransformPoint(x.center)), Vector3.zero); for (int i = 0; i < 8; i++) bnd.Encapsulate(body.transform.InverseTransformPoint(x.transform.TransformPoint(x.center + Vector3.Scale(x.size * 0.5f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1))))); return bnd; } return default; }
                Bounds pb = Box("таз"), tb = pb; tb.Encapsulate(Box("грудь"));
                Vector3 pcm = pb.center;                  // у таза один коллайдер — центр масс в центре его коробки
                pc.backSlot = new Vector3(pcm.x - tb.center.x, Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + (pcm.y - tb.min.y) + 0.01f, pcm.z - tb.center.z);
            }
            else pc.backSlot = new Vector3(0f, Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + bb.size.y * 0.5f + 0.01f, -0.03f);
            if (pelvis && SettleSeconds > 0f) rag += "; " + Settle(holder, SettleSeconds);
            return $"альпинист «Traveler»: рамка {bb.size.x:F2} × {bb.size.y:F2} × {bb.size.z:F2} м; место на спине {pc.backSlot:F3}; {rag}";
        }
    }
}
