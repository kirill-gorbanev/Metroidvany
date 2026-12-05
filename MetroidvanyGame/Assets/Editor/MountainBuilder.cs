using Fortress.Platformer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>ГОРА 01 (эпизод 9, план — design/mountain_01.md). Автор 2026-12-03: «взять террейн и руками поверх горы
    /// простроить маршруты», «прямой проход идёт в вершину, а не сбоку». Гора — террейн Unity (карта высот, правится
    /// кистями прямо в сцене, в том числе в Play: правки террейна сохраняются, это ассет). Маршрут здесь НЕ строится —
    /// его прокладывает автор руками.
    ///
    /// Два пункта меню:
    ///  * «Create Mountain Terrain (один раз)» — создаёт карту высот. Если она уже есть — НЕ трогает (там ручная работа).
    ///  * «Build Mountain 01» — собирает сцену вокруг уже существующего террейна: герой у подножия лицом к вершине,
    ///    флажок-сейв старта, свет. Террейн не меняет.</summary>
    public static class MountainBuilder
    {
        public const string ScenePath = "Assets/Scenes/Mountain01.unity";
        const string HeroPrefab = "Assets/Characters/Hero/HeroArm2.prefab";
        const string Dir = "Assets/Location/Mountain";
        const string MatDir = Dir + "/Materials";
        public const string TerrainPath = Dir + "/MountainTerrain.asset";

        // РАЗМЕРЫ ГОРЫ (метры). Герой — 0.3 м; шаг карты высот 64 / 1024 = 6.25 см.
        public const float Size = 64f, MaxH = 32f;
        public const int Res = 1025;
        public const float FootH = 2f;                                   // запас вниз: под подножием можно копать на 2 м
        public const float PeakH = 24f;                                  // вершина над подножием
        static readonly Vector2 Peak = new Vector2(32f, 42f);            // вершина (x, z) в метрах террейна
        const float PeakR = 30f;
        static readonly Vector2 StartXZ = new Vector2(32f, 7f);          // старт: у южного подножия, прямо на юг от вершины

        static readonly Color MarkC = new Color(0.35f, 0.60f, 0.75f), MarkSeenC = new Color(0.62f, 0.70f, 0.74f), MarkOnC = new Color(0.35f, 0.95f, 0.45f);

        static Material Mat(string n, Color c)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Dir, "Materials");
            string p = $"{MatDir}/{n}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = Fortress.Rendering.FortRender.NewLit(c, 0.25f, n); AssetDatabase.CreateAsset(m, p); }
            return m;
        }

        static float Ridge(float x, float z)
        {
            float sum = 0f, amp = 1f, f = 0.045f, norm = 0f;
            for (int o = 0; o < 5; o++)
            {
                float n = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * f + 31.7f * o, z * f + 17.3f * o) - 1f);
                sum += n * n * amp; norm += amp; amp *= 0.5f; f *= 2.1f;
            }
            return sum / norm;
        }

        /// <summary>Высота горы над нулём террейна (м): пик с вогнутым профилем (у подножия полого, к вершине круче) + гребни.</summary>
        static float Height(float x, float z)
        {
            float d = Vector2.Distance(new Vector2(x, z), Peak) / PeakR;
            float cone = Mathf.Pow(Mathf.Max(0f, 1f - d), 1.7f);
            float h = cone * (0.70f + 0.45f * Ridge(x, z)) * PeakH;
            h += 0.35f * (Mathf.PerlinNoise(x * 0.11f + 5f, z * 0.11f + 9f) - 0.5f) * Mathf.Clamp01(d * 1.2f);   // лёгкие волны подножия
            return FootH + h;
        }

        static TerrainLayer Layer(string n, Color c, float smooth)
        {
            string lp = $"{Dir}/Layer_{n}.terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(lp);
            if (l) return l;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "T_" + n };
            var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = c;
            tex.SetPixels(px); tex.Apply();
            AssetDatabase.CreateAsset(tex, $"{Dir}/T_{n}.asset");
            l = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(4f, 4f), smoothness = smooth, metallic = 0f };
            AssetDatabase.CreateAsset(l, lp);
            return l;
        }

        [MenuItem("Fortress/Mountain/Create Mountain Terrain (один раз)")]
        public static void CreateTerrainMenu() { Debug.Log(CreateTerrain(false)); }

        /// <summary>Создать карту высот горы. Существующую не трогает (force — только по прямому слову автора: сотрёт ручную работу).</summary>
        public static string CreateTerrain(bool force)
        {
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
            if (td && !force) return "[Mountain] террейн уже есть — не трогаю (в нём ручная работа): " + TerrainPath;
            if (!td) { td = new TerrainData(); AssetDatabase.CreateAsset(td, TerrainPath); }
            td.heightmapResolution = Res;
            td.size = new Vector3(Size, MaxH, Size);
            var hs = new float[Res, Res];
            for (int j = 0; j < Res; j++)
                for (int i = 0; i < Res; i++)
                    hs[j, i] = Mathf.Clamp01(Height(i * Size / (Res - 1), j * Size / (Res - 1)) / MaxH);
            td.SetHeights(0, 0, hs);

            // слои: снег на пологом и высоком, камень на крутом
            td.terrainLayers = new[] { Layer("Snow", new Color(0.86f, 0.90f, 0.95f), 0.45f), Layer("Rock", new Color(0.20f, 0.19f, 0.20f), 0.1f) };
            const int AR = 512; td.alphamapResolution = AR;
            var am = new float[AR, AR, 2];
            for (int j = 0; j < AR; j++)
                for (int i = 0; i < AR; i++)
                {
                    float u = i / (AR - 1f), v = j / (AR - 1f);
                    float steep = td.GetSteepness(u, v), hh = (td.GetInterpolatedHeight(u, v) - FootH) / PeakH;
                    float rock = Mathf.InverseLerp(34f, 46f, steep - 14f * Mathf.Clamp01(hh - 0.45f));   // выше — снег держится и на крутом
                    am[j, i, 0] = 1f - rock; am[j, i, 1] = rock;
                }
            td.SetAlphamaps(0, 0, am);
            EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            return "[Mountain] террейн создан: " + TerrainPath;
        }

        /// <summary>Нуль мира — точка старта на поверхности: террейн сдвинут так, что старт героя в (0, 0, 0).</summary>
        static Vector3 TerrainOrigin(TerrainData td)
        {
            float y = td.GetInterpolatedHeight(StartXZ.x / Size, StartXZ.y / Size);
            return new Vector3(-StartXZ.x, -y, -StartXZ.y);
        }

        static void Flag(string title, Vector3 at, float yaw, Transform parent)
        {
            var root = new GameObject("Флажок: " + title); root.transform.SetParent(parent, false);
            root.transform.position = at + Vector3.left * 0.4f;
            root.AddComponent<SphereCollider>().center = Vector3.up * 0.2f;
            var cp = root.AddComponent<PfCheckpoint>();
            cp.title = title; cp.spawn = at; cp.yaw = yaw;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder); post.name = "древко";
            Object.DestroyImmediate(post.GetComponent<Collider>());
            post.transform.SetParent(root.transform, false);
            post.transform.position = root.transform.position + Vector3.up * 0.3f; post.transform.localScale = new Vector3(0.03f, 0.3f, 0.03f);
            post.GetComponent<MeshRenderer>().sharedMaterial = Mat("Отметка была", MarkSeenC);
            var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube); cloth.name = "полотнище";
            Object.DestroyImmediate(cloth.GetComponent<Collider>());
            cloth.transform.SetParent(root.transform, false);
            cloth.transform.position = root.transform.position + new Vector3(0.11f, 0.5f, 0f); cloth.transform.localScale = new Vector3(0.2f, 0.14f, 0.01f);
            cloth.GetComponent<MeshRenderer>().sharedMaterial = Mat("Отметка", MarkC);
            cp.post = cloth.GetComponent<Renderer>();
            cp.idle = Mat("Отметка", MarkC); cp.visited = Mat("Отметка была", MarkSeenC); cp.active = Mat("Отметка горит", MarkOnC);
        }

        // КАМНИ-ЗАЦЕПЫ на первом крутом участке прямой к вершине (автор 2026-12-03: «по такому склону уже интересно —
        // накинуть сверху вспомогательные: камни для зацепиться»). Модель — готовый камень из набора (Kits/Prefabs/Extra/Stone*),
        // зацеп для руки — маркер ProtoNub с коробкой-коллайдером без картинки (как камни склона уровня 01).
        public const string RocksRoot = "Гора: камни-зацепы";
        const float RocksZ0 = 11f, RocksZ1 = 25f, RocksStep = 0.22f, RocksStepLow = 0.17f, RocksMinSteep = 20f;   // верхний шаг 0.3 давал дыры: на склоне 37° следующий камень в 0.61 м от плеча (рука 0.62)
        static readonly string[] StonePrefabs = { "Assets/Kits/Prefabs/Extra/Stone1.prefab", "Assets/Kits/Prefabs/Extra/Stone2.prefab", "Assets/Kits/Prefabs/Extra/Stone3.prefab" };

        [MenuItem("Fortress/Mountain/Scatter Grab Rocks (первый склон)")]
        public static void ScatterRocksMenu() { Debug.Log(ScatterRocks()); }

        /// <summary>Расставить камни-зацепы в открытой сцене Mountain01. Свой корень пересоздаёт, остальное не трогает.</summary>
        public static string ScatterRocks()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var td = terrain.terrainData; Vector3 org = terrain.transform.position;
            var old = GameObject.Find(RocksRoot); if (old) Object.DestroyImmediate(old);
            var root = new GameObject(RocksRoot).transform;
            var rnd = new System.Random(9); float R() => (float)rnd.NextDouble();
            int n = 0;
            // плотность (автор 2026-12-03: «застрял — надо больше плотность камней, и к верху можно всё меньше»):
            // внизу ряд через RocksStepLow и три камня в ряду (как на склоне уровня 01), к верху — до RocksStep и два камня
            int row = 0;
            for (float z = RocksZ0; z <= RocksZ1; row++)
            {
                float k01 = Mathf.InverseLerp(RocksZ0, RocksZ1, z);
                float mid = 0.6f * Mathf.Sin(z * 0.5f);                       // полоса камней слегка петляет
                float[] cols = k01 < 0.6f ? new[] { -0.4f, 0f, 0.4f } : new[] { -0.3f, 0.3f };
                z += Mathf.Lerp(RocksStepLow, RocksStep, k01);
                foreach (float col in cols)
                {
                    float x = mid + col + (row % 2 == 0 ? 0.1f : -0.1f) + (R() - 0.5f) * 0.1f, zz = z + (R() - 0.5f) * 0.06f;
                    float u = (x - org.x) / td.size.x, v = (zz - org.z) / td.size.z;
                    if (td.GetSteepness(u, v) < RocksMinSteep) continue;
                    Vector3 nrm = td.GetInterpolatedNormal(u, v);
                    Vector3 p = new Vector3(x, td.GetInterpolatedHeight(u, v) + org.y, zz);
                    Vector3 upSlope = Vector3.ProjectOnPlane(Vector3.forward, nrm).normalized;
                    var rock = new GameObject($"камень-зацеп {n + 1}").transform; rock.SetParent(root, false);
                    rock.SetPositionAndRotation(p, Quaternion.LookRotation(upSlope, nrm));
                    // зацеп: коробка 0.16 × 0.05 × 0.07 поперёк склона, верх на 5 см над поверхностью
                    var nub = new GameObject("зацеп"); nub.transform.SetParent(rock, false);
                    nub.transform.localPosition = new Vector3(0f, 0.025f, 0f); nub.transform.localScale = new Vector3(0.16f, 0.05f, 0.07f);
                    nub.AddComponent<BoxCollider>(); nub.AddComponent<Fortress.Hero.Proto.ProtoNub>();
                    // картинка: камень из набора, утоплен в склон, без своих коллайдеров
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(StonePrefabs[rnd.Next(StonePrefabs.Length)]);
                    if (pf)
                    {
                        var vis = (GameObject)PrefabUtility.InstantiatePrefab(pf, rock);
                        foreach (var c in vis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                        vis.transform.localRotation = Quaternion.Euler(0f, R() * 360f, 0f); vis.transform.localPosition = Vector3.zero;
                        var rs = vis.GetComponentsInChildren<Renderer>();
                        if (rs.Length > 0)
                        {
                            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                            float k = (0.2f + 0.08f * R()) / Mathf.Max(b.size.x, b.size.y, b.size.z);
                            vis.transform.localScale *= k;
                            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                            vis.transform.position += (p - nrm * 0.03f) - b.center;
                        }
                    }
                    n++;
                }
            }
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] камней-зацепов: {n} (z {RocksZ0}…{RocksZ1} м от старта, где склон круче {RocksMinSteep}°)";
        }

        // ТРОПА ИЗ ДОСОК (автор 2026-12-03: «подвесная дорога — конечно, тропинки, доски»). Первая тропа: от верха поля камней
        // наискось по крутому склону, набор высоты PlankGrade. Настил — готовая модель деревянного пола из набора, ужатая
        // до щита 0.6 × 0.5 м; внутренний край уходит в склон, внешний висит над обрывом. Опор и канатов пока нет.
        public const string PlanksRoot = "Гора: тропа из досок";
        const string PlankPrefab = "Assets/Kits/Prefabs/Village/Floor_WoodDark.prefab";
        const float PlankW = 0.6f, PlankL = 0.5f, PlankT = 0.04f, PlankGrade = 12f, PlankOut = 0.15f;
        const int PlankCount = 16;
        static readonly Vector2 PlankStart = new Vector2(0f, 25.3f);

        [MenuItem("Fortress/Mountain/Lay Plank Walkway (первая тропа)")]
        public static void LayPlanksMenu() { Debug.Log(LayPlanks()); }

        public static string LayPlanks()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var td = terrain.terrainData; Vector3 org = terrain.transform.position;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PlankPrefab); if (!pf) return "[Mountain] нет модели " + PlankPrefab;
            var old = GameObject.Find(PlanksRoot); if (old) Object.DestroyImmediate(old);
            var root = new GameObject(PlanksRoot).transform;
            Vector3 At(Vector2 q) => new Vector3(q.x, td.GetInterpolatedHeight((q.x - org.x) / td.size.x, (q.y - org.z) / td.size.z) + org.y, q.y);
            // ось тропы — ровная линия: высота растёт строго по PlankGrade, а не по складкам рельефа. Точка на каждом шаге
            // ищется на луче «от вершины наружу» там, где гребни рельефа (максимум в радиусе 0.4 м) выходят на нужную высоту:
            // тропа идёт по гребням и висит над ложбинами. Потом линия сглаживается в плане.
            var pts = new Vector3[PlankCount + 1]; var outs = new Vector3[PlankCount + 1];
            Vector2 peakW = OldPeakW;
            // гребни — только ВДОЛЬ хода (поперёк склона): точки выше по склону не берём, иначе на крутизне тропа парит над горой
            float Crest(Vector2 q)
            {
                Vector2 g = (peakW - q).normalized, c = new Vector2(-g.y, g.x);
                float m = float.MinValue;
                for (float k = -0.6f; k <= 0.61f; k += 0.2f) m = Mathf.Max(m, At(q + c * k).y);
                return m;
            }
            var flat = new Vector2[PlankCount + 1];
            Vector2 q0 = PlankStart; float y0 = Crest(q0), rise = PlankL * Mathf.Tan(PlankGrade * Mathf.Deg2Rad);
            for (int i = 0; i <= PlankCount; i++)
            {
                Vector2 g = (peakW - q0).normalized, c = new Vector2(-g.y, g.x);        // в гору; вдоль склона (на запад от старта)
                if (i > 0)
                {
                    Vector2 q = q0 + c * PlankL; g = (peakW - q).normalized;
                    float lo = -2.5f, hi = 2.5f, want = y0 + rise * i;                   // вдоль g высота растёт
                    for (int it = 0; it < 22; it++) { float mid = (lo + hi) * 0.5f; if (Crest(q + g * mid) < want) lo = mid; else hi = mid; }
                    q0 = q + g * ((lo + hi) * 0.5f);
                }
                flat[i] = q0; outs[i] = new Vector3(-g.x, 0f, -g.y);
            }
            for (int pass = 0; pass < 3; pass++)
            {
                var sm = (Vector2[])flat.Clone();
                for (int i = 1; i < PlankCount; i++) sm[i] = (flat[i - 1] + flat[i] * 2f + flat[i + 1]) * 0.25f;
                flat = sm;
            }
            for (int i = 0; i <= PlankCount; i++) pts[i] = new Vector3(flat[i].x, y0 + rise * i, flat[i].y);
            for (int i = 0; i < PlankCount; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1], fwd = (b - a).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized, up = Vector3.Cross(fwd, side);       // без крена
                Vector3 ctr = (a + b) * 0.5f + (outs[i] + outs[i + 1]).normalized * PlankOut + Vector3.up * 0.03f;
                var p = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
                p.name = $"щит настила {i + 1}";
                p.transform.SetPositionAndRotation(ctr, Quaternion.LookRotation(fwd, up));
                // модель пола 2 × 0.02 × 2 → щит PlankW × PlankT × (длина пролёта с нахлёстом)
                p.transform.localScale = new Vector3(PlankW / 2f, PlankT / 0.02f, ((b - a).magnitude + 0.04f) / 2f);
            }
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] тропа из досок: {PlankCount} щитов, от {pts[0]:F1} до {pts[PlankCount]:F1}, набор высоты {pts[PlankCount].y - pts[0].y:F2} м";
        }

        // ЗАБОР С КАЛИТКОЙ вокруг старта (автор 2026-12-05, рисунок: кольцо вокруг героя, калитка со стороны от горы).
        // Кольцо с центром там, где автор поставил героя; в сторону камней — проход к горе, напротив — калитка PfClimberGate.
        // Секции — готовая модель деревянного забора из набора; коллайдер секции — коробка до земли (под жердями не пролезть).
        public const string FenceRoot = "Гора: забор старта";
        const string FencePrefab = "Assets/Kits/Prefabs/Village/Prop_WoodenFence_Single.prefab", GatePrefab = "Assets/Kits/Prefabs/Village/Prop_MetalFence_Simple.prefab";   // калитка — металлическая решётка: отличается от забора
        const float FenceR = 3.2f, FenceGapHalf = 18f, FenceModelLen = 2.06f, FenceModelH = 0.84f, FenceScaleY = 0.75f, GateW = 1.5f;

        [MenuItem("Fortress/Mountain/Build Start Fence (забор с калиткой)")]
        public static void BuildFenceMenu() { Debug.Log(BuildFence()); }

        public static string BuildFence()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var hero = GameObject.Find("HeroArm2"); if (!hero) return "[Mountain] в сцене нет героя";
            var rocks = GameObject.Find(RocksRoot);
            var fp = AssetDatabase.LoadAssetAtPath<GameObject>(FencePrefab); var gp = AssetDatabase.LoadAssetAtPath<GameObject>(GatePrefab);
            if (!fp || !gp) return "[Mountain] нет моделей забора";
            Vector3 C = hero.transform.position;
            // к горе: на нижний камень-зацеп (нет камней — на север)
            Vector3 toMtn = Vector3.forward;
            if (rocks && rocks.transform.childCount > 0)
            {
                Transform lo = rocks.transform.GetChild(0);
                foreach (Transform c in rocks.transform) if (c.position.z < lo.position.z) lo = c;
                toMtn = lo.position - C; toMtn.y = 0f; toMtn.Normalize();
            }
            var old = GameObject.Find(FenceRoot); if (old) Object.DestroyImmediate(old);
            var root = new GameObject(FenceRoot).transform;
            Vector3 On(float deg)
            {
                Vector3 p = C + Quaternion.Euler(0f, deg, 0f) * toMtn * FenceR;
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y; return p;
            }
            float gateHalf = Mathf.Asin(GateW * 0.5f / FenceR) * Mathf.Rad2Deg;
            int n = 0;
            // секция между точками a и b кольца: модель растянута по длине хорды, высота 0.63 (не перешагнуть и не взяться)
            Transform Section(GameObject pf, Vector3 a, Vector3 b, string name, Transform parent, bool pivotAtA, float mLen = FenceModelLen, float mH = FenceModelH, float sy = FenceScaleY)
            {
                Vector3 t = (b - a).normalized, fwd = Vector3.Cross(t, Vector3.up).normalized, up = Vector3.Cross(fwd, t);
                var holder = new GameObject(name).transform; holder.SetParent(parent, false);
                holder.SetPositionAndRotation(pivotAtA ? a : (a + b) * 0.5f, Quaternion.LookRotation(fwd, up));
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                float len = (b - a).magnitude, sx = (len + 0.04f) / mLen;
                g.transform.localRotation = Quaternion.identity; g.transform.localScale = new Vector3(sx, sy, 1f);
                g.transform.localPosition = new Vector3(pivotAtA ? len * 0.5f : 0f, -0.05f, 0f);
                var box = g.AddComponent<BoxCollider>();                       // в осях модели: от 0.3 под землёй до верха жердей
                box.center = new Vector3(0f, (mH - 0.4f / sy) * 0.5f, 0f); box.size = new Vector3(mLen, mH + 0.4f / sy, 0.16f);
                return holder;
            }
            foreach (float side in new[] { 1f, -1f })
            {
                float a0 = FenceGapHalf, a1 = 180f - gateHalf; int cnt = Mathf.CeilToInt((a1 - a0) / 27f);
                for (int i = 0; i < cnt; i++)
                {
                    float d0 = Mathf.Lerp(a0, a1, i / (float)cnt) * side, d1 = Mathf.Lerp(a0, a1, (i + 1) / (float)cnt) * side;
                    Section(fp, On(d0), On(d1), $"секция забора {++n}", root, false);
                }
            }
            // калитка: петля на одном столбе проёма, створка до другого; открывается наружу, только когда рядом альпинист
            Vector3 hA = On(180f - gateHalf), hB = On(-(180f - gateHalf));
            var gate = Section(gp, hA, hB, "калитка (только с альпинистом)", root, true, 1.95f, 2.87f, 0.85f / 2.87f);
            gate.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            var cg = gate.gameObject.AddComponent<PfClimberGate>();
            cg.doorway = new Vector3((hB - hA).magnitude * 0.5f, 0f, 0f);
            // наружу: локальная ось «вперёд» секции смотрит от центра или к центру — знак угла по ней
            bool fwdOut = Vector3.Dot(gate.forward, (hA + hB) * 0.5f - C) > 0f;
            cg.openAngle = fwdOut ? -100f : 100f;

            // отметка старта — там, где автор поставил героя
            foreach (var cp in Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Exclude))
                if (cp.title == "Старт") { cp.spawn = new Vector3(C.x, terrain.SampleHeight(C) + terrain.transform.position.y, C.z); cp.yaw = hero.transform.eulerAngles.y; EditorUtility.SetDirty(cp); }
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] забор: {n} секций, радиус {FenceR} м вокруг {C:F1}, проход к горе ±{FenceGapHalf}°, калитка {(hB - hA).magnitude:F2} м напротив";
        }

        // ПОДЪЁМНИК в конце тропы из досок (автор 2026-12-05, рисунок: площадка с рычагом у конца настила, ход вверх по склону
        // к верхней площадке; «рычаг переключает направление»; «метал + рычаг (не кирка)», «размер меньше втрое»).
        // Площадка 0.3 × 0.3 м (одно место тела) и рычаг — металлические модели из Blender (blender/mountain/build_lift_parts.py):
        // рычаг на кронштейне справа-спереди площадки, под правую руку. Верхний настил — деревянный пол из набора.
        // Линия хода повторяет профиль склона с зазором.
        public const string LiftRoot = "Гора: подъёмник";
        const string LiftPlatformFbx = Dir + "/Lift_Platform.fbx", LiftLeverFbx = Dir + "/Lift_Lever.fbx";
        const float LiftW = 0.3f, LiftT = 0.04f, LiftRun = 5f, DeckLen = 1.0f, DeckW = 1.2f, LiftClear = 0.45f, LiftGap = 0.15f;
        static readonly Vector3 LeverPivot = new Vector3(0.21f, 0.05f, 0.09f);     // ось рычага в осях площадки (как в модели)

        [MenuItem("Fortress/Mountain/Build Lift (подъёмник с рычагом)")]
        public static void BuildLiftMenu() { Debug.Log(BuildLift()); }

        public static string BuildLift()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            Vector3 org = terrain.transform.position;
            var planks = GameObject.Find(PlanksRoot); if (!planks || planks.transform.childCount == 0) return "[Mountain] нет тропы из досок — подъёмник ставится в её конце";
            var floor = AssetDatabase.LoadAssetAtPath<GameObject>(PlankPrefab);
            var platFbx = AssetDatabase.LoadAssetAtPath<GameObject>(LiftPlatformFbx); var leverFbx = AssetDatabase.LoadAssetAtPath<GameObject>(LiftLeverFbx);
            if (!floor || !platFbx || !leverFbx) return "[Mountain] нет моделей подъёмника (blender/mountain/build_lift_parts.py)";
            float Terr(Vector3 p) => terrain.SampleHeight(p) + org.y;

            var last = planks.transform.GetChild(planks.transform.childCount - 1);
            Vector3 end = last.position + last.forward * last.localScale.z;            // конец последнего щита (модель 2 м × scale.z)
            Vector3 along = last.forward; along.y = 0f; along.Normalize();
            float top = end.y + PlankT * 0.5f;                                         // верх площадки — вровень с настилом
            Vector3 A = end + along * (LiftW * 0.5f + 0.02f); A.y = top - LiftT * 0.5f;
            Vector3 g = new Vector3(OldPeakW.x - A.x, 0f, OldPeakW.y - A.z).normalized, across = Vector3.Cross(Vector3.up, g);
            // самое высокое место склона под площадкой и вокруг неё на LiftClear (тело и рука шире площадки)
            float TerrMaxAt(Vector3 c)
            {
                float m = float.MinValue;
                foreach (float u in new[] { -1f, 0f, 1f }) foreach (float w in new[] { -1f, 0f, 1f }) m = Mathf.Max(m, Terr(c + g * (u * LiftClear) + across * (w * LiftClear)));
                return m;
            }
            // нижняя станция — от склона: площадка сдвигается наружу, пока склон вокруг неё не опустится ниже её низа;
            // иначе на старте склон сталкивает героя с площадки (замер: слетел на первом метре)
            float shift = 0f;
            for (; shift < 1.5f; shift += 0.05f) if (TerrMaxAt(A - g * shift) <= top - LiftT) break;
            A -= g * shift;
            const int PN = 26; var ys = new float[PN]; ys[0] = A.y;
            for (int i = 1; i < PN; i++) ys[i] = Mathf.Max(ys[i - 1], TerrMaxAt(A + g * (LiftRun * i / (PN - 1f))) + LiftT * 0.5f + LiftGap);
            // сглаживание: на изломах линии площадка резко меняла вертикальную скорость и подбрасывала героя.
            // Много раз «сгладить и снова поднять над склоном», в конце — чистое сглаживание и общий подъём на потерянный зазор.
            var req = (float[])ys.Clone();
            for (int it = 0; it < 40; it++)
            {
                var sm = (float[])ys.Clone();
                for (int i = 1; i < PN - 1; i++) sm[i] = (ys[i - 1] + ys[i] * 2f + ys[i + 1]) * 0.25f;
                for (int i = 1; i < PN; i++) ys[i] = Mathf.Max(sm[i], req[i]);
            }
            for (int it = 0; it < 3; it++)
            {
                var sm = (float[])ys.Clone();
                for (int i = 1; i < PN - 1; i++) sm[i] = (ys[i - 1] + ys[i] * 2f + ys[i + 1]) * 0.25f;
                ys = sm;
            }
            float lost = 0f; for (int i = 1; i < PN; i++) lost = Mathf.Max(lost, req[i] - ys[i]);
            for (int i = 1; i < PN; i++) ys[i] += lost * Mathf.Min(1f, i / 4f);
            var pathPts = new Vector3[PN];
            for (int i = 0; i < PN; i++) { pathPts[i] = A + g * (LiftRun * i / (PN - 1f)); pathPts[i].y = ys[i]; }
            Vector3 B = pathPts[PN - 1]; float rise = B.y - A.y;

            var old = GameObject.Find(LiftRoot); if (old) Object.DestroyImmediate(old);
            var root = new GameObject(LiftRoot).transform;
            // площадка: коллайдеры — коробки плиты и кронштейна
            var plat = new GameObject("площадка подъёмника"); plat.transform.SetParent(root, false);
            plat.transform.SetPositionAndRotation(A, Quaternion.LookRotation(g, Vector3.up));
            plat.AddComponent<Rigidbody>().isKinematic = true;
            var lift = plat.AddComponent<PfLift>(); lift.a = A; lift.b = B; lift.path = pathPts; lift.speed = 0.66f;
            Cable("трос подъёмника", pathPts, false, root);
            plat.AddComponent<BoxCollider>().size = new Vector3(LiftW, LiftT, LiftW);
            var bc = plat.AddComponent<BoxCollider>(); bc.center = new Vector3(LeverPivot.x, 0f, LeverPivot.z); bc.size = new Vector3(0.12f, LiftT, 0.12f);
            var pm = (GameObject)PrefabUtility.InstantiatePrefab(platFbx, plat.transform); pm.name = "модель";
            pm.transform.localPosition = Vector3.zero; pm.transform.localRotation = Quaternion.identity;
            {   // кронштейн модели должен быть справа-спереди: если импорт FBX развернул модель — повернуть на 180°
                var rs = pm.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                if (Vector3.Dot(bb.center - A, plat.transform.right) < 0f) pm.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            // рычаг: модель качается вокруг оси (PfLift.leverVisual), ручка — коробка на набалдашнике
            var vis = new GameObject("рычаг").transform; vis.SetParent(plat.transform, false); vis.localPosition = LeverPivot;
            var lm = (GameObject)PrefabUtility.InstantiatePrefab(leverFbx, vis); lm.name = "модель";
            lm.transform.localPosition = Vector3.zero; lm.transform.localRotation = Quaternion.identity;
            var hd = new GameObject("ручка"); hd.transform.SetParent(plat.transform, false); hd.transform.localPosition = LeverPivot + new Vector3(0f, 0.19f, 0f);
            var hb = hd.AddComponent<BoxCollider>(); hb.size = new Vector3(0.12f, 0.1f, 0.14f);
            lift.handle = hb; lift.leverVisual = vis;
            // верхняя площадка: настил за верхней точкой хода, вровень с площадкой, дальним краем в склон
            Vector3 topC = B + g * (LiftW * 0.5f + 0.02f + DeckLen * 0.5f); topC.y = B.y + LiftT * 0.5f - 0.02f;
            var land = (GameObject)PrefabUtility.InstantiatePrefab(floor, root);
            land.name = "верхний настил"; land.transform.SetPositionAndRotation(topC, Quaternion.LookRotation(g, Vector3.up));
            land.transform.localScale = new Vector3(DeckW / 2f, 2f, DeckLen / 2f);

            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            float angle = Mathf.Atan2(rise, LiftRun) * Mathf.Rad2Deg, far = topC.y + 0.02f - Terr(topC + g * (DeckLen * 0.5f)), near = topC.y + 0.02f - Terr(topC - g * (DeckLen * 0.5f));
            return $"[Mountain] подъёмник: низ {A:F1}, верх {B:F1}, ход {lift.Length:F1} м, в среднем {angle:F0}°, подъём {rise:F1} м; нижняя станция в {shift:F2} м от линии настила; верхний настил над склоном: ближний край {near:+0.00;-0.00}, дальний {far:+0.00;-0.00} м";
        }

        // БОЛЬШАЯ ГОРА (автор 2026-12-05: «нормально увеличь гору — сзади много места, чтоб нарастить»; шпиль от первой
        // попытки «скалу ×4» убирается). Террейн расширяется с 64 до 128 м (на 32 м влево и вправо, на 64 м назад), шаг тот же
        // 6.25 см. За старой вершиной встаёт большая гора: вершина в 73 м от старта, 110 м над подножием. Передний склон
        // со всем, что на нём уже стоит (камни, тропа, подъёмник, забор, флажки), не меняется: вокруг этих мест 1.5 м
        // рельеф прежний, дальше плавно (до 5 м) переходит в новую гору. Делается один раз.
        const float BigSize = 128f, BigMaxH = 160f, BigPeakH = 110f, BigR = 62f, BigShift = 32f;
        const int BigRes = 2049;
        static readonly Vector2 BigPeakLocal = new Vector2(64f, 80f);
        /// <summary>Вершины в мире (старт героя — ноль): старая — для тропы и подъёмника (их направление «в гору» прежнее), новая — для зоны.</summary>
        static readonly Vector2 OldPeakW = new Vector2(0f, 35f), BigPeakW = new Vector2(0f, 73f);

        [MenuItem("Fortress/Mountain/Grow Mountain (большая гора сзади, один раз)")]
        public static void GrowMountainMenu() { Debug.Log(GrowMountain()); }

        public static string GrowMountain()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var td = terrain.terrainData;
            if (td.size.x > Size + 1f) return $"[Mountain] гора уже увеличена (террейн {td.size.x} м) — не трогаю";
            bool spire = td.size.y > MaxH + 1f;
            var deck = GameObject.Find(LiftRoot)?.transform.Find("верхний настил");
            if (spire && !deck) return "[Mountain] нет верхнего настила подъёмника — по нему убирается шпиль";
            Vector3 org0 = terrain.transform.position;
            float h0 = deck ? deck.position.y - org0.y + 0.9f : 0f;
            int ro = td.heightmapResolution; var old = td.GetHeights(0, 0, ro, ro); float oldH = td.size.y;

            // места, где рельеф трогать нельзя: всё, что уже расставлено
            var pts = new System.Collections.Generic.List<Vector2>();
            foreach (string rn in new[] { RocksRoot, PlanksRoot, LiftRoot, FenceRoot, "Гора: флажки", "HeroArm2" })
            {
                var r = GameObject.Find(rn); if (!r) continue;
                foreach (var t in r.GetComponentsInChildren<Transform>()) pts.Add(new Vector2(t.position.x, t.position.z));
            }
            foreach (var lf in Object.FindObjectsByType<PfLift>(FindObjectsInactive.Exclude)) if (lf.path != null) foreach (var p in lf.path) pts.Add(new Vector2(p.x, p.z));
            float nx0 = org0.x - BigShift, nz0 = org0.z;
            const int GN = 257; float cell = BigSize / (GN - 1); var dist = new float[GN, GN];
            for (int j = 0; j < GN; j++)
                for (int i = 0; i < GN; i++)
                {
                    var w = new Vector2(nx0 + i * cell, nz0 + j * cell); float m = float.MaxValue;
                    foreach (var p in pts) m = Mathf.Min(m, (p - w).sqrMagnitude);
                    dist[j, i] = Mathf.Sqrt(m);
                }
            float Prot(float lx, float lz)
            {
                float fx = Mathf.Clamp(lx / cell, 0f, GN - 1.001f), fz = Mathf.Clamp(lz / cell, 0f, GN - 1.001f); int i = (int)fx, j = (int)fz; fx -= i; fz -= j;
                return Mathf.Lerp(Mathf.Lerp(dist[j, i], dist[j, i + 1], fx), Mathf.Lerp(dist[j + 1, i], dist[j + 1, i + 1], fx), fz);
            }

            float step = BigSize / (BigRes - 1); int off = Mathf.RoundToInt(BigShift / step);
            var hs = new float[BigRes, BigRes]; float top = 0f;
            for (int j = 0; j < BigRes; j++)
                for (int i = 0; i < BigRes; i++)
                {
                    float lx = i * step, lz = j * step, oh; int io = i - off;
                    if (io >= 0 && io < ro && j < ro)
                    {
                        oh = old[j, io] * oldH;
                        if (spire) { float d = oh - h0; if (d > 0f) { d = ((d - 1.5f) + Mathf.Sqrt((d - 1.5f) * (d - 1.5f) + 24f * d)) / 8f; oh = h0 + d; } }   // обратно из «скалы ×4»
                    }
                    else oh = Height(lx - BigShift, lz);                             // за краем старого террейна — тот же закон подножия
                    float dd = Vector2.Distance(new Vector2(lx, lz), BigPeakLocal) / BigR, cone = Mathf.Pow(Mathf.Max(0f, 1f - dd), 1.7f);
                    float big = FootH + cone * (0.72f + 0.42f * Ridge(lx * 0.55f + 100f, lz * 0.55f + 40f)) * BigPeakH;
                    float h = oh;
                    if (big > oh) h = oh + (big - oh) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 5f, Prot(lx, lz)));
                    top = Mathf.Max(top, h); hs[j, i] = h / BigMaxH;
                }
            Undo.RegisterCompleteObjectUndo(td, "Grow Mountain");
            td.heightmapResolution = BigRes;
            td.size = new Vector3(BigSize, BigMaxH, BigSize);
            td.SetHeights(0, 0, hs);
            terrain.transform.position = new Vector3(nx0, org0.y, nz0);
            // слои: камень на крутом, снег на пологом и повыше
            const int AR = 1024; td.alphamapResolution = AR; var am = new float[AR, AR, 2];
            for (int j = 0; j < AR; j++)
                for (int i = 0; i < AR; i++)
                {
                    float u = i / (AR - 1f), v = j / (AR - 1f), steep = td.GetSteepness(u, v), hh = (td.GetInterpolatedHeight(u, v) - FootH) / BigPeakH;
                    float rock = Mathf.InverseLerp(34f, 46f, steep - 12f * Mathf.Clamp01(hh * 2f - 0.5f));
                    am[j, i, 0] = 1f - rock; am[j, i, 1] = rock;
                }
            td.SetAlphamaps(0, 0, am);
            EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            return $"[Mountain] гора увеличена: террейн {BigSize} × {BigSize} м, вершина {top + org0.y:F0} м над стартом в {BigPeakW.y:F0} м от него{(spire ? "; шпиль убран" : "")}; защищено мест: {pts.Count}";
        }

        /// <summary>Слои заново: снег на всём, что не круче порога; порог растёт с высотой (наверху снег держится и на крутом).</summary>
        [MenuItem("Fortress/Mountain/Repaint Snow (слои заново)")]
        public static void RepaintSnowMenu() { Debug.Log(RepaintSnow()); }

        public static string RepaintSnow()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var td = terrain.terrainData; int AR = td.alphamapResolution; var am = new float[AR, AR, 2]; float rockShare = 0f;
            float peak = td.size.x > Size + 1f ? BigPeakH : PeakH;
            for (int j = 0; j < AR; j++)
                for (int i = 0; i < AR; i++)
                {
                    float u = i / (AR - 1f), v = j / (AR - 1f), steep = td.GetSteepness(u, v), hh = Mathf.Clamp01((td.GetInterpolatedHeight(u, v) - FootH) / peak);
                    float rock = Mathf.InverseLerp(40f + 14f * hh, 52f + 14f * hh, steep);
                    am[j, i, 0] = 1f - rock; am[j, i, 1] = rock; rockShare += rock;
                }
            td.SetAlphamaps(0, 0, am); EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            return $"[Mountain] слои перекрашены: камня {rockShare / (AR * AR) * 100f:F0} %";
        }
        /// <summary>Трос / рельс — линия хода механизма (автор 2026-12-05: «рисуй линии через line render везде — это фуникулёры»).</summary>
        static void Cable(string name, Vector3[] pts, bool loop, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.loop = loop; lr.positionCount = pts.Length; lr.SetPositions(pts);
            lr.widthMultiplier = 0.025f; lr.numCapVertices = 2; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            string mp = $"{MatDir}/Трос.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!m)
            {
                m = new Material(Shader.Find("HDRP/Unlit")); m.SetColor("_UnlitColor", new Color(0.95f, 0.45f, 0.10f));
                AssetDatabase.CreateAsset(m, mp);
            }
            lr.sharedMaterial = m;
        }

        /// <summary>Трос уже стоящему подъёмнику (без пересборки самого подъёмника).</summary>
        public static string EnsureLiftCable()
        {
            var root = GameObject.Find(LiftRoot); if (!root) return "нет подъёмника";
            var lift = root.GetComponentInChildren<PfLift>(); if (!lift || lift.path == null) return "у подъёмника нет линии хода";
            var old = root.transform.Find("трос подъёмника"); if (old) Object.DestroyImmediate(old.gameObject);
            Cable("трос подъёмника", lift.path, false, root.transform);
            EditorSceneManager.MarkSceneDirty(root.scene);
            return "трос подъёмника: " + lift.path.Length + " точек";
        }

        // ЗОНА БЫСТРОЙ ДИНАМИКИ (автор 2026-12-05: «двигающиеся сами собой, без управления, платформы — какая двигается,
        // какая крутится, всё вперемешку; зона быстрой динамики из сломанных кусков подвесной дороги»). От верхнего настила
        // подъёмника вдоль стены: кусок-челнок → кусок-вертушка → кусок-лифт → вертушка → челнок → конечный настил.
        // Куски — тот же деревянный пол из набора, что у тропы (обломки настила, слегка перекошены). Механика — PfMover.
        public const string ZoneRoot = "Гора: зона быстрой динамики";
        const float ZoneGap = 0.1f, PieceL = 0.5f, PieceW = 0.45f, SpinL = 1.0f, SpinW = 0.36f, ZoneWallGap = 0.15f;

        [MenuItem("Fortress/Mountain/Build Dynamic Zone (обломки дороги)")]
        public static void BuildZoneMenu() { Debug.Log(BuildZone()); }

        public static string BuildZone()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            Vector3 org = terrain.transform.position;
            var deck = GameObject.Find(LiftRoot)?.transform.Find("верхний настил"); if (!deck) return "[Mountain] нет верхнего настила подъёмника — зона начинается от него";
            var floor = AssetDatabase.LoadAssetAtPath<GameObject>(PlankPrefab); var plate = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/Metal_Plate.fbx");
            if (!floor || !plate) return "[Mountain] нет моделей настила / металлической плиты (blender/mountain/build_lift_parts.py)";
            float Terr(Vector3 p) => terrain.SampleHeight(p) + org.y;
            Vector3 g = deck.forward; g.y = 0f; g.Normalize();                       // в гору
            Vector3 c = Vector3.Cross(Vector3.up, g);                                // вдоль стены
            float y0 = deck.position.y + 0.02f;                                      // верх настила
            Vector3 D = deck.position;
            var old = GameObject.Find(ZoneRoot); if (old) Object.DestroyImmediate(old);
            var root = new GameObject(ZoneRoot).transform;
            var rnd = new System.Random(5); float R() => (float)rnd.NextDouble();

            // Зона ОГИБАЕТ скалу: наверху гора — узкий конус, прямая вдоль стены уходит мимо неё. Каждый следующий кусок ставится
            // шагом по касательной к скале (поперёк направления на вершину) и заново прижимается к стене.
            Vector2 peakW = BigPeakW;
            Vector3 ToPeak(Vector3 p) => new Vector3(peakW.x - p.x, 0f, peakW.y - p.z).normalized;
            Vector3 Tangent(Vector3 p) { Vector3 t = Vector3.Cross(Vector3.up, ToPeak(p)); return Vector3.Dot(t, c) >= 0f ? t : -t; }
            // центр куска у стены: q — примерное место, top — высота верха, reach — радиус куска. Стена — где склон выше верха куска
            // на рост тела; от неё отступ, потом наружу, пока весь круг под куском не свободен.
            Vector3 Place(Vector3 q, float top, float reach)
            {
                Vector3 gl = ToPeak(q); float t = -6f;
                for (; t < 6f; t += 0.03f) if (Terr(q + gl * t) >= top + 0.3f) break;
                Vector3 p = q + gl * (t - reach - ZoneWallGap); p.y = top - 0.02f;
                for (int n = 0; n < 80; n++)
                {
                    float worst = float.MaxValue;
                    for (int a = 0; a < 8; a++) { Vector3 w = p + Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward * (reach + 0.05f); worst = Mathf.Min(worst, p.y - 0.03f - Terr(w)); }
                    if (worst >= 0.04f) break;
                    p -= gl * 0.05f;
                }
                return p;
            }
            // кусок настила: держатель с кинематическим телом и PfMover, внутри — модель пола нужного размера, чуть перекошена
            PfMover Piece(string name, Vector3 at, float len, float wid, float skewYaw)
            {
                var holder = new GameObject(name); holder.transform.SetParent(root, false);
                holder.transform.SetPositionAndRotation(at, Quaternion.LookRotation(ToPeak(at), Vector3.up));
                holder.AddComponent<Rigidbody>().isKinematic = true;
                var mv = holder.AddComponent<PfMover>(); mv.travel = 0f; mv.spin = 0f;
                holder.AddComponent<BoxCollider>().size = new Vector3(len, 0.04f, wid);
                var m = (GameObject)PrefabUtility.InstantiatePrefab(plate, holder.transform); m.name = "плита";   // металл (автор: «металлические»)
                m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
                m.transform.localScale = new Vector3(len, 1f, wid);                    // модель 1 × 0.04 × 1: длина вдоль стены (локальная X)
                return mv;
            }
            // весь ход куска свободен от скалы: если где-то по пути низ куска в склоне — весь кусок с его ходом отодвигается наружу
            float Clearance(PfMover mv, float rad)
            {
                float worst = float.MaxValue; Vector3 p0 = mv.transform.position;
                for (float k = 0f; k <= 1.001f; k += 0.125f)
                    for (int a = 0; a < 8; a++)
                    {
                        Vector3 sp = p0 + mv.axis.normalized * (mv.travel * k) + Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward * rad;
                        worst = Mathf.Min(worst, sp.y - 0.03f - Terr(sp));
                    }
                return worst;
            }
            void Free(PfMover mv, float rad)
            {
                for (int n = 0; n < 80 && Clearance(mv, rad) < 0.04f; n++) mv.transform.position -= ToPeak(mv.transform.position) * 0.05f;
            }
            float v = 0.66f, travel = 0.8f, path = 0f; var report = new System.Text.StringBuilder();
            Vector3 q = D + c * (DeckW * 0.5f);                                       // боковой край настила
            Vector3 Step(float dist) { q += Tangent(q) * dist; path += dist; return q; }
            PfMover Shuttle(string name, float top, float phase)
            {
                Vector3 a = Place(Step(ZoneGap + PieceL * 0.5f), top, PieceW * 0.5f); q = a;
                Vector3 b = Place(Step(travel), top, PieceW * 0.5f); q = b;
                var mv = Piece(name, a, PieceL, PieceW, (R() - 0.5f) * 10f);
                mv.axis = (b - a).normalized; mv.travel = (b - a).magnitude; mv.speed = 2f * v; mv.dwell = 0.4f; mv.phase = phase; Free(mv, PieceL * 0.5f);
                { Vector3 o = mv.transform.position, ax = mv.axis.normalized; Cable("трос: " + name, new[] { o - ax * 0.3f, o + ax * (mv.travel + 0.3f) }, false, root); }
                Step(PieceL * 0.5f); return mv;
            }
            PfMover Spinner(string name, float top, float dir, float phase)
            {
                Vector3 p = Place(Step(ZoneGap + SpinL * 0.5f), top, SpinL * 0.5f); q = p;
                var mv = Piece(name, p, SpinL, SpinW, 0f); mv.spin = dir * v / (SpinL * 0.5f) * Mathf.Rad2Deg; mv.phase = phase;
                { var ring = new Vector3[32]; for (int a = 0; a < 32; a++) ring[a] = p + Quaternion.Euler(0f, a * 11.25f, 0f) * Vector3.forward * (SpinL * 0.5f); Cable("круг: " + name, ring, true, root); }
                Step(SpinL * 0.5f); return mv;
            }
            Shuttle("1 челнок вдоль стены", y0 + 0.15f, 0f);
            Spinner("2 вертушка", y0 + 0.3f, 1f, 0f);
            {   // 3 кусок-лифт: вверх-вниз на 1 м; место — по верхней точке хода (там стена ближе)
                float top = y0 + 0.4f;
                Vector3 a = Place(Step(ZoneGap + PieceL * 0.5f), top + 1.0f, PieceW * 0.5f); a.y = top - 0.02f; q = a;
                var mv = Piece("3 кусок-лифт", a, PieceL, PieceW, (R() - 0.5f) * 10f);
                mv.axis = Vector3.up; mv.travel = 1.0f; mv.speed = v; mv.dwell = 0.6f; mv.phase = 1.3f; Free(mv, PieceL * 0.5f);
                { Vector3 o = mv.transform.position; Cable("трос: 3 кусок-лифт", new[] { o + Vector3.down * 0.3f, o + Vector3.up * 1.3f }, false, root); }
                Step(PieceL * 0.5f);
            }
            Spinner("4 вертушка", y0 + 1.5f, -1f, 0.7f);
            Shuttle("5 челнок вдоль стены", y0 + 1.65f, 0.9f);
            // конечный настил — неподвижный, краем в стену
            Vector3 e = Place(Step(ZoneGap + 0.5f), y0 + 1.8f, 0.1f);
            var end = (GameObject)PrefabUtility.InstantiatePrefab(floor, root); end.name = "конечный настил";
            end.transform.SetPositionAndRotation(e, Quaternion.LookRotation(ToPeak(e), Vector3.up)); end.transform.localScale = new Vector3(0.5f, 2f, 0.4f);
            float s = path;
            // флажок-сейв на верхнем настиле подъёмника: упал — R возвращает сюда
            var marks = GameObject.Find("Гора: флажки"); var have = marks ? marks.transform.Find("Флажок: Перед зоной динамики") : null;
            if (have) Object.DestroyImmediate(have.gameObject);
            if (marks) Flag("Перед зоной динамики", new Vector3(D.x, y0, D.z) - g * 0.2f, Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg, marks.transform);

            float WallDist(Vector3 p0) { Vector3 gl = ToPeak(p0); for (float t = 0f; t < 6f; t += 0.02f) if (Terr(p0 + gl * t) >= p0.y + 0.02f) return t; return 6f; }
            // зазоры до скалы: низ каждого куска над склоном под ним
            foreach (var mv in root.GetComponentsInChildren<PfMover>())
            {
                float worst = float.MaxValue; Vector3 p = mv.transform.position; float rad = mv.spin != 0f ? SpinL * 0.5f : PieceL * 0.5f;
                for (float k = 0f; k <= 1.001f; k += 0.25f)
                    for (int a = 0; a < 8; a++)
                    {
                        Vector3 sp = p + mv.axis.normalized * (mv.travel * k) + Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward * rad;
                        worst = Mathf.Min(worst, sp.y - 0.02f - Terr(sp));
                    }
                report.Append($"\n  {mv.name}: над склоном не меньше {worst:+0.00;-0.00} м; до стены {WallDist(p):F2} м, верх {p.y + 0.02f - y0:+0.00} м над настилом");
            }
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] зона динамики: 5 кусков + конечный настил, по дуге вокруг скалы {s + 0.5f:F1} м, набор высоты 1.8 м (челноки 2v = {2f * v:F2} м/с, вертушки — край v, кусок-лифт v)" + report;
        }

        [MenuItem("Fortress/Mountain/Build Mountain 01")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Mountain] сборка: выйди из Play"); return; }
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
            if (!td) { Debug.Log(CreateTerrain(false)); td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath); }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var tgo = Terrain.CreateTerrainGameObject(td); tgo.name = "Гора (террейн)";
            tgo.transform.position = TerrainOrigin(td);
            var terrain = tgo.GetComponent<Terrain>();
            string mp = $"{MatDir}/Террейн.mat";
            var tm = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!tm)
            {
                if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Dir, "Materials");
                tm = new Material(Shader.Find("HDRP/TerrainLit")); AssetDatabase.CreateAsset(tm, mp);
            }
            terrain.materialTemplate = tm;
            terrain.heightmapPixelError = 2f;          // тропы мелкие (шаг 6 см) — не упрощать рельеф рядом с камерой
            terrain.drawInstanced = true;

            var marks = new GameObject("Гора: флажки").transform;
            Flag("Старт", Vector3.zero, 0f, marks);

            var run = new GameObject("Забег (сейвы, пауза)"); var pr = run.AddComponent<PfRun>(); pr.coinsHud = false; run.AddComponent<PfPause>();

            var sun = new GameObject("Свет").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, 140f, 0f);        // солнце с юго-запада: южный склон освещён

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefab);
            if (!heroAsset) { Debug.LogError("[Mountain] нет префаба героя " + HeroPrefab); return; }
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
            hero.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);   // лицом на север — к вершине

            EditorSceneManager.SaveScene(scene, ScenePath);
            const string Unt = "Assets/Settings/HDRP/Scenes/Untitled_Atmosphere.asset", Own = "Assets/Settings/HDRP/Scenes/Mountain01_Atmosphere.asset";
            if (AssetDatabase.LoadMainAssetAtPath(Unt) != null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(Own) != null) AssetDatabase.DeleteAsset(Own);
                AssetDatabase.MoveAsset(Unt, Own);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[Mountain] сцена собрана: " + ScenePath);
        }
    }
}
