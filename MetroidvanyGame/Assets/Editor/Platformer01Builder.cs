using Fortress.Platformer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;

namespace Fortress.EditorTools
{
    /// <summary>Сборщик уровня «Платформер 01» (эпизод 6, план — design/platformer_01.md). Серая коробка: только примитивы
    /// и настоящие коллайдеры, как в песочнице героя (HeroArm2Builder). Данные — Pf01Layout. Префаб героя НЕ пересобирается
    /// (его правит автор) — только ставится в сцену. Монеты — PfCoin (триггер); отметки пока рисунок.</summary>
    public static class Platformer01Builder
    {
        public const string ScenePath = "Assets/Scenes/Platformer01.unity";
        const string HeroPrefab = "Assets/Characters/Hero/HeroArm2.prefab";
        const string MatDir = "Assets/Location/Platformer/Materials";

        static readonly Color GroundC = new Color(0.30f, 0.31f, 0.33f), WallC = new Color(0.52f, 0.44f, 0.36f), PitC = new Color(0.18f, 0.17f, 0.17f);
        static readonly Color StepA = new Color(0.44f, 0.46f, 0.50f), StepB = new Color(0.52f, 0.54f, 0.58f), RampC = new Color(0.47f, 0.42f, 0.36f);
        static readonly Color ReliefC = new Color(0.45f, 0.48f, 0.38f), PlatC = new Color(0.36f, 0.52f, 0.46f), RockC = new Color(0.58f, 0.50f, 0.42f), CoinC = new Color(0.95f, 0.75f, 0.20f), MarkC = new Color(0.35f, 0.60f, 0.75f);
        static readonly Color MarkSeenC = new Color(0.62f, 0.70f, 0.74f), MarkOnC = new Color(0.35f, 0.95f, 0.45f);
        static readonly Color LeverBaseC = new Color(0.30f, 0.30f, 0.32f), LeverC = new Color(0.55f, 0.50f, 0.45f), LeverHandleC = new Color(0.90f, 0.55f, 0.15f), FinishC = new Color(0.95f, 0.80f, 0.25f);
        static readonly Color IceC = new Color(0.70f, 0.85f, 0.95f), PadC = new Color(0.30f, 0.75f, 0.35f), PadOnC = new Color(0.65f, 1.0f, 0.35f);
        static readonly Color RoofC = new Color(0.40f, 0.36f, 0.32f), BarsC = new Color(0.35f, 0.35f, 0.38f), PlateC = new Color(0.55f, 0.45f, 0.25f), PlateOnC = new Color(0.95f, 0.75f, 0.25f), GuardC = new Color(0.45f, 0.30f, 0.28f), EyesC = new Color(0.95f, 0.90f, 0.60f), EyesAlertC = new Color(1.0f, 0.15f, 0.10f);
        static readonly Color ShutterC = new Color(0.30f, 0.55f, 0.60f), ShutterHeldC = new Color(0.40f, 0.85f, 0.90f);
        static readonly Color EmitterC = new Color(0.25f, 0.26f, 0.30f), LaserC = new Color(1.0f, 0.10f, 0.08f), LaserOffC = new Color(0.35f, 0.12f, 0.12f), LaserWarnC = new Color(1.0f, 0.75f, 0.20f);
        static readonly Color TargetC = new Color(0.85f, 0.85f, 0.80f), TargetRingC = new Color(0.80f, 0.20f, 0.15f), TargetAimC = new Color(1.0f, 0.45f, 0.10f), ArrowC = new Color(0.55f, 0.40f, 0.25f), ArrowTipC = new Color(0.30f, 0.30f, 0.32f), ArrowFeatherC = new Color(0.90f, 0.90f, 0.85f);
        static readonly Color PierC = new Color(0.50f, 0.50f, 0.47f), PlankC = new Color(0.62f, 0.45f, 0.28f), PlankStrongC = new Color(0.45f, 0.32f, 0.20f), PlankCrackC = new Color(0.85f, 0.30f, 0.20f);

        static Material Mat(string n, Color c)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Location")) AssetDatabase.CreateFolder("Assets", "Location");
            if (!AssetDatabase.IsValidFolder("Assets/Location/Platformer")) AssetDatabase.CreateFolder("Assets/Location", "Platformer");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Location/Platformer", "Materials");
            string p = $"{MatDir}/{n}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = Fortress.Rendering.FortRender.NewLit(c, 0.25f, n); AssetDatabase.CreateAsset(m, p); }
            return m;
        }

