using Fortress.Platformer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>Сборщик уровня «Платформер 02» (эпизод 8, план — design/platformer_02.md). Серая коробка с нуля по схеме автора:
    /// только примитивы и настоящие коллайдеры. Данные — Pf02Layout. Префаб героя не пересобирается — только ставится в сцену.
    /// Точка 2: статичная часть, блоки 1–7. Движущиеся платформы и круги (блоки 8–9) — следующие точки.</summary>
    public static class Platformer02Builder
    {
        public const string ScenePath = "Assets/Scenes/Platformer02.unity";
        const string HeroPrefab = "Assets/Characters/Hero/HeroArm2.prefab";
        const string MatDir = "Assets/Location/Platformer/Materials";

        static readonly Color FloorC = new Color(0.30f, 0.31f, 0.33f), WallC = new Color(0.52f, 0.44f, 0.36f), PitC = new Color(0.22f, 0.21f, 0.21f);
        static readonly Color PlatC = new Color(0.17f, 0.45f, 0.84f);   // синий, как на схеме автора
        static readonly Color StepA = new Color(0.44f, 0.46f, 0.50f), StepB = new Color(0.52f, 0.54f, 0.58f), RoofC = new Color(0.40f, 0.36f, 0.32f);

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
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n;       // BoxCollider остаётся
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(center, rot); g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat, c);
            g.isStatic = true;
            return g.transform;
        }
        static Transform Box(string n, float x0, float x1, float y0, float y1, float z0, float z1, string mat, Color c, Transform parent)
            => Solid(n, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, mat, c, parent);

        /// <summary>Стена вдоль отрезка a→b (на виде сверху): внутренняя грань лежит на линии a–b, толщина t уходит в сторону out.</summary>
        static void WallAlong(string n, Vector3 a, Vector3 b, Vector3 outDir, float t, float y0, float y1, Transform parent)
        {
            Vector3 d = b - a; d.y = 0f; float len = d.magnitude; if (len < 0.01f) return;
            Vector3 mid = (a + b) * 0.5f + outDir * (t * 0.5f); mid.y = (y0 + y1) * 0.5f;
            Solid(n, mid, new Vector3(t, y1 - y0, len), Quaternion.LookRotation(d / len, Vector3.up), "Стена", WallC, parent);
        }

        /// <summary>Навес над пролётом: видимая плита, коллайдер — триггер (курсор на неё не садится, тело и рука до неё не достают:
        /// низ на RoofUp над полом выше досягаемости руки). Только «прячет взгляд».</summary>
        static void Roof(string n, float x0, float x1, float floorY, float z0, float z1, Transform parent)
        {
            var t = Box(n, x0, x1, floorY + Pf02Layout.RoofUp, floorY + Pf02Layout.RoofUp + Pf02Layout.RoofT, z0, z1, "Крыша", RoofC, parent);
            t.GetComponent<BoxCollider>().isTrigger = true;
        }

        /// <summary>Надпись-подсказка на полу: лежит почти плашмя (наклон 70°), читается из-за спины героя; без коллайдера.
        /// Материал — тот же, что у надписей первого уровня (шейдер с проверкой глубины: сквозь стены не видна).</summary>
        static void Hint(string text, Vector3 at, float yaw, Transform parent)
        {
            var g = new GameObject("Подсказка: " + text);
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(at + Vector3.up * 0.01f, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(70f, 0f, 0f));
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 64; tm.characterSize = 0.02f; tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center; tm.color = new Color(1f, 0.82f, 0.45f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); tm.font = font;
            string p = $"{MatDir}/Текст.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find("Fortress/Pf01 Text")); AssetDatabase.CreateAsset(m, p); }
            m.mainTexture = font.material.mainTexture;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        [MenuItem("Fortress/Platformer/Build Level 02")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Pf02] сборка: выйди из Play"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Уровень: твёрдое").transform;
            float B = Pf02Layout.Bottom, hw = Pf02Layout.Half, WO = Pf02Layout.WallOut, up = Pf02Layout.WallUp;

            // БЛОК 1 — обучение: ломаная. Пол — одна плита под всем изгибом; стены — по смещённым линиям оси с «митрой» на изломах
            {
                var P = Pf02Layout.Bend; int n = P.Length;
                var b1 = new GameObject("1 Обучение").transform; b1.SetParent(world, false);
                // пол — по отрезку на отрезок, под коридором и стенами (с запасом на стыках), без голых клиньев снаружи
                for (int i = 0; i + 1 < n; i++)
                {
                    Vector3 d = P[i + 1] - P[i]; float len = d.magnitude; d /= len;
                    // стык на изломе закрывает следующий отрезок, продлённый НАЗАД (вперёд нельзя: плита диагонали
                    // торчала в первую яму косой полкой на уровне пола)
                    float back = i > 0 ? hw : 0f;
                    Vector3 c = (P[i] + P[i + 1]) * 0.5f - d * (back * 0.5f); c.y = (B + 0f) * 0.5f;
                    Solid($"пол {i + 1}", c, new Vector3(2f * hw + 0.2f, -B, len + back), Quaternion.LookRotation(d, Vector3.up), "Пол", FloorC, b1);
                }
                // смещённые точки: левая (+) и правая (−) стороны оси, на изломе — по биссектрисе с поправкой 1/cos
                var L = new Vector3[n]; var R = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 dPrev = i > 0 ? (P[i] - P[i - 1]).normalized : (P[1] - P[0]).normalized;
                    Vector3 dNext = i < n - 1 ? (P[i + 1] - P[i]).normalized : dPrev;
                    Vector3 lp = Vector3.Cross(Vector3.up, dPrev), ln = Vector3.Cross(Vector3.up, dNext);   // влево от хода
                    Vector3 m = (lp + ln).normalized; float k = hw / Mathf.Max(0.3f, Vector3.Dot(m, ln));
                    L[i] = P[i] + m * k; R[i] = P[i] - m * k;
                }
                for (int i = 0; i + 1 < n; i++)
                {
                    Vector3 d = (P[i + 1] - P[i]).normalized, left = Vector3.Cross(Vector3.up, d);
                    WallAlong($"стена слева {i + 1}", L[i], L[i + 1], left, WO - hw, B, up, b1);
                    WallAlong($"стена справа {i + 1}", R[i], R[i + 1], -left, WO - hw, B, up, b1);
                    // на внешнем углу излома — столб, закрывающий клин между толстыми стенами
                    if (i > 0) foreach (var c in new[] { L[i], R[i] })
                        Solid("угол излома", new Vector3(c.x, (B + up) * 0.5f, c.z), new Vector3(0.05f, up - B, 0.05f), Quaternion.identity, "Стена", WallC, b1);
                }
                Box("торец за стартом", P[0].x - WO, P[0].x, B, up, P[0].z - WO, P[0].z + WO, "Стена", WallC, b1);
            }

            // БЛОКИ 2–7 — прямой путь на восток из пролётов (Pf02Layout.Spans): пол, толстые стены с обеих сторон, навесы
            {
                float zc = Pf02Layout.Zc; int lastBlock = -1; Transform bt = null; int k = 0;
                var S = Pf02Layout.Spans;
                for (int i = 0; i < S.Length; i++)
                {
                    var s = S[i];
                    if (s.block != lastBlock) { bt = new GameObject(Pf02Layout.BlockNames[s.block]).transform; bt.SetParent(world, false); lastBlock = s.block; }
                    k++;
                    bool pit = s.y < -0.05f && s.name.StartsWith("яма");
                    Box($"пол: {s.name}", s.x0, s.x1, B, s.y, zc - s.half, zc + s.half, pit ? "Яма" : (k % 2 == 0 ? "Ступень0" : "Ступень1"),
                        pit ? PitC : (k % 2 == 0 ? StepA : StepB), bt);
                    // верх стены — от самого высокого пола рядом: из узкого коридора у края ямы не дотянуться до верха стены ямы
                    float hi = Mathf.Max(s.y, Mathf.Max(i > 0 ? S[i - 1].y : s.y, i + 1 < S.Length ? S[i + 1].y : s.y));
                    float top = Mathf.Max(hi + up, s.roof ? s.y + Pf02Layout.RoofUp + Pf02Layout.RoofT : 0f);
                    Box($"стена слева: {s.name}", s.x0, s.x1, B, top, zc + s.half, zc + WO, "Стена", WallC, bt);
                    Box($"стена справа: {s.name}", s.x0, s.x1, B, top, zc - WO, zc - s.half, "Стена", WallC, bt);
                    if (s.roof) Roof($"навес: {s.name}", s.x0, s.x1, s.y, zc - s.half, zc + s.half, bt);
                    // стык с другой шириной — скос 45° на обоих углах: на прямом углу сужения тело цеплялось боком
                    // (бот у выхода с быстрых ступенек — 15 жестов «от стены»). Квадрат, повёрнутый на 45°: одна грань — скос,
                    // остальное уходит в стены
                    if (i > 0 && Mathf.Abs(S[i - 1].half - s.half) > 0.01f)
                    {
                        float d = Mathf.Abs(S[i - 1].half - s.half), hMax = Mathf.Max(S[i - 1].half, s.half), side = d * Mathf.Sqrt(2f);
                        float hiW = Mathf.Max(s.y, S[i - 1].y) + up;
                        foreach (float sg in new[] { 1f, -1f })
                            Solid($"скос сужения: {s.name}", new Vector3(s.x0, (B + hiW) * 0.5f, zc + sg * hMax), new Vector3(side, hiW - B, side),
                                  Quaternion.Euler(0f, 45f, 0f), "Стена", WallC, bt);
                    }
                }
                // временный торец: дальше будет блок 8 (платформы по квадрату) — точка 3
                var e = Pf02Layout.Spans[Pf02Layout.Spans.Length - 1];
            }

            // БЛОК 8 — провал со стенами вокруг и три квадрата платформ (PfMover в режиме ломаной, 4 платформы на квадрат)
            {
                var b8 = new GameObject("8 Платформы по квадрату").transform; b8.SetParent(world, false);
                float zc = Pf02Layout.Zc, ax0 = Pf02Layout.ArenaX0, ax1 = Pf02Layout.ArenaX1, az0 = Pf02Layout.ArenaZ0, az1 = Pf02Layout.ArenaZ1, py = Pf02Layout.PitY;
                const float t = 0.3f;
                Box("дно провала", ax0, ax1, B, py, az0, az1, "Яма", PitC, b8);
                float fx1 = Pf02Layout.FinishX0 + Pf02Layout.FinishLen;
                Box("стена север", ax0 - t, fx1 + t, B, up, az1, az1 + t, "Стена", WallC, b8);
                Box("стена юг", ax0 - t, fx1 + t, B, up, az0 - t, az0, "Стена", WallC, b8);
                Box("стена восток", fx1, fx1 + t, B, up, az0, az1, "Стена", WallC, b8);
                Box("стена запад (над входом)", ax0 - t, ax0, B, up, zc + hw, az1, "Стена", WallC, b8);
                Box("стена запад (под входом)", ax0 - t, ax0, B, up, az0, zc - hw, "Стена", WallC, b8);
                Box("стена запад (под краем коридора)", ax0 - t, ax0, B, py, zc - hw, zc + hw, "Стена", WallC, b8);
                
                for (int k = 0; k < 3; k++)
                {
                    var loop = Pf02Layout.SquareLoop(k);
                    for (int j = 0; j < 4; j++)
                    {
                        Vector3 c = loop[j] + Vector3.down * (Pf02Layout.PlatT * 0.5f);
                        var pt = Solid($"квадрат {Pf02Layout.SquareNames[k]}: платформа {j + 1}", c, new Vector3(Pf02Layout.Plat, Pf02Layout.PlatT, Pf02Layout.Plat),
                                       Quaternion.identity, "Платформа синяя", PlatC, b8);
                        pt.gameObject.isStatic = false;
                        pt.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                        var mv = pt.gameObject.AddComponent<PfMover>();
                        // углы — по уровню верха платформы минус полтолщины: центр платформы идёт по ним
                        var lp = new Vector3[4]; for (int q = 0; q < 4; q++) lp[q] = loop[q] + Vector3.down * (Pf02Layout.PlatT * 0.5f);
                        mv.loop = lp; mv.loopStart = j; mv.loopSpeed = Pf02Layout.SquareSpeed; mv.brake = Pf02Layout.Df; mv.cornerPause = Pf02Layout.CornerPause;
                        mv.spin = 0f; mv.travel = 0f;
                    }
                }
                // БЛОК 9 — два вращающихся круга (диск — цилиндр с выпуклым MeshCollider, кинематика MoveRotation, как карусель
                // первого уровня) и мостик-челнок между ними (PfMover: ход вдоль Z, пауза на концах — как на углах квадратов)
                var b9 = new GameObject("9 Круги и мостик").transform; b9.SetParent(world, false);
                foreach (var (cn, cp, dir) in new[] { ("верхний", Pf02Layout.CircleUp, 1f), ("нижний", Pf02Layout.CircleDown, -1f) })
                {
                    var car = GameObject.CreatePrimitive(PrimitiveType.Cylinder); car.name = "круг " + cn;
                    Object.DestroyImmediate(car.GetComponent<Collider>());
                    car.transform.SetParent(b9, false);
                    float r = Pf02Layout.CircleR, ct = Pf02Layout.CircleT;
                    car.transform.SetPositionAndRotation(cp + Vector3.down * (ct * 0.5f), Quaternion.identity);
                    car.transform.localScale = new Vector3(2f * r, ct * 0.5f, 2f * r);                 // цилиндр Unity — высота 2
                    car.GetComponent<MeshRenderer>().sharedMaterial = Mat("Платформа синяя", PlatC);
                    var mc = car.AddComponent<MeshCollider>(); mc.sharedMesh = car.GetComponent<MeshFilter>().sharedMesh; mc.convex = true;
                    car.AddComponent<Rigidbody>().isKinematic = true;
                    var cm = car.AddComponent<PfMover>(); cm.travel = 0f; cm.spin = dir * Pf02Layout.CircleSpin;   // круги — в разные стороны
                    // полоса по диаметру — видно вращение (рисунок, без коллайдера)
                    var st = GameObject.CreatePrimitive(PrimitiveType.Cube); st.name = "полоса"; Object.DestroyImmediate(st.GetComponent<Collider>());
                    st.transform.SetParent(car.transform, false);
                    st.transform.localPosition = new Vector3(0f, 1f + 0.003f / (ct * 0.5f), 0f);
                    st.transform.localScale = new Vector3(0.08f / (2f * r), 0.005f / (ct * 0.5f), 0.95f);
                    st.GetComponent<MeshRenderer>().sharedMaterial = Mat("Полоса круга", new Color(0.95f, 0.75f, 0.20f));
                }
                {
                    Vector3 c = Pf02Layout.BridgeLow + Vector3.down * (Pf02Layout.PlatT * 0.5f);
                    var br = Solid("мостик между кругами", c, new Vector3(Pf02Layout.Plat, Pf02Layout.PlatT, Pf02Layout.Plat), Quaternion.identity, "Платформа синяя", PlatC, b9);
                    br.gameObject.isStatic = false; br.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                    var bm = br.gameObject.AddComponent<PfMover>();
                    bm.axis = Vector3.forward; bm.travel = Pf02Layout.BridgeTravel; bm.speed = Pf02Layout.BridgeSpeed; bm.dwell = Pf02Layout.CornerPause;
                }
                // ФИНИШ — площадка за кругами, плита-триггер (PfFinish)
                {
                    Box("финиш: площадка", Pf02Layout.FinishX0, fx1, B, 0f, az0, az1, "Пол", FloorC, b9);
                    var fin = new GameObject("финиш (плита)"); fin.transform.SetParent(b9, false); fin.transform.position = Pf02Layout.FinishAt;
                    var pf = fin.AddComponent<PfFinish>(); pf.size = new Vector2(0.8f, 0.8f);
                    var plate = GameObject.CreatePrimitive(PrimitiveType.Cube); plate.name = "плита"; Object.DestroyImmediate(plate.GetComponent<Collider>());
                    plate.transform.SetParent(fin.transform, false); plate.transform.position = Pf02Layout.FinishAt + Vector3.up * 0.005f;
                    plate.transform.localScale = new Vector3(0.8f, 0.01f, 0.8f);
                    plate.GetComponent<MeshRenderer>().sharedMaterial = Mat("Финиш", new Color(0.95f, 0.80f, 0.25f));
                    Hint("ФИНИШ", Pf02Layout.FinishAt + Vector3.right * 0.45f, Pf02Layout.StartYaw, b9);
                }

                var fz = new GameObject("провал: назад в начало зоны").AddComponent<PfFallZone>(); fz.transform.SetParent(b8, false);
                fz.transform.position = new Vector3((ax0 + ax1) * 0.5f, (py + (-0.3f)) * 0.5f, (az0 + az1) * 0.5f);
                fz.size = new Vector3(ax1 - ax0, -0.3f - py + 0.4f, az1 - az0);
                fz.spawn = Pf02Layout.Entry + Vector3.left * 0.3f; fz.yaw = Pf02Layout.StartYaw; fz.title = "начало платформ";
            }

            var hints = new GameObject("Уровень: подсказки").transform;
            foreach (var (at, yaw, text) in Pf02Layout.Hints()) Hint(text, at, yaw, hints);

            var run = new GameObject("Забег (время, пауза)"); var pr = run.AddComponent<PfRun>(); pr.coinsHud = false; run.AddComponent<PfPause>();

            var sun = new GameObject("Свет").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefab);
            if (!heroAsset) { Debug.LogError("[Pf02] нет префаба героя " + HeroPrefab); return; }
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
            hero.transform.SetPositionAndRotation(Pf02Layout.Start, Quaternion.Euler(0f, Pf02Layout.StartYaw, 0f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            // атмосфера HDRP новой сцены сохраняется как Untitled — дать ей имя сцены (как в первом уровне)
            const string Unt = "Assets/Settings/HDRP/Scenes/Untitled_Atmosphere.asset", Own = "Assets/Settings/HDRP/Scenes/Platformer02_Atmosphere.asset";
            if (AssetDatabase.LoadMainAssetAtPath(Unt) != null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(Own) != null) AssetDatabase.DeleteAsset(Own);
                AssetDatabase.MoveAsset(Unt, Own);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[Pf02] уровень собран: " + ScenePath);
        }
    }
}