        static Transform Solid(string n, Vector3 center, Vector3 size, Quaternion rot, string mat, Color c, Transform parent)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n;              // BoxCollider остаётся
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(center, rot); g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat, c);
            g.isStatic = true;
            return g.transform;
        }
        static Transform Box(string n, float x0, float x1, float y0, float y1, float z0, float z1, string mat, Color c, Transform parent)
            => Solid(n, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, mat, c, parent);

        /// <summary>Склон вдоль Z: верхняя грань идёт от (zA, yA) к (zB, yB) на всю ширину x0…x1; толщина уходит под пол.</summary>
        static Transform Ramp(string n, float x0, float x1, float zA, float yA, float zB, float yB, Transform parent)
        {
            const float t = 2f;   // толстая плита: под склоном над ямой нет пустоты, куда залезло бы тело (бот туда залез)
            Vector3 a = new Vector3((x0 + x1) * 0.5f, yA, zA), b = new Vector3((x0 + x1) * 0.5f, yB, zB);
            Vector3 dir = (b - a).normalized; float len = Vector3.Distance(a, b);
            Vector3 upHint = Vector3.Cross(dir, Vector3.right); if (upHint.y < 0f) upHint = -upHint;   // верх склона — вверх при любом направлении
            Quaternion rot = Quaternion.LookRotation(dir, upHint);
            Vector3 up = rot * Vector3.up;
            return Solid(n, (a + b) * 0.5f - up * (t * 0.5f), new Vector3(x1 - x0, t, len), rot, "Склон", RampC, parent);
        }

        /// <summary>Рельеф зоны 1 — сетка высот (Pf01Layout.Relief) с коллайдером-сеткой.</summary>
        static void Relief(Transform parent)
        {
            const float step = 0.05f;
            float x0 = Pf01Layout.ReliefX0, x1 = Pf01Layout.ReliefX1, z0 = Pf01Layout.ReliefZ0, z1 = Pf01Layout.ReliefZ1;
            int nx = Mathf.RoundToInt((x1 - x0) / step) + 1, nz = Mathf.RoundToInt((z1 - z0) / step) + 1;
            var v = new Vector3[nx * nz]; var tri = new int[(nx - 1) * (nz - 1) * 6];
            for (int iz = 0; iz < nz; iz++) for (int ix = 0; ix < nx; ix++)
            {
                float x = x0 + ix * step, z = z0 + iz * step;
                v[iz * nx + ix] = new Vector3(x, Pf01Layout.Relief(x, z) + 0.002f, z);
            }
            int k = 0;
            for (int iz = 0; iz < nz - 1; iz++) for (int ix = 0; ix < nx - 1; ix++)
            {
                int a = iz * nx + ix, b = a + 1, d = a + nx, e = d + 1;
                tri[k++] = a; tri[k++] = d; tri[k++] = b; tri[k++] = b; tri[k++] = d; tri[k++] = e;
            }
            var mesh = new Mesh { name = "Рельеф зоны 1", vertices = v, triangles = tri }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (!AssetDatabase.IsValidFolder("Assets/Location/Platformer/Meshes")) AssetDatabase.CreateFolder("Assets/Location/Platformer", "Meshes");
            const string mp = "Assets/Location/Platformer/Meshes/Relief01.asset";
            if (AssetDatabase.LoadMainAssetAtPath(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mesh, mp);
            var g = new GameObject("1 рельеф"); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = Mat("Рельеф", ReliefC);
            g.AddComponent<MeshCollider>().sharedMesh = mesh; g.isStatic = true;
        }

        /// <summary>Надпись на полу; yaw — куда смотрит читающий (0 — ползёт на +Z, 90 — на +X, 180 — на −Z).</summary>
        static void Sign(string text, Vector3 pos, Transform parent, float yaw = 0f)
        {
            var g = new GameObject("Подпись: " + text);
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(pos + Vector3.up * 0.01f, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(70f, 0f, 0f));
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 64; tm.characterSize = 0.025f; tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center; tm.color = new Color(0.95f, 0.93f, 0.85f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; g.GetComponent<MeshRenderer>().sharedMaterial = TextMat(font);
        }

        /// <summary>Материал надписей: шрифт тот же, шейдер с проверкой глубины (встроенный рисует сквозь стены).</summary>
        static Material TextMat(Font font)
        {
            string p = $"{MatDir}/Текст.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find("Fortress/Pf01 Text")); AssetDatabase.CreateAsset(m, p); }
            m.mainTexture = font.material.mainTexture;
            return m;
        }

        /// <summary>Надпись-подсказка обучения: мельче подписи зоны, тёплым цветом, лежит на полу почти плашмя.</summary>
        static void Hint(string text, Vector3 at, float yaw, Transform parent)
        {
            // на рельефе — над буграми, иначе бугры режут буквы
            if (at.z > Pf01Layout.ReliefZ0 && at.z < Pf01Layout.ReliefZ1 && at.x > Pf01Layout.ReliefX0 && at.x < Pf01Layout.ReliefX1) at.y += Pf01Layout.ReliefMax;
            Sign(text, at, parent, yaw);
            var tm = parent.GetChild(parent.childCount - 1).GetComponent<TextMesh>();
            tm.characterSize = 0.016f; tm.color = new Color(1f, 0.82f, 0.45f);
            tm.gameObject.name = "Подсказка: " + text.Replace('\n', ' ');
        }

        /// <summary>Рисунок без коллайдера (монета, отметка — до механик).</summary>
        static void Mark(string n, PrimitiveType type, Vector3 pos, Vector3 size, Quaternion rot, string mat, Color c, Transform parent)
        {
            var g = GameObject.CreatePrimitive(type); g.name = n;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat, c);
        }

        /// <summary>Монета: корень с триггером и PfCoin (крутится вокруг вертикали), внутри — диск-рисунок без коллайдера.</summary>
        static void Coin(Vector3 onFloor, Transform parent)
        {
            var root = new GameObject("Монета"); root.transform.SetParent(parent, false);
            root.transform.position = onFloor + Vector3.up * 0.14f;
            root.AddComponent<SphereCollider>(); root.AddComponent<PfCoin>();
            Mark("вид", PrimitiveType.Cylinder, root.transform.position, new Vector3(0.1f, 0.01f, 0.1f), Quaternion.Euler(90f, 0f, 0f), "Монета", CoinC, root.transform);
        }

        /// <summary>Островок у карусели: прямой край на zFar, край к карусели — дуга (зазор Gap до круга), без дыр по углам,
        /// куда проваливалось тело у квадратного островка. side −1 — островок перед каруселью, +1 — после. Сетка с MeshCollider.</summary>
        static void ArcIsland(string n, float cx, float zFar, float side, float half, float yBottom, Transform parent)
        {
            float cz = Pf01Layout.CarouselZ, r = Pf01Layout.CarouselR + Pf01Layout.Gap;
            const int N = 24;
            var v = new System.Collections.Generic.List<Vector3>(); var tri = new System.Collections.Generic.List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)          // a→b→c→d по часовой, если смотреть снаружи
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            float ZArc(float x) => cz + side * Mathf.Sqrt(Mathf.Max(0f, r * r - x * x));
            for (int k = 0; k < N; k++)
            {
                float x0 = Mathf.Lerp(-half, half, k / (float)N), x1 = Mathf.Lerp(-half, half, (k + 1) / (float)N);
                Vector3 a0 = new Vector3(x0, 0f, ZArc(x0)), a1 = new Vector3(x1, 0f, ZArc(x1)), f0 = new Vector3(x0, 0f, zFar), f1 = new Vector3(x1, 0f, zFar);
                Vector3 dn = Vector3.up * yBottom;
                if (side < 0f) { Quad(f0, a0, a1, f1); Quad(a0, a0 + dn, a1 + dn, a1); Quad(f1 + dn, f0 + dn, f0, f1); Quad(f0 + dn, f1 + dn, a1 + dn, a0 + dn); }
                else { Quad(a0, f0, f1, a1); Quad(a1, a1 + dn, a0 + dn, a0); Quad(f0, f0 + dn, f1 + dn, f1); Quad(a0 + dn, a1 + dn, f1 + dn, f0 + dn); }
            }
            foreach (float x in new[] { -half, half })                       // торцы
            {
                Vector3 a = new Vector3(x, 0f, ZArc(x)), f = new Vector3(x, 0f, zFar), dn = Vector3.up * yBottom;
                bool flip = (x < 0f) == (side < 0f);
                if (flip) Quad(a, f, f + dn, a + dn); else Quad(f, a, a + dn, f + dn);
            }
            var mesh = new Mesh { name = n }; mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string dir = "Assets/Location/Platformer/Meshes", mp = $"{dir}/{n.Replace(' ', '_')}.asset";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Location/Platformer", "Meshes");
            if (AssetDatabase.LoadAssetAtPath<Mesh>(mp)) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mesh, mp);
            var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.position = new Vector3(cx, 0f, 0f);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = Mat("Ступень0", StepA);
            g.AddComponent<MeshCollider>().sharedMesh = mesh; g.isStatic = true;
        }

        /// <summary>Отметка возврата зоны: столбик слева от старта, триггер-шар 0.6 вокруг (касание телом или рукой), PfCheckpoint.</summary>
        static void Checkpoint(Pf01Layout.Zone z, Quaternion face, Transform parent)
        {
            var root = new GameObject("Отметка: " + z.name); root.transform.SetParent(parent, false);
            root.transform.position = z.start + face * new Vector3(-0.6f, 0f, 0f);
            root.AddComponent<SphereCollider>().center = Vector3.up * 0.2f;
            var cp = root.AddComponent<PfCheckpoint>();
            cp.title = z.name; cp.spawn = z.start; cp.yaw = z.yaw;
            Mark("столбик", PrimitiveType.Cylinder, root.transform.position + Vector3.up * 0.25f, new Vector3(0.06f, 0.25f, 0.06f), Quaternion.identity, "Отметка", MarkC, root.transform);
            cp.post = root.transform.GetChild(0).GetComponent<Renderer>();
            cp.idle = Mat("Отметка", MarkC); cp.visited = Mat("Отметка была", MarkSeenC); cp.active = Mat("Отметка горит", MarkOnC);
        }

        /// <summary>Мост из ломких досок (PfBreakPlank) по линии line (x — для моста вдоль Z, z — для моста вдоль X) от a до b
        /// (координата по ходу), dir — куда ползут. Доски ≈ 0.5 вдоль хода, PlankW поперёк, зазор PlankGap; петля у ближнего нижнего ребра.
        /// fixedStart / fixedEnd — крайняя доска у берега не ломается (опора моста): иначе упавший ложится вплотную к стене ямы,
        /// а у стены тело не развернуть (бот застревал там раз за разом).</summary>
        static void Bridge(string n, float line, float a, float b, Vector3 dir, float creak, Transform parent, bool fixedStart = false, bool fixedEnd = false)
        {
            float len = Mathf.Abs(b - a), gap = Pf01Layout.PlankGap, t = Pf01Layout.PlankT, w = Pf01Layout.PlankW;
            int cnt = Mathf.Max(1, Mathf.RoundToInt(len / 0.5f));
            float pl = (len - gap * (cnt + 1)) / cnt;
            bool alongZ = Mathf.Abs(dir.z) > 0.5f; float sgn = Mathf.Sign(b - a);
            for (int k = 0; k < cnt; k++)
            {
                float s = a + sgn * (gap + k * (pl + gap));                                   // ближнее ребро доски по ходу
                Vector3 hinge = alongZ ? new Vector3(line, -t, s) : new Vector3(s, -t, line);
                if ((fixedStart && k == 0) || (fixedEnd && k == cnt - 1))
                {
                    float s1 = s + sgn * pl;
                    if (alongZ) Box($"{n}: опора {k + 1}", line - w * 0.5f, line + w * 0.5f, -t, 0f, Mathf.Min(s, s1), Mathf.Max(s, s1), "Опора моста", PierC, parent);
                    else Box($"{n}: опора {k + 1}", Mathf.Min(s, s1), Mathf.Max(s, s1), -t, 0f, line - w * 0.5f, line + w * 0.5f, "Опора моста", PierC, parent);
                    continue;
                }
                var root = new GameObject($"{n}: доска {k + 1}"); root.transform.SetParent(parent, false);
                root.transform.SetPositionAndRotation(hinge, Quaternion.LookRotation(dir));
                root.AddComponent<Rigidbody>().isKinematic = true;
                var bp = root.AddComponent<PfBreakPlank>();
                bp.size = new Vector3(w, t, pl); bp.creak = creak;
                var bc = root.GetComponent<BoxCollider>(); bc.size = bp.size; bc.center = new Vector3(0f, t * 0.5f, pl * 0.5f);
                var look = GameObject.CreatePrimitive(PrimitiveType.Cube); look.name = "вид"; Object.DestroyImmediate(look.GetComponent<Collider>());
                look.transform.SetParent(root.transform, false);
                look.transform.localPosition = bc.center; look.transform.localScale = bp.size;
                bp.look = look.transform; bp.lookR = look.GetComponent<MeshRenderer>();
                bool strong = creak > Pf01Layout.CreakFast;
                bp.calm = Mat(strong ? "Доска крепкая" : "Доска", strong ? PlankStrongC : PlankC);
                bp.cracking = Mat("Доска трещит", PlankCrackC);
                bp.lookR.sharedMaterial = bp.calm;
            }
        }

        /// <summary>Островок над ямой: плита 0.3 на тонком столбе (0.2 × 0.2) до дна. Не сплошной до дна: упавший ползёт по дну под ним,
        /// а не упирается в стену опоры (у стены тело не развернуть — бот застревал у опор раз за разом).</summary>
        static void IslePost(string n, float x0, float x1, float z0, float z1, float depth, Transform parent)
        {
            Box(n, x0, x1, -0.3f, 0f, z0, z1, "Ступень0", StepA, parent);
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            Box(n + ": столб", cx - 0.1f, cx + 0.1f, -depth, -0.3f, cz - 0.1f, cz + 0.1f, "Камень", RockC, parent);
        }

        /// <summary>Кочки — сетка высот h(x, z) поверх пола (коллайдер-сетка). Пол под ней ниже на 0.1: одна поверхность для хвата.</summary>
        static void ReliefMesh(string n, string asset, float x0, float x1, float z0, float z1, System.Func<float, float, float> h, Transform parent)
        {
            const float step = 0.05f;
            int nx = Mathf.RoundToInt((x1 - x0) / step) + 1, nz = Mathf.RoundToInt((z1 - z0) / step) + 1;
            var v = new Vector3[nx * nz]; var tri = new int[(nx - 1) * (nz - 1) * 6];
            for (int iz = 0; iz < nz; iz++) for (int ix = 0; ix < nx; ix++)
            {
                float x = x0 + ix * step, z = z0 + iz * step;
                v[iz * nx + ix] = new Vector3(x, h(x, z) + 0.002f, z);
            }
            int k = 0;
            for (int iz = 0; iz < nz - 1; iz++) for (int ix = 0; ix < nx - 1; ix++)
            {
                int a = iz * nx + ix, b = a + 1, d = a + nx, e = d + 1;
                tri[k++] = a; tri[k++] = d; tri[k++] = b; tri[k++] = b; tri[k++] = d; tri[k++] = e;
            }
            var mesh = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = tri }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (!AssetDatabase.IsValidFolder("Assets/Location/Platformer/Meshes")) AssetDatabase.CreateFolder("Assets/Location/Platformer", "Meshes");
            string mp = $"Assets/Location/Platformer/Meshes/{asset}.asset";
            if (AssetDatabase.LoadMainAssetAtPath(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mesh, mp);
            var g = new GameObject(n); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = Mat("Рельеф", ReliefC);
            g.AddComponent<MeshCollider>().sharedMesh = mesh; g.isStatic = true;
        }

        /// <summary>Мишень-пускатель на стене: диск (рисунок), «глаз» в центре (загорается при замахе), стрела-рисунок в жерле,
        /// две стрелы в запасе (летят в мире, не дети мишени). Своих коллайдеров нет — кисть за мишень не берётся.</summary>
        static void Launcher(string n, Vector3 mouth, Vector3 dir, float period, float phase, Transform parent, Transform arrowsRoot)
        {
            var root = new GameObject(n); root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(mouth, Quaternion.LookRotation(dir));
            var la = root.AddComponent<PfArrowLauncher>(); la.period = period; la.phase = phase;
            Quaternion face = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f);       // ось цилиндра — вдоль полёта
            Mark("диск", PrimitiveType.Cylinder, mouth + dir * 0.02f, new Vector3(0.34f, 0.02f, 0.34f), face, "Мишень", TargetC, root.transform);
            Mark("кольцо", PrimitiveType.Cylinder, mouth + dir * 0.03f, new Vector3(0.22f, 0.02f, 0.22f), face, "Мишень кольцо", TargetRingC, root.transform);
            Mark("глаз", PrimitiveType.Cylinder, mouth + dir * 0.04f, new Vector3(0.09f, 0.02f, 0.09f), face, "Мишень", TargetC, root.transform);
            la.eye = root.transform.Find("глаз").GetComponent<Renderer>(); la.calm = Mat("Мишень", TargetC); la.aim = Mat("Мишень горит", TargetAimC);
            var peek = new GameObject("стрела в жерле").transform; peek.SetParent(root.transform, false);
            ArrowLook(peek); la.peek = peek;
            la.arrows = new PfArrow[2];
            for (int i = 0; i < 2; i++)
            {
                var a = new GameObject($"{n}: стрела {i + 1}"); a.transform.SetParent(arrowsRoot, false);
                ArrowLook(a.transform); la.arrows[i] = a.AddComponent<PfArrow>();
            }
        }

        /// <summary>Рисунок стрелы вдоль своей оси z, центр в середине, длина 0.4: древко, наконечник, оперение. Без коллайдеров.</summary>
        static void ArrowLook(Transform t)
        {
            Quaternion along = Quaternion.Euler(90f, 0f, 0f);
            void Part(string n, PrimitiveType ty, Vector3 lp, Vector3 sc, string mat, Color c)
            {
                var g = GameObject.CreatePrimitive(ty); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(t, false); g.transform.localPosition = lp; g.transform.localRotation = along; g.transform.localScale = sc;
                g.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat, c);
            }
            Part("древко", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.018f, 0.2f, 0.018f), "Стрела", ArrowC);
            Part("наконечник", PrimitiveType.Cube, new Vector3(0f, 0f, 0.2f), new Vector3(0.04f, 0.06f, 0.04f), "Стрела наконечник", ArrowTipC);
            Part("оперение", PrimitiveType.Cube, new Vector3(0f, 0f, -0.17f), new Vector3(0.06f, 0.06f, 0.008f), "Стрела оперение", ArrowFeatherC);
        }

        /// <summary>Излучатель лазера на стене (коробочка с линзой, без коллайдера) и луч-рисунок (тонкий цилиндр, не ребёнок излучателя:
        /// его длину PfLaser меняет масштабом). back — куда луч отбрасывает тело. onTime/offTime &gt; 0 — мигает.</summary>
        static PfLaser Laser(string n, Vector3 from, Vector3 dir, Vector3 back, float onTime, float offTime, float phase, Transform parent, Transform beams)
        {
            var root = new GameObject(n); root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(from + dir * 0.02f, Quaternion.LookRotation(dir));
            var la = root.AddComponent<PfLaser>(); la.back = back; la.onTime = onTime; la.offTime = offTime; la.phase = phase;
            Mark("корпус", PrimitiveType.Cube, from - dir * 0.0f + Vector3.up * 0.03f, new Vector3(0.12f, 0.12f, 0.12f), Quaternion.LookRotation(dir), "Излучатель", EmitterC, root.transform);
            Mark("линза", PrimitiveType.Sphere, from + dir * 0.05f, Vector3.one * 0.05f, Quaternion.identity, "Линза", LaserOffC, root.transform);
            la.lens = root.transform.Find("линза").GetComponent<Renderer>();
            la.lensOn = Mat("Луч", LaserC); la.lensOff = Mat("Линза", LaserOffC); la.lensWarn = Mat("Линза мигает", LaserWarnC);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder); b.name = n + ": луч"; Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(beams, false); b.transform.localScale = new Vector3(0.012f, 1f, 0.012f);
            b.GetComponent<MeshRenderer>().sharedMaterial = Mat("Луч", LaserC);
            b.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            la.beam = b.transform;
            return la;
        }

        /// <summary>Крыша укрытия: коллайдер-плита без рисунка (камера сверху видит героя) и редкие рейки-рисунок поперёк.</summary>
        static void Roof(string n, float x0, float x1, float y0, float y1, float z0, float z1, Transform parent)
        {
            var t = Box(n, x0, x1, y0, y1, z0, z1, "Крыша", RoofC, parent);
            t.GetComponent<MeshRenderer>().enabled = false;
            bool alongZ = (z1 - z0) > (x1 - x0);
            float len = alongZ ? z1 - z0 : x1 - x0; int cnt = Mathf.Max(2, Mathf.RoundToInt(len / 0.3f));
            for (int k = 0; k <= cnt; k++)
            {
                float u = Mathf.Lerp(alongZ ? z0 : x0, alongZ ? z1 : x1, k / (float)cnt);
                Vector3 c = alongZ ? new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, u) : new Vector3(u, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
                Vector3 sz = alongZ ? new Vector3(x1 - x0, y1 - y0, 0.05f) : new Vector3(0.05f, y1 - y0, z1 - z0);
                Mark(n + ": рейка", PrimitiveType.Cube, c, sz, Quaternion.identity, "Крыша", RoofC, parent);   // не ребёнок плиты: у той масштаб
            }
        }

        /// <summary>Заслонка лазера: плита 3 см за лучом (x0…x1, z0…z1); кисть держится за неё — луч гаснет.</summary>
        static void Shutter(PfLaser la, float x0, float x1, float z0, float z1, Transform parent)
        {
            var t = Box(la.name + ": заслонка", x0, x1, 0f, Pf01Layout.ShutterH, z0, z1, "Заслонка", ShutterC, parent);
            la.shutter = t.GetComponent<Collider>(); la.shutterR = t.GetComponent<Renderer>();
            la.shutterIdle = Mat("Заслонка", ShutterC); la.shutterHeld = Mat("Заслонка держат", ShutterHeldC);
        }

        /// <summary>Рычаг: основание (рисунок на полу), рукоять — кинематическое тело на оси; в покое наклонена от героя (от pullDir
        /// на 20°), тянут к себе — ход до 80°. Верх рукояти — не выше 0.4 над полом (хват). PfLever открывает двери на 35°.</summary>
        static void Lever(string n, Vector3 at, Vector3 away, PfDoor[] doors, Transform parent)
        {
            var root = new GameObject(n); root.transform.SetParent(parent, false); root.transform.position = at;
            Mark("основание", PrimitiveType.Cube, at + Vector3.up * 0.03f, new Vector3(0.3f, 0.06f, 0.3f), Quaternion.identity, "Рычаг основание", LeverBaseC, root.transform);
            Vector3 pivot = at + Vector3.up * 0.06f, axis = Vector3.Cross(Vector3.up, away).normalized;     // ось — поперёк наклона
            var arm = new GameObject(n + ": рукоять"); arm.transform.SetParent(parent, false);
            arm.transform.SetPositionAndRotation(pivot, Quaternion.AngleAxis(20f, axis));                    // наклон от героя
            var rb = arm.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            void Part(string pn, Vector3 lc, Vector3 sz, string mat, Color c)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = pn; g.transform.SetParent(arm.transform, false);
                g.transform.localPosition = lc; g.transform.localScale = sz; g.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat, c);
            }
            // ручка низко (верх ≈ 0.22 над опорой) и широкая: на 0.36 кисть до верха не доходила и садилась на пол рядом
            Part("стержень", new Vector3(0f, 0.06f, 0f), new Vector3(0.04f, 0.12f, 0.04f), "Рычаг", LeverC);
            Object.DestroyImmediate(arm.transform.Find("стержень").GetComponent<Collider>());   // стержень — рисунок: опущенный рычаг не зажимает тело
            Part("ручка", new Vector3(0f, 0.11f, 0f), new Vector3(0.3f, 0.06f, 0.3f), "Рычаг ручка", LeverHandleC);
            var lv = root.AddComponent<PfLever>(); lv.arm = rb; lv.axis = axis; lv.openAt = 15f; lv.doors = doors;
            var handle = arm.transform.Find("ручка");
            lv.handle = handle.GetComponent<Collider>(); lv.handleR = handle.GetComponent<Renderer>(); lv.idle = Mat("Рычаг ручка", LeverHandleC); lv.done = Mat("Рычаг сработал", MarkOnC);
        }

        /// <summary>Движущаяся платформа: кинематический Rigidbody + PfMover (своё, не Arm2Mover контроллера).</summary>
        static PfMover Mover(Transform t)
        {
            t.gameObject.isStatic = false;
            t.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            return t.gameObject.AddComponent<PfMover>();
        }

        [MenuItem("Fortress/Platformer/Build Level 01")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Pf01] сборка: выйди из Play"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Уровень: твёрдое").transform;
            var decor = new GameObject("Уровень: подписи и знаки").transform;
            float B = Pf01Layout.Bottom, H = Pf01Layout.WallH, T = Pf01Layout.WallT * 0.5f;
            float xA0 = Pf01Layout.XA0, xAB = Pf01Layout.XAB, xBC = Pf01Layout.XBC, xC1 = Pf01Layout.XC1, z0 = Pf01Layout.Z0, z1 = Pf01Layout.Z1;
            float aR = xAB - T, bL = xAB + T, bR = xBC - T, cL = xBC + T;     // внутренние края комнат по x

            // СТЕНЫ: внешние и между комнатами с дверями змейкой (низкие — соседнюю комнату видно); комнаты — Pf01Layout.RoomX
            var rx = Pf01Layout.RoomX; float xL = Pf01Layout.XLast;
            Box("Стена запад", xA0 - 0.2f, xA0, B, H, z0 - 0.2f, z1 + 0.2f, "Стена", WallC, world);
            Box("Стена восток", xL, xL + 0.2f, B, H, z0 - 0.2f, z1 + 0.2f, "Стена", WallC, world);
            Box("Стена юг", xA0, xL, B, H, z0 - 0.2f, z0, "Стена", WallC, world);
            Box("Стена север", xA0, xL, B, H, z1, z1 + 0.2f, "Стена", WallC, world);
            for (int i = 0; i + 1 < rx.Length - 1; i++)
            {
                bool north = Pf01Layout.DoorNorth(i);
                float wx = rx[i + 1], d0 = north ? Pf01Layout.DoorN0 : Pf01Layout.DoorS0, d1 = north ? Pf01Layout.DoorN1 : Pf01Layout.DoorS1;
                string ab = ((char)('A' + i)).ToString() + "|" + ((char)('B' + i)).ToString();
                Box("Стена " + ab, wx - T, wx + T, B, H, z0, d0, "Стена", WallC, world);
                Box("Стена " + ab + " (за дверью)", wx - T, wx + T, B, H, d1, z1, "Стена", WallC, world);
                Box("Дверь " + ab + ": пол", wx - T, wx + T, B, 0f, d0, d1, "Пол", GroundC, world);
            }

            // КОМНАТА A — зона 1, сложная поверхность (обучение)
            {
                float rz0 = Pf01Layout.ReliefZ0, rz1 = Pf01Layout.ReliefZ1;
                Box("A пол старта", xA0, aR, B, 0f, z0, rz0, "Пол", GroundC, world);
                Box("A пол под рельефом (ниже сетки: одна поверхность для хвата)", xA0, aR, B, -0.1f, rz0, rz1, "Пол", GroundC, world);
                Relief(world);
                Box("A валун R1 (обойти справа)", xA0, -0.6f, 0f, 0.6f, 3.0f, 3.6f, "Камень", RockC, world);
                Box("A валун R3 (стенка тупичка)", 1.6f, 2.0f, 0f, 0.6f, 2.4f, 4.6f, "Камень", RockC, world);
                Box("A валун R2 (крыша тупичка)", 1.6f, aR, 0f, 0.6f, 4.6f, 5.2f, "Камень", RockC, world);
                Box("A валун R4 (развилка)", -2.0f, 1.0f, 0f, 0.6f, 6.0f, 6.6f, "Камень", RockC, world);
                float s0 = Pf01Layout.StepZ0, t0 = Pf01Layout.TerraceZ0, t1 = Pf01Layout.TerraceZ1, tt = Pf01Layout.TerraceTop;
                Box("A пол перед террасой", xA0, aR, B, 0f, rz1, s0, "Пол", GroundC, world);
                Box("A ступенька 0.15 (левый рукав)", xA0, -1f, B, Pf01Layout.StepTop, s0, t0, "Ступень0", StepA, world);
                Box("A забор 0.8 (не перелезть)", -1f, 1f, B, 0.8f, s0, t0, "Камень", RockC, world);
                Box("A пол у ступени 0.4 (правый рукав)", 1f, aR, B, 0f, s0, t0, "Пол", GroundC, world);
                Box("A терраса 0.4", xA0, aR, B, tt, t0, t1, "Ступень1", StepB, world);
                Ramp("A спуск 20°", xA0, aR, t1, tt, Pf01Layout.RampAEnd, 0f, world);
                float px = Pf01Layout.PitAX1, pz0 = Pf01Layout.PitAZ0, pz1 = Pf01Layout.PitAZ1;
                Box("A пол у двери", px, aR, B, 0f, Pf01Layout.RampAEnd, z1, "Пол", GroundC, world);
                Box("A пол перед ямой", xA0, px, B, 0f, Pf01Layout.RampAEnd, pz0, "Пол", GroundC, world);
                Box("A пол за ямой", xA0, px, B, 0f, pz1, z1, "Пол", GroundC, world);
                Ramp("A мелкая яма: въезд 25°", xA0, px, pz0, 0f, Pf01Layout.PitABottom, -Pf01Layout.PitADepth, world);
                Box("A мелкая яма 0.3: дно (выход — ступень 0.3 на восток или север)", xA0, px, B, -Pf01Layout.PitADepth, Pf01Layout.PitABottom, pz1, "Яма", PitC, world);
            }

            // КОМНАТА B — зона 2, ловушки (идёт на юг)
            {
                float pb0 = Pf01Layout.PitBZ0, pb1 = Pf01Layout.PitBZ1, pd = Pf01Layout.PitBDepth;
                Box("B пол (север и середина)", bL, bR, B, 0f, pb1, z1, "Пол", GroundC, world);
                Box("B пол (юг, к двери)", bL, bR, B, 0f, z0, pb0, "Пол", GroundC, world);
                Box("B стена A (проход у востока)", bL, Pf01Layout.WallAx1, 0f, H, Pf01Layout.WallAz, Pf01Layout.WallAz + 0.4f, "Стена", WallC, world);
                Box("B стена C (проход у запада)", Pf01Layout.WallCBx0, bR, 0f, H, Pf01Layout.WallCz, Pf01Layout.WallCz + 0.4f, "Стена", WallC, world);
                Box("B стена B (проход у запада; между C и B — тупик)", Pf01Layout.WallCBx0, bR, 0f, H, Pf01Layout.WallBz, Pf01Layout.WallBz + 0.4f, "Стена", WallC, world);
                Box("B узкая тропа 0.6 у западной стены", bL, Pf01Layout.PathWx1, B, 0f, pb0, pb1, "Ступень0", StepA, world);
                Box("B широкая тропа 1.3 у восточной стены", Pf01Layout.PathEx0, bR, B, 0f, pb0, pb1, "Ступень0", StepA, world);
                Box("B яма 0.8: дно", Pf01Layout.PathWx1, Pf01Layout.PathEx0, B, -pd, pb0, pb1, "Яма", PitC, world);
                Ramp("B яма: выход 20° на юг", Pf01Layout.ExitBx0, Pf01Layout.ExitBx1, pb0, 0f, pb0 + pd / Mathf.Tan(20f * Mathf.Deg2Rad), -pd, world);
            }

            // КОМНАТА C — зона 3, платформы над рвом (идёт на север)
            {
                float m0 = Pf01Layout.MoatZ0, m1 = Pf01Layout.MoatZ1, md = Pf01Layout.MoatDepth, g = Pf01Layout.Gap, pt = Pf01Layout.PlatT, ih = Pf01Layout.IsleHalf;
                float xw = Pf01Layout.LineW, xe = Pf01Layout.LineE;
                Box("C южный берег", cL, xC1, B, 0f, z0, m0, "Пол", GroundC, world);
                Box("C ров: дно", cL, xC1, B, -md, m0, m1, "Яма", PitC, world);
                // выходы изо рва — лесенки в южных углах: 3 ступени по 0.27 (подъём героя до 0.4), ступень 0.5 вглубь
                foreach (var (sx0, sx1, side) in new[] { (cL, cL + Pf01Layout.ExitCW, "запад"), (xC1 - Pf01Layout.ExitCW, xC1, "восток") })
                    for (int k = 1; k <= 3; k++)
                    {
                        float top = -md + md * k / 3f, zf = m0 + Pf01Layout.StairTread * (4 - k);
                        Box($"C ров: лесенка ({side}) {k}", sx0, sx1, B, top, m0, zf, k % 2 == 0 ? "Ступень1" : "Ступень0", k % 2 == 0 ? StepB : StepA, world);
                    }
                Box("C северный берег", cL, xC1, B, 0f, m1, z1, "Пол", GroundC, world);

                // западный путь: челнок A → островок 1 → карусель → островок 2 → челнок B поперёк
                ArcIsland("C островок 1", xw, Pf01Layout.Isle1Z0, -1f, ih, -md, world);
                ArcIsland("C островок 2", xw, Pf01Layout.Isle2Z1, +1f, ih, -md, world);
                float a = Pf01Layout.ShuttleA, az0 = m0 + g, aw = Pf01Layout.ShuttleAW * 0.5f;
                var sa = Mover(Box("C челнок A (вдоль)", xw - aw, xw + aw, -pt, 0f, az0, az0 + a, "Платформа", PlatC, world));
                sa.axis = Vector3.forward; sa.travel = Pf01Layout.Isle1Z0 - g - (az0 + a); sa.speed = Pf01Layout.ShuttleASpeed; sa.dwell = 8f;   // 8 с: перебраться на островок одной рукой (5 с — тело не успевало и падало в щель)

                var car = GameObject.CreatePrimitive(PrimitiveType.Cylinder); car.name = "C карусель";
                Object.DestroyImmediate(car.GetComponent<Collider>());
                car.transform.SetParent(world, false);
                float r = Pf01Layout.CarouselR;
                car.transform.SetPositionAndRotation(new Vector3(xw, -pt * 0.5f, Pf01Layout.CarouselZ), Quaternion.identity);
                car.transform.localScale = new Vector3(2f * r, pt * 0.5f, 2f * r);          // цилиндр Unity — высота 2
                car.GetComponent<MeshRenderer>().sharedMaterial = Mat("Платформа", PlatC);
                var mc = car.AddComponent<MeshCollider>(); mc.sharedMesh = car.GetComponent<MeshFilter>().sharedMesh; mc.convex = true;
                var cm = Mover(car.transform); cm.travel = 0f; cm.spin = Pf01Layout.CarouselSpin;
                Mark("C карусель: полоса", PrimitiveType.Cube, car.transform.position + Vector3.up * (pt * 0.5f + 0.003f), Vector3.one, Quaternion.identity, "Монета", CoinC, car.transform);
                var stripe = car.transform.GetChild(car.transform.childCount - 1);      // размер в мире: делим на масштаб карусели
                stripe.localScale = new Vector3(0.08f / (2f * r), 0.005f / (pt * 0.5f), 0.9f);

                float bz0 = Pf01Layout.Isle2Z1 + g, bz1 = m1 - g, bw = Pf01Layout.ShuttleBW * 0.5f, sw = Pf01Layout.ShuttleBSwing;
                var sb = Mover(Box("C челнок B (поперёк)", xw - sw - bw, xw - sw + bw, -pt, 0f, bz0, bz1, "Платформа", PlatC, world));
                sb.axis = Vector3.right; sb.travel = 2f * sw; sb.speed = Pf01Layout.ShuttleBSpeed; sb.dwell = 8f;

                // восточный путь: длинный челнок C через весь ров (медленно, надёжно); рядом — тупиковый островок с монетой
                var sc = Mover(Box("C длинный челнок C", xe - aw, xe + aw, -pt, 0f, az0, az0 + a, "Платформа", PlatC, world));
                sc.axis = Vector3.forward; sc.travel = (m1 - g) - (az0 + a); sc.speed = Pf01Layout.ShuttleCSpeed; sc.dwell = 8f;
                Box("C тупиковый островок (сойти с длинного на ходу)", Pf01Layout.DeadIsleX0, Pf01Layout.DeadIsleX1, -md, 0f, Pf01Layout.DeadIsleZ0, Pf01Layout.DeadIsleZ1, "Ступень0", StepA, world);
            }

            // КОМНАТА D — зона 4, ломкий мост (идёт на юг)
            {
                float xd0 = Pf01Layout.XD0 + T, xd1 = Pf01Layout.XD1 - T, p0 = Pf01Layout.PitDZ0, p1 = Pf01Layout.PitDZ1, pd = Pf01Layout.PitDDepth, g = Pf01Layout.Gap;
                float xw = Pf01Layout.DLineW, xe = Pf01Layout.DLineE;
                Box("D северный берег", xd0, xd1, B, 0f, p1, z1, "Пол", GroundC, world);
                Box("D южный берег", xd0, xd1, B, 0f, z0, p0, "Пол", GroundC, world);
                Box("D яма: дно", xd0, xd1, B, -pd, p0, p1, "Яма", PitC, world);
                // выходы — лесенки в северных углах и посередине (4 ступени по 0.325, ступень 0.5 вглубь): назад, к началу зоны
                foreach (var (sx0, sx1, side) in new[] { (xd0, xd0 + Pf01Layout.DStairX, "запад"), (Pf01Layout.DStairMid - Pf01Layout.DStairMidHalf, Pf01Layout.DStairMid + Pf01Layout.DStairMidHalf, "середина"), (xd1 - Pf01Layout.DStairX, xd1, "восток") })
                    for (int k = 1; k <= Pf01Layout.DStairSteps; k++)
                    {
                        int N = Pf01Layout.DStairSteps;
                        float top = -pd + pd * k / N, zs = p1 - Pf01Layout.StairTread * (N + 1 - k);
                        Box($"D яма: лесенка ({side}) {k}", sx0, sx1, B, top, zs, p1, k % 2 == 0 ? "Ступень1" : "Ступень0", k % 2 == 0 ? StepB : StepA, world);
                    }
                // западный путь: мост W1 (быстрые доски) → островок 1 → два челнока в такт → островок 2 → мост W2
                Bridge("D мост W1", xw, p1, Pf01Layout.DIsle1Z1, Vector3.back, Pf01Layout.CreakFast, world, fixedStart: true);
                float ih = Pf01Layout.DIsleHalf;
                IslePost("D островок 1", xw - ih, xw + ih, Pf01Layout.DIsle1Z0, Pf01Layout.DIsle1Z1, pd, world);
                IslePost("D островок 2", xw - ih, xw + ih, Pf01Layout.DIsle2Z0, Pf01Layout.DIsle2Z1, pd, world);
                float L = Pf01Layout.DSyncL, sw = Pf01Layout.DSyncW * 0.5f, pt = Pf01Layout.PlatT, tr = Pf01Layout.DSyncTravel;
                float s1z1 = Pf01Layout.DIsle1Z0 - g, s2z0 = Pf01Layout.DIsle2Z1 + g;
                var s1 = Mover(Box("D челнок 1 (в такт)", xw - sw, xw + sw, -pt, 0f, s1z1 - L, s1z1, "Платформа", PlatC, world));
                s1.axis = Vector3.back; s1.travel = tr; s1.speed = Pf01Layout.DSyncSpeed; s1.dwell = Pf01Layout.DSyncDwell;
                var s2 = Mover(Box("D челнок 2 (в такт)", xw - sw, xw + sw, -pt, 0f, s2z0, s2z0 + L, "Платформа", PlatC, world));
                s2.axis = Vector3.forward; s2.travel = tr; s2.speed = Pf01Layout.DSyncSpeed; s2.dwell = Pf01Layout.DSyncDwell;   // та же фаза: у островков вместе, посередине вместе
                Bridge("D мост W2", xw, Pf01Layout.DIsle2Z0, p0, Vector3.back, Pf01Layout.CreakFast, world, fixedEnd: true);
                // восточный путь: длинный мост (доски держат дольше) с островком посередине; от островка на восток — тупик у стены
                float mh = Pf01Layout.DMidHalf, mz0 = Pf01Layout.DMidZ0, mz1 = Pf01Layout.DMidZ1;
                Bridge("D мост E1", xe, p1, mz1, Vector3.back, Pf01Layout.CreakSlow, world, fixedStart: true);
                IslePost("D средний островок", xe - mh, xe + mh, mz0, mz1, pd, world);
                Bridge("D мост E2", xe, mz0, p0, Vector3.back, Pf01Layout.CreakSlow, world, fixedEnd: true);
                Bridge("D мост в тупик", (mz0 + mz1) * 0.5f, xe + mh, Pf01Layout.DDeadX0, Vector3.right, Pf01Layout.CreakFast, world);
                IslePost("D тупиковый островок", Pf01Layout.DDeadX0, Pf01Layout.DDeadX1, mz0, mz1, pd, world);
            }

            // КОМНАТА E — зона 5, стрелы (идёт на север)
            {
                float xe0 = Pf01Layout.XE0 + T, xe1 = Pf01Layout.XE1 - T, ez0 = Pf01Layout.EZ0, ez1 = Pf01Layout.EZ1, tx = Pf01Layout.ETrenchX1, fx = Pf01Layout.EFieldX1, pd = Pf01Layout.EPitDepth;
                Box("E южный пол", xe0, xe1, B, 0f, z0, ez0, "Пол", GroundC, world);
                Box("E северный пол", xe0, xe1, B, 0f, ez1, z1, "Пол", GroundC, world);
                Box("E траншея 0.3: дно (стрелы летят поверху)", xe0, tx, B, -Pf01Layout.ETrenchDepth, ez0, ez1, "Яма", PitC, world);
                Box("E поле: пол под кочками", tx, fx, B, -0.1f, ez0, ez1, "Пол", GroundC, world);
                ReliefMesh("E кочки", "ReliefE", tx, fx, ez0, ez1, Pf01Layout.ReliefE, world);
                // у краёв поля к траншее и яме — кромки до 0: иначе между краем сетки (0) и полом под ней (−0.1) щель, куда лезет кисть
                Box("E поле: кромка у траншеи", tx, tx + 0.03f, B, 0f, ez0, ez1, "Пол", GroundC, world);
                Box("E поле: кромка у ямы", fx - 0.03f, fx, B, 0f, ez0, ez1, "Пол", GroundC, world);
                foreach (float hz in Pf01Layout.EHumps)
                {
                    float r = Pf01Layout.EHumpRun, hh = Pf01Layout.EHumpH;
                    Ramp($"E горб {hz:F1}: подъём", tx, fx, hz - r, 0f, hz, hh, world);
                    Ramp($"E горб {hz:F1}: спуск", tx, fx, hz + r, 0f, hz, hh, world);
                }
                Box("E яма 1.0: дно", fx, xe1, B, -pd, ez0, ez1, "Яма", PitC, world);
                for (int k = 1; k <= 3; k++)   // лесенка во всю ширину ямы у южного края: 3 ступени по 0.33, ступень 0.5 вглубь
                    Box($"E яма: лесенка {k}", fx, xe1, B, -pd + pd * k / 3f, ez0, ez0 + Pf01Layout.StairTread * (4 - k), k % 2 == 0 ? "Ступень1" : "Ступень0", k % 2 == 0 ? StepB : StepA, world);
                Box("E мыс над ямой (тупик)", fx, Pf01Layout.ECapeX1, B, 0f, Pf01Layout.ECapeZ0, Pf01Layout.ECapeZ1, "Ступень0", StepA, world);
                var arrowsRoot = new GameObject("E стрелы").transform;
                for (int i = 0; i < Pf01Layout.ELanes.Length; i++)
                    Launcher($"E мишень {i + 1}", new Vector3(xe0, Pf01Layout.EArrowY, Pf01Layout.ELanes[i]), Vector3.right, Pf01Layout.EPeriod, Pf01Layout.ELanePhase[i], world, arrowsRoot);
            }

            // КОМНАТА F — зона 6, лазеры (идёт на юг)
            {
                float xf0 = Pf01Layout.XF0 + T, xf1 = Pf01Layout.XF1 - T, dx = Pf01Layout.FDivX, ly = Pf01Layout.LaserY;
                Box("F пол", xf0, xf1, B, 0f, z0, z1, "Пол", GroundC, world);
                Box("F стенка 0.8 между коридорами", dx - 0.1f, dx + 0.1f, 0f, H, Pf01Layout.FDivZ0, Pf01Layout.FDivZ1, "Стена", WallC, world);
                var beams = new GameObject("F лучи").transform;
                for (int i = 0; i < Pf01Layout.FBeams.Length; i++)
                {
                    float bz = Pf01Layout.FBeams[i];
                    var lw = Laser($"F луч запад {i + 1} (всегда)", new Vector3(dx - 0.1f, ly, bz), Vector3.left, Vector3.forward, 0f, 0f, 0f, world, beams);
                    Shutter(lw, xf0, dx - 0.1f, bz - Pf01Layout.ShutterFar, bz - Pf01Layout.ShutterNear, world);
                    Laser($"F луч восток {i + 1} (мигает)", new Vector3(xf1, ly, bz), Vector3.left, Vector3.forward, Pf01Layout.FPulseOn, Pf01Layout.FPulseOff, Pf01Layout.FPulsePhase[i], world, beams);
                }
                // загон-тупик в северо-восточном углу: стенки 0.8, вход с запада, в проёме и внутри — по лучу
                float px = Pf01Layout.FPenX0, pz = Pf01Layout.FPenZ0;
                Box("F загон: южная стенка", px, xf1, 0f, H, pz, pz + 0.2f, "Стена", WallC, world);
                Box("F загон: западная стенка (юг)", px, px + 0.2f, 0f, H, pz + 0.2f, Pf01Layout.FPenDoor0, "Стена", WallC, world);
                Box("F загон: западная стенка (север)", px, px + 0.2f, 0f, H, Pf01Layout.FPenDoor1, z1, "Стена", WallC, world);
                var l1 = Laser("F загон: луч в проёме", new Vector3(px + 0.1f, ly, Pf01Layout.FPenDoor0), Vector3.forward, Vector3.left, 0f, 0f, 0f, world, beams);
                Shutter(l1, px + 0.1f + Pf01Layout.ShutterNear, px + 0.1f + Pf01Layout.ShutterFar, Pf01Layout.FPenDoor0, Pf01Layout.FPenDoor1, world);
                var l2 = Laser("F загон: луч внутри", new Vector3(px + 0.9f, ly, pz + 0.2f), Vector3.forward, Vector3.left, 0f, 0f, 0f, world, beams);
                Shutter(l2, px + 0.9f + Pf01Layout.ShutterNear, px + 0.9f + Pf01Layout.ShutterFar, pz + 0.2f, z1, world);
            }

            // КОМНАТА G — зона 7, страж (идёт на север)
            PfGuardTrap gTrap; PfGuard gGuard;
            {
                float xg0 = Pf01Layout.XG0 + T, xg1 = Pf01Layout.XG1 - T, tx = Pf01Layout.TunX, th = Pf01Layout.TunHalf, tw = Pf01Layout.TunWall, h = Pf01Layout.TunH, rf = Pf01Layout.TunRoof;
                Box("G пол", xg0, xg1, B, 0f, z0, z1, "Пол", GroundC, world);
                // укрытия — навесы 0.9 на тонких столбах, без боковых стенок (у стенки тело прижимается и не отлипает — бот застревал):
                // стражу (1.8) под навес не пройти, под крышей героя не видно и не достать. T1, T2 (между ними и после — просветы),
                // T3 поворачивает на восток в T4 вдоль севера; у восточной стены — навесы обхода
                void Canopy(string n, float x0, float x1, float cz0, float cz1)
                {
                    Roof(n + ": крыша", x0, x1, h, h + rf, cz0, cz1, world);
                    bool alongZ = (cz1 - cz0) > (x1 - x0); float len = alongZ ? cz1 - cz0 : x1 - x0;
                    int cnt = Mathf.Max(1, Mathf.CeilToInt(len / 1.6f));
                    for (int k = 0; k <= cnt; k++)
                    {
                        float u = Mathf.Lerp(alongZ ? cz0 : x0, alongZ ? cz1 : x1, k / (float)cnt);
                        foreach (float side in new[] { 0f, 1f })
                        {
                            float px = alongZ ? Mathf.Lerp(x0, x1, side) : u, pz = alongZ ? u : Mathf.Lerp(cz0, cz1, side);
                            px = Mathf.Clamp(px, x0 + 0.04f, x1 - 0.04f); pz = Mathf.Clamp(pz, cz0 + 0.04f, cz1 - 0.04f);
                            Mark(n + ": столб", PrimitiveType.Cube, new Vector3(px, h * 0.5f, pz), new Vector3(0.08f, h, 0.08f), Quaternion.identity, "Стена", WallC, world);   // рисунок без коллайдера: о столб у входа тело цеплялось
                        }
                    }
                }
                foreach (var (sz0, sz1) in Pf01Layout.TunSegs)
                {
                    bool last = sz1 > 12f; float ez = Pf01Layout.TunEz;
                    Canopy($"G навес T {sz0:F1}", tx - th, tx + th, sz0, last ? ez + th : sz1);
                }
                Canopy("G навес T4", tx + th, Pf01Layout.TunEx1, Pf01Layout.TunEz - th, Pf01Layout.TunEz + th);
                foreach (var (sz0, sz1) in Pf01Layout.NavSegs)
                    Canopy($"G навес обхода {sz0:F1}", Pf01Layout.NavX - Pf01Layout.NavHalf, xg1, sz0, sz1);
                // ниша-тупик у поста A (вход с юга)
                Box("G ниша: западная стенка", Pf01Layout.NookX0 - tw, Pf01Layout.NookX0, 0f, h, Pf01Layout.NookZ0, Pf01Layout.NookZ1 + tw, "Стена", WallC, world);
                Box("G ниша: восточная стенка", Pf01Layout.NookX1, Pf01Layout.NookX1 + tw, 0f, h, Pf01Layout.NookZ0, Pf01Layout.NookZ1 + tw, "Стена", WallC, world);
                Box("G ниша: северная стенка", Pf01Layout.NookX0, Pf01Layout.NookX1, 0f, h, Pf01Layout.NookZ1, Pf01Layout.NookZ1 + tw, "Стена", WallC, world);
                Roof("G ниша: крыша", Pf01Layout.NookX0 - tw, Pf01Layout.NookX1 + tw, h, h + rf, Pf01Layout.NookZ0, Pf01Layout.NookZ1 + tw, world);
                // клетка (тюрьма): стенки 1.0 из решёток, южная — только сверху: снизу выход 0.35 (герою пролезть, стражу нет)
                float cx0 = Pf01Layout.CageX0, cx1 = Pf01Layout.CageX1, cz0 = Pf01Layout.CageZ0, cz1 = Pf01Layout.CageZ1, ch = Pf01Layout.CageH, cg = Pf01Layout.CageGap;
                Box("G клетка: западная решётка", cx0 - tw, cx0, 0f, ch, cz0 - tw, cz1 + tw, "Решётка", BarsC, world);
                Box("G клетка: восточная решётка", cx1, cx1 + tw, 0f, ch, cz0 - tw, cz1 + tw, "Решётка", BarsC, world);
                Box("G клетка: северная решётка", cx0, cx1, 0f, ch, cz1, cz1 + tw, "Решётка", BarsC, world);
                Box("G клетка: южная решётка (снизу выход)", cx0, cx1, cg, ch, cz0 - tw, cz0, "Решётка", BarsC, world);
                // плита в T1 и ловушка над постом A
                var trapGo = new GameObject("G ловушка-клетка над постом A"); trapGo.transform.SetParent(world, false);
                trapGo.transform.position = Pf01Layout.PostA + Vector3.up * Pf01Layout.TrapHang;
                trapGo.AddComponent<Rigidbody>().isKinematic = true;
                gTrap = trapGo.AddComponent<PfGuardTrap>(); float ts = Pf01Layout.TrapSize * 0.5f, tH = 1.6f;
                gTrap.size = new Vector3(Pf01Layout.TrapSize, tH, Pf01Layout.TrapSize); gTrap.hang = Pf01Layout.TrapHang;
                Vector3 tc = trapGo.transform.position;
                void TrapBar(string n, Vector3 c, Vector3 sz) { var t = Box(n, c.x - sz.x * 0.5f, c.x + sz.x * 0.5f, c.y - sz.y * 0.5f, c.y + sz.y * 0.5f, c.z - sz.z * 0.5f, c.z + sz.z * 0.5f, "Решётка", BarsC, trapGo.transform); t.gameObject.isStatic = false; }
                TrapBar("решётка запад", tc + new Vector3(-ts, tH * 0.5f, 0f), new Vector3(0.05f, tH, Pf01Layout.TrapSize));
                TrapBar("решётка восток", tc + new Vector3(ts, tH * 0.5f, 0f), new Vector3(0.05f, tH, Pf01Layout.TrapSize));
                TrapBar("решётка юг", tc + new Vector3(0f, tH * 0.5f, -ts), new Vector3(Pf01Layout.TrapSize, tH, 0.05f));
                TrapBar("решётка север", tc + new Vector3(0f, tH * 0.5f, ts), new Vector3(Pf01Layout.TrapSize, tH, 0.05f));
                TrapBar("решётка верх", tc + new Vector3(0f, tH, 0f), new Vector3(Pf01Layout.TrapSize, 0.05f, Pf01Layout.TrapSize));
                var plateGo = new GameObject("G плита (роняет клетку на пост A)"); plateGo.transform.SetParent(world, false);
                plateGo.transform.position = new Vector3(tx, 0f, (Pf01Layout.PlateZ0 + Pf01Layout.PlateZ1) * 0.5f);
                var plate = plateGo.AddComponent<PfPlate>(); plate.size = new Vector2(th * 2f, Pf01Layout.PlateZ1 - Pf01Layout.PlateZ0); plate.trap = gTrap;
                Mark("вид", PrimitiveType.Cube, plateGo.transform.position + Vector3.up * 0.004f, new Vector3(th * 2f - 0.04f, 0.01f, Pf01Layout.PlateZ1 - Pf01Layout.PlateZ0 - 0.04f), Quaternion.identity, "Плита", PlateC, plateGo.transform);
                plate.look = plateGo.transform.GetChild(0); plate.lookR = plate.look.GetComponent<Renderer>(); plate.up = Mat("Плита", PlateC); plate.pressed = Mat("Плита нажата", PlateOnC);

                // навмеш стража — только комната G (стены 0.8 и тоннели 0.45 — препятствия: шаг агента 0.4; под крышей 0.45 рост 1.8 не проходит)
                var navGo = new GameObject("G навмеш стража"); navGo.transform.SetParent(world, false);
                var surf = navGo.AddComponent<NavMeshSurface>();
                surf.agentTypeID = 0; surf.collectObjects = CollectObjects.Volume; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surf.center = new Vector3((xg0 + xg1) * 0.5f, 1f, (z0 + z1) * 0.5f); surf.size = new Vector3(xg1 - xg0 - 0.05f, 4f, z1 - z0 - 0.05f);
                surf.overrideVoxelSize = true; surf.voxelSize = 0.05f; surf.minRegionArea = 1f;
                Physics.SyncTransforms(); surf.BuildNavMesh();
                // крыши укрытий — после запекания триггеры: курсор героя ищет пол первым лучом из камеры, пропуская только триггеры
                // (Arm2Intent.FirstSurface) — сплошная крыша ловила курсор, кисть под навесом на пол не наводилась. Стражу под крышу
                // всё равно не пройти (навмеш запечён со сплошными), «укрыт ли герой» PfGuard.Covered проверяет по этим триггерам
                foreach (var col in world.GetComponentsInChildren<Collider>())
                    if (col.name.StartsWith("G ") && col.name.Contains("крыша")) col.isTrigger = true;
                if (surf.navMeshData != null)
                {
                    const string np = "Assets/Location/Platformer/Meshes/Platformer01_GuardNav.asset";
                    if (AssetDatabase.LoadMainAssetAtPath(np) != null) AssetDatabase.DeleteAsset(np);
                    AssetDatabase.CreateAsset(surf.navMeshData, np);
                }

                // страж: капсула 1.8 (кинематическая), голова, глаза; «рука» — отдельное кинематическое тело без коллайдера
                var g = new GameObject("G страж"); g.transform.SetParent(world, false);
                g.transform.SetPositionAndRotation(Pf01Layout.PostA, Quaternion.Euler(0f, 180f, 0f));
                var cap = g.AddComponent<CapsuleCollider>(); cap.radius = 0.3f; cap.height = 1.8f; cap.center = Vector3.up * 0.9f;
                g.AddComponent<Rigidbody>().isKinematic = true;
                gGuard = g.AddComponent<PfGuard>();
                Mark("тело", PrimitiveType.Capsule, g.transform.position + Vector3.up * 0.75f, new Vector3(0.55f, 0.75f, 0.4f), g.transform.rotation, "Страж", GuardC, g.transform);
                Mark("голова", PrimitiveType.Sphere, g.transform.position + Vector3.up * 1.62f, Vector3.one * 0.3f, g.transform.rotation, "Страж", GuardC, g.transform);
                Mark("глаз левый", PrimitiveType.Sphere, g.transform.position + g.transform.rotation * new Vector3(-0.07f, 1.66f, 0.13f), Vector3.one * 0.06f, g.transform.rotation, "Глаза", EyesC, g.transform);
                Mark("глаз правый", PrimitiveType.Sphere, g.transform.position + g.transform.rotation * new Vector3(0.07f, 1.66f, 0.13f), Vector3.one * 0.06f, g.transform.rotation, "Глаза", EyesC, g.transform);
                gGuard.eyes = new[] { g.transform.Find("глаз левый").GetComponent<Renderer>(), g.transform.Find("глаз правый").GetComponent<Renderer>() };
                gGuard.eyesCalm = Mat("Глаза", EyesC); gGuard.eyesAlert = Mat("Глаза тревога", EyesAlertC);
                var handGo = new GameObject("G страж: рука (без коллайдера)"); handGo.transform.SetParent(world, false);
                handGo.transform.position = g.transform.position + Vector3.up * 0.85f;
                gGuard.hand = handGo.AddComponent<Rigidbody>(); gGuard.hand.isKinematic = true;
                Mark("кисть", PrimitiveType.Sphere, handGo.transform.position, Vector3.one * 0.14f, Quaternion.identity, "Страж", GuardC, handGo.transform);
                gGuard.postA = Pf01Layout.PostA; gGuard.postB = Pf01Layout.PostB;
                float ccx = (cx0 + cx1) * 0.5f, ccz = (cz0 + cz1) * 0.5f;
                gGuard.cageStand = new Vector3(ccx, 0f, cz1 + 0.75f); gGuard.cageAbove = new Vector3(ccx, 1.45f, ccz); gGuard.cageInside = new Vector3(ccx, 0.22f, ccz);
            }

            // КОМНАТА H — зона 8, лёд и батуты (идёт на юг)
            {
                float xh0 = Pf01Layout.XH0 + T, xh1 = Pf01Layout.XH1 - T, yb = Pf01Layout.HBasin, st = Pf01Layout.HStep;
                float iz0 = Pf01Layout.HIceZ0, iz1 = Pf01Layout.HIceZ1;
                Box("H северный пол", xh0, xh1, B, 0f, iz1, z1, "Пол", GroundC, world);
                var ice = Ramp("H ледяной спуск 8°", xh0, xh1, iz1, 0f, iz0, yb, world);
                ice.GetComponent<MeshRenderer>().sharedMaterial = Mat("Лёд", IceC); ice.gameObject.AddComponent<PfIce>();
                foreach (var r in Pf01Layout.HRocks)
                {
                    float y = Pf01Layout.HIceY(r.y);
                    Box($"H камень на льду {r.x:F1} {r.y:F1}", r.x - 0.25f, r.x + 0.25f, y - 0.4f, y + 0.5f, r.y - 0.25f, r.y + 0.25f, "Камень", RockC, world);
                }
                float sz0 = Pf01Layout.HStoneZ0;
                Box("H чаша", xh0, xh1, B, yb, sz0, iz0, "Пол", GroundC, world);
                Box("H чаша (под уступом и склоном)", xh0, xh1, B, yb, Pf01Layout.HExitZ, sz0, "Пол", GroundC, world);
                Box("H уступ (батут)", Pf01Layout.HLedgeX0, Pf01Layout.HLedgeX1, B, yb + st, Pf01Layout.HL1Z0, Pf01Layout.HL1Z1, "Ступень0", StepA, world);
                Box("H полка с монетой (тупик)", Pf01Layout.HShelfX0, Pf01Layout.HShelfX1, B, yb + st, Pf01Layout.HShelfZ0, Pf01Layout.HShelfZ1, "Ступень1", StepB, world);
                Box("H выход", xh0, xh1, B, 0f, z0, Pf01Layout.HExitZ, "Пол", GroundC, world);
                // склон 45° с камнями (зацепы руки, как на станции песочницы: ProtoNub — только для руки)
                Ramp("H склон 45° с камнями", Pf01Layout.HStoneX0, Pf01Layout.HStoneX1, sz0, yb, Pf01Layout.HExitZ, 0f, world);
                {
                    Vector3 a = new Vector3(0f, yb, sz0), b = new Vector3(0f, 0f, Pf01Layout.HExitZ);
                    Vector3 dirS = (b - a).normalized, nS = Vector3.Cross(dirS, Vector3.right); if (nS.y < 0f) nS = -nS;
                    float len = Vector3.Distance(a, b);
                    for (float al = 0.12f; al < len - 0.05f; al += 0.17f)
                        foreach (float sx in new[] { 56.9f, 57.5f, 58.1f })
                        {
                            Vector3 p = new Vector3(sx, a.y, a.z) + dirS * al + nS * 0.025f;
                            var nub = Solid($"H камень склона {sx:F1} {al:F2}", p, new Vector3(0.14f, 0.05f, 0.06f), Quaternion.LookRotation(dirS, nS), "Камень", RockC, world);
                            nub.gameObject.isStatic = false; nub.gameObject.AddComponent<Fortress.Hero.Proto.ProtoNub>();
                        }
                }
                // батуты: два к выходу (на юг) и один к полке (на восток)
                void Pad(string n, Vector3 at, Vector3 fwd, float forward)
                {
                    var pad = new GameObject(n); pad.transform.SetParent(world, false);
                    pad.transform.SetPositionAndRotation(at, Quaternion.LookRotation(fwd));
                    var pb = pad.AddComponent<PfBounce>(); pb.size = new Vector2(0.9f, 0.7f); pb.forward = forward;
                    Mark("пружина", PrimitiveType.Cube, at + Vector3.up * 0.004f, new Vector3(0.86f, 0.008f, 0.66f), pad.transform.rotation, "Батут", PadC, pad.transform);
                    pb.spring = pad.transform.GetChild(0); pb.padR = pb.spring.GetComponent<Renderer>(); pb.calm = Mat("Батут", PadC); pb.charged = Mat("Батут заряжен", PadOnC);
                }
                Pad("H батут 1 (в чаше)", new Vector3(Pf01Layout.HPadX, yb, Pf01Layout.HPadZ[0]), Vector3.back, 1.8f);
                Pad("H батут 2 (на уступе)", new Vector3(Pf01Layout.HPadX, yb + st, Pf01Layout.HPadZ[1]), Vector3.back, 1.8f);
                Pad("H батут 3 (к полке)", Pf01Layout.HPadSide, Vector3.back, 1.0f);
            }

            // КОМНАТА I — зона 9, рычаг и дверь (идёт на север)
            {
                float xi0 = Pf01Layout.XI0 + T, xi1 = Pf01Layout.XI1 - T, wz = Pf01Layout.IWallZ;
                Box("I пол", xi0, xi1, B, 0f, z0, z1, "Пол", GroundC, world);
                Box("I стенка запад", xi0, Pf01Layout.IGateX0, 0f, H, wz, wz + 0.2f, "Стена", WallC, world);
                Box("I стенка восток", Pf01Layout.IGateX1, xi1, 0f, H, wz, wz + 0.2f, "Стена", WallC, world);
                var gate = Box("I решётка (открывает рычаг)", Pf01Layout.IGateX0, Pf01Layout.IGateX1, 0f, H, wz, wz + 0.2f, "Решётка", BarsC, world);
                gate.gameObject.isStatic = false; gate.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                var door = gate.gameObject.AddComponent<PfDoor>(); door.lift = 1.0f;
                Box("I карман: южная стенка", Pf01Layout.IPocketX0, xi1, 0f, H, Pf01Layout.IPocketZ0 - 0.2f, Pf01Layout.IPocketZ0, "Стена", WallC, world);
                Box("I карман: северная стенка", Pf01Layout.IPocketX0, xi1, 0f, H, Pf01Layout.IPocketZ1, Pf01Layout.IPocketZ1 + 0.2f, "Стена", WallC, world);
                Lever("I рычаг A", Pf01Layout.ILeverA, Vector3.forward, new[] { door }, world);
                Lever("I рычаг B", Pf01Layout.ILeverB, Vector3.right, new[] { door }, world);
            }
            // КОМНАТА J — зона 10, финиш
            {
                float xj0 = 68f + T, xj1 = Pf01Layout.XLast - T;
                Box("J пол", xj0, xj1, B, 0f, z0, z1, "Пол", GroundC, world);
                var fin = new GameObject("J финиш (плита)"); fin.transform.SetParent(world, false); fin.transform.position = Pf01Layout.JFinish;
                fin.AddComponent<PfFinish>();
                Mark("плита", PrimitiveType.Cube, Pf01Layout.JFinish + Vector3.up * 0.005f, new Vector3(1.6f, 0.01f, 1.6f), Quaternion.identity, "Финиш", FinishC, fin.transform);
                Sign("ФИНИШ", Pf01Layout.JFinish + new Vector3(0f, 0f, 1.1f), decor, 180f);
            }

            // Монеты (на всех путях, без повторов), отметки, подписи зон, подсказки
            var coins = new System.Collections.Generic.List<Vector3>();
            void AddCoin(Vector3 p) { foreach (var c in coins) if ((c - p).sqrMagnitude < 0.3f * 0.3f) return; coins.Add(p); Coin(p, decor); }
            foreach (var z in Pf01Layout.Zones)
            {
                var face = Quaternion.Euler(0f, z.yaw, 0f);
                if (z.route != null && z.route.Length > 0) Checkpoint(z, face, decor);      // у «Старта» своей нет: возврат туда — старт уровня
                Sign(z.name, z.start + face * new Vector3(0f, 0f, -0.25f), decor, z.yaw);
                if (z.route != null) foreach (var p in z.route) AddCoin(p);
                if (z.alts != null) foreach (var alt in z.alts) foreach (var p in alt) AddCoin(p);
                if (z.side != null) foreach (var p in z.side) AddCoin(p);
            }
            foreach (var (at, yaw, text) in Pf01Layout.Hints) Hint(text, at, yaw, decor);
            var run = new GameObject("Забег (монеты, отметки, время, пауза)"); run.AddComponent<PfRun>(); run.AddComponent<PfPause>();

            var sun = new GameObject("Свет").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefab);
            if (!heroAsset) { Debug.LogError("[Pf01] нет префаба героя " + HeroPrefab); return; }
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
            hero.transform.SetPositionAndRotation(Pf01Layout.Zones[0].start, Quaternion.identity);

            EditorSceneManager.SaveScene(scene, ScenePath);
            // атмосфера HDRP новой сцены сохраняется как Untitled — дать ей имя сцены (как в песочнице)
            const string Unt = "Assets/Settings/HDRP/Scenes/Untitled_Atmosphere.asset", Own = "Assets/Settings/HDRP/Scenes/Platformer01_Atmosphere.asset";
            if (AssetDatabase.LoadMainAssetAtPath(Unt) != null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(Own) != null) AssetDatabase.DeleteAsset(Own);
                AssetDatabase.MoveAsset(Unt, Own);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[Pf01] уровень собран: " + ScenePath);
        }
    }
}
