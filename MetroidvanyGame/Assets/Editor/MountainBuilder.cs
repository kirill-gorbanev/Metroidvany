using Fortress.Platformer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using L = Fortress.Platformer.MountainLayout;

namespace Fortress.EditorTools
{
    /// <summary>Сборщик среза «Гора 01» (эпизод 9, план — design/mountain_01.md). Серая коробка по схеме автора: примитивы и
    /// настоящие коллайдеры, данные — MountainLayout. Точка 2: всё статичное, без механизмов (сыпучка без шаров, лёд без
    /// скольжения, камнепад без камней, на местах лифта и канатки — пустые проёмы). Гора из Blender — кусок локации
    /// с MeshCollider к северу от камнепада. Префаб героя не пересобирается — только ставится в сцену.</summary>
    public static class MountainBuilder
    {
        public const string ScenePath = "Assets/Scenes/Mountain01.unity";
        const string HeroPrefab = "Assets/Characters/Hero/HeroArm2.prefab";
        const string MountainFbx = "Assets/Location/Mountain/Mountain.fbx";
        const string MatDir = "Assets/Location/Mountain/Materials";

        static readonly Color FloorC = new Color(0.30f, 0.31f, 0.33f), WallC = new Color(0.52f, 0.48f, 0.46f), StepA = new Color(0.44f, 0.46f, 0.50f);
        static readonly Color SnowC = new Color(0.88f, 0.91f, 0.95f), IceC = new Color(0.62f, 0.80f, 0.92f), RockC = new Color(0.26f, 0.25f, 0.27f);
        static readonly Color SandC = new Color(0.55f, 0.50f, 0.40f), GateC = new Color(0.90f, 0.55f, 0.15f), HoldC = new Color(0.20f, 0.19f, 0.20f);
        static readonly Color MarkC = new Color(0.35f, 0.60f, 0.75f), MarkSeenC = new Color(0.62f, 0.70f, 0.74f), MarkOnC = new Color(0.35f, 0.95f, 0.45f);

        static Material Mat(string n, Color c)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Location/Mountain", "Materials");
            string p = $"{MatDir}/{n}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = Fortress.Rendering.FortRender.NewLit(c, 0.25f, n); AssetDatabase.CreateAsset(m, p); }
            return m;
        }

        static Transform Solid(string n, Vector3 center, Vector3 size, Quaternion rot, string mat, Color c, Transform parent)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n;
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(center, rot); g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat, c);
            g.isStatic = true;
            return g.transform;
        }
        static Transform Box(string n, float x0, float x1, float y0, float y1, float z0, float z1, string mat, Color c, Transform parent)
            => Solid(n, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, mat, c, parent);
        static Transform Floor(string n, float x0, float x1, float z0, float z1, float y, Transform p, string mat = "Пол", Color? c = null)
            => Box(n, x0, x1, L.Bottom, y, z0, z1, mat, c ?? FloorC, p);
        static Transform Wall(string n, float x0, float x1, float z0, float z1, float top, Transform p)
            => Box(n, x0, x1, L.Bottom, top, z0, z1, "Стена", WallC, p);

        /// <summary>Наклонная плита вдоль X: верх идёт от (x0, y0) до (x1, y1), ширина z0..z1, толщина t вниз.</summary>
        static Transform Ramp(string n, float x0, float y0, float x1, float y1, float z0, float z1, float t, string mat, Color c, Transform p)
        {
            Vector3 a = new Vector3(x0, y0, (z0 + z1) * 0.5f), b = new Vector3(x1, y1, (z0 + z1) * 0.5f), d = (b - a).normalized;
            Vector3 nrm = Vector3.Cross(Vector3.forward, d);        // вверх от плиты (d на восток → +Y)
            if (nrm.y < 0f) nrm = -nrm;
            Quaternion rot = Quaternion.LookRotation(Vector3.forward, nrm);
            return Solid(n, (a + b) * 0.5f - nrm * (t * 0.5f), new Vector3((b - a).magnitude, t, z1 - z0), rot, mat, c, p);
        }

        /// <summary>Выступ «треугольник»: куб на ребре (повёрнут 45° по двум осям), наполовину в поверхности.</summary>
        static void Tooth(string n, Vector3 at, float size, Transform p)
            => Solid(n, at, Vector3.one * size, Quaternion.Euler(45f, 45f, 0f), "Камень", RockC, p);

        static void Label(string text, Vector3 at, float yaw, Transform parent, bool flat = true, float size = 0.02f)
        {
            var g = new GameObject("Надпись: " + text.Replace('\n', ' '));
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(at + Vector3.up * 0.01f, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(flat ? 70f : 0f, 0f, 0f));
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 64; tm.characterSize = size; tm.anchor = flat ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center; tm.color = new Color(1f, 0.82f, 0.45f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); tm.font = font;
            string p = $"{MatDir}/Текст.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find("Fortress/Pf01 Text")); AssetDatabase.CreateAsset(m, p); }
            m.mainTexture = font.material.mainTexture;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        static void Save(string title, Vector3 at, Transform parent)
        {
            var root = new GameObject("Сейв: " + title); root.transform.SetParent(parent, false);
            root.transform.position = at + Vector3.forward * 0.4f;          // столбик слева от хода (север)
            root.AddComponent<SphereCollider>().center = Vector3.up * 0.2f;
            var cp = root.AddComponent<PfCheckpoint>();
            cp.title = title; cp.spawn = at; cp.yaw = L.StartYaw;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder); post.name = "столбик";
            Object.DestroyImmediate(post.GetComponent<Collider>());
            post.transform.SetParent(root.transform, false);
            post.transform.position = root.transform.position + Vector3.up * 0.25f; post.transform.localScale = new Vector3(0.06f, 0.25f, 0.06f);
            post.GetComponent<MeshRenderer>().sharedMaterial = Mat("Отметка", MarkC);
            cp.post = post.GetComponent<Renderer>();
            cp.idle = Mat("Отметка", MarkC); cp.visited = Mat("Отметка была", MarkSeenC); cp.active = Mat("Отметка горит", MarkOnC);
            Label("S", root.transform.position + Vector3.up * 0.62f, L.StartYaw - 90f + 90f, root.transform, false, 0.012f);
        }

        [MenuItem("Fortress/Mountain/Build Mountain 01")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Mountain] сборка: выйди из Play"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Гора: твёрдое").transform;
            float up = L.WallUp, T = L.WallT, hw = L.Half;

            // 1 СТАРТ H — ломаная коридора (как блок 1 уровня 02), кочки «2x», ворота «0 из 1», сугроб вокруг
            {
                var b = new GameObject("1 Старт H").transform; b.SetParent(world, false);
                var P = L.StartLine; int n = P.Length;
                for (int i = 0; i + 1 < n; i++)
                {
                    Vector3 d = P[i + 1] - P[i]; float len = d.magnitude; d /= len;
                    float back = i > 0 ? hw : 0f;
                    Vector3 c = (P[i] + P[i + 1]) * 0.5f - d * (back * 0.5f); c.y = L.Bottom * 0.5f;
                    Solid($"пол {i + 1}", c, new Vector3(2f * hw + 0.2f, -L.Bottom, len + back), Quaternion.LookRotation(d, Vector3.up), "Пол", FloorC, b);
                }
                var Lp = new Vector3[n]; var Rp = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 dPrev = i > 0 ? (P[i] - P[i - 1]).normalized : (P[1] - P[0]).normalized;
                    Vector3 dNext = i < n - 1 ? (P[i + 1] - P[i]).normalized : dPrev;
                    Vector3 lp = Vector3.Cross(Vector3.up, dPrev), ln = Vector3.Cross(Vector3.up, dNext);
                    Vector3 m = (lp + ln).normalized; float k = hw / Mathf.Max(0.3f, Vector3.Dot(m, ln));
                    Lp[i] = P[i] + m * k; Rp[i] = P[i] - m * k;
                }
                for (int i = 0; i + 1 < n; i++)
                {
                    Vector3 d = (P[i + 1] - P[i]).normalized, left = Vector3.Cross(Vector3.up, d);
                    WallAlong($"стена 1 {i + 1}", Lp[i], Lp[i + 1], left, T, L.Bottom, up, b);
                    WallAlong($"стена 2 {i + 1}", Rp[i], Rp[i + 1], -left, T, L.Bottom, up, b);
                    if (i > 0) foreach (var c in new[] { Lp[i], Rp[i] })
                        Solid("угол излома", new Vector3(c.x, (L.Bottom + up) * 0.5f, c.z), new Vector3(0.05f, up - L.Bottom, 0.05f), Quaternion.identity, "Стена", WallC, b);
                }
                foreach (var (x0, x1) in L.StartBumps) Box("кочка «2x»", x0, x1, 0f, L.BumpH, -hw, hw, "Ступень", StepA, b);
                // ворота «0 из 1» — закрыты, пока не принесён альпинист (счётчик — точка 9)
                var gate = Box("ворота «0 из 1»", L.GateX - T, L.GateX, 0f, 0.9f, -hw - T, hw + T, "Ворота", GateC, b);
                gate.gameObject.isStatic = false;
                Box("ворота: основание", L.GateX - T, L.GateX, L.Bottom, 0f, -hw - T, hw + T, "Стена", WallC, b);
                Label("0 / 1", new Vector3(L.GateX + 0.005f, 0.55f, 0f), -90f, b, false, 0.03f);
                // сугроб вокруг старта (автор: «сугроб, в который падаешь — смерть, или непреодолимая стена»): ниже стен, за ними
                Box("сугроб (запад)", -2.6f, L.GateX - T, L.Bottom, -0.5f, -2.2f, 2.0f, "Снег", SnowC, b);
                Box("сугроб (юг)", L.GateX - T, 2.6f, L.Bottom, -0.5f, -2.2f, -hw - T, "Снег", SnowC, b);
            }

            // 2–3 РАЗВИЛКА: площадка, непреодолимая стена, 45° с камнями (север), 60° ступеньки-зарубки (юг), верх
            {
                var b = new GameObject("2–3 Развилка 45° / 60°").transform; b.SetParent(world, false);
                float z0 = L.ForkZ0, z1 = L.ForkZ1, top = L.Y1 + up;
                Floor("площадка", L.LandX0, L.LandX1, z0, z1, L.Y0, b);
                Wall("стена площадки (запад, юг)", L.LandX0 - T, L.LandX0, z0 - T, L.StartLine[3].z - hw, up, b);
                Wall("стена площадки (запад, север)", L.LandX0 - T, L.LandX0, L.StartLine[3].z + hw, z1 + T, up, b);
                Wall("стена развилки (юг)", L.LandX0 - T, L.UpX1, z0 - T, z0, top, b);
                Wall("стена развилки (север)", L.LandX0 - T, L.UpX1, z1, z1 + T, top, b);
                Box("непреодолимая стена", L.LandX1, L.ForkTopX, L.Bottom, L.Y1 + up, L.BlockZ0, L.BlockZ1, "Скала", RockC, b);
                // 45° — склон под рукой, камни-зацепы (на схеме сверху — штриховка «ʌʌʌ»)
                Ramp("склон 45°", L.LandX1, L.Y0, L.ForkTopX, L.Y1, L.BlockZ1, z1, 0.12f, "Склон", StepA, b);
                Box("склон 45°: опора", L.LandX1 + 0.05f, L.ForkTopX, L.Bottom, L.Y0 - 0.1f, L.BlockZ1, z1, "Стена", WallC, b);
                for (int i = 0; i < 3; i++)
                {
                    float f = 0.25f + 0.25f * i, x = Mathf.Lerp(L.LandX1, L.ForkTopX, f), y = Mathf.Lerp(L.Y0, L.Y1, f);
                    float zz = Mathf.Lerp(L.BlockZ1, z1, i % 2 == 0 ? 0.35f : 0.65f);
                    Solid($"камень-зацеп {i + 1}", new Vector3(x, y + 0.03f, zz), new Vector3(0.09f, 0.09f, 0.09f), Quaternion.Euler(0f, 30f * i, 45f), "Зацеп", HoldC, b);
                }
                // 60° — ступеньки-зарубки по 0.2 (проступь 0.2 / tg 60° ≈ 0.115)
                float tr = L.Step60Tread, sx = L.ForkTopX - L.Steps60 * tr;
                Floor("пол перед ступеньками 60°", L.LandX1, sx, z0, L.BlockZ0, L.Y0, b);
                for (int i = 0; i < L.Steps60; i++)
                    Floor($"зарубка 60° {i + 1}", sx + i * tr, L.ForkTopX, z0, L.BlockZ0, 0.2f * (i + 1), b, "Ступень", StepA);
                Floor("верх развилки", L.ForkTopX, L.UpX1, z0, z1, L.Y1, b);
                Wall("стена верха (юг, до сыпучки)", L.UpX1, L.UpX1 + T, z0 - T, L.SandZ - hw, top, b);
                Wall("стена верха (север, до сыпучки)", L.UpX1, L.UpX1 + T, L.SandZ + hw, z1 + T, top, b);
            }

            // 4 СЫПУЧКА (дно на ступень ниже; шары и кочки — точка 3), 5 СЕЙВ
            {
                var b = new GameObject("4–5 Сыпучка и сейв").transform; b.SetParent(world, false);
                float z0 = L.SandZ - hw, z1 = L.SandZ + hw, top = L.Y1 + up;
                Floor("дно сыпучки", L.SandX0, L.SandX1, z0, z1, L.YSand, b, "Сыпучка", SandC);
                Floor("сейв", L.SandX1, L.Save1X1, z0, z1, L.Y1, b);
                Wall("стена (юг)", L.SandX0, L.Save1X1, z0 - T, z0, top, b);
                Wall("стена (север)", L.SandX0, L.Save1X1, z1, z1 + T, top, b);
            }

            // 6 ЛЕДЯНОЙ СПУСК: склон на восток, вход с юга, выход на севере, выступы-треугольники
            {
                var b = new GameObject("6 Ледяной спуск").transform; b.SetParent(world, false);
                float z0 = L.IceZ0, z1 = L.IceZ1, top = L.Y1 + up;
                Ramp("лёд", L.IceX0, L.Y1, L.IceX1, L.YLow, z0, z1, 0.15f, "Лёд", IceC, b);
                Box("лёд: опора", L.IceX0, L.IceX1, L.Bottom, L.YLow - 0.15f, z0, z1, "Стена", WallC, b);
                Wall("стена (юг)", L.IceX0, L.IceX1, z0 - T, z0, top, b);
                Wall("стена (север) — от неё отталкиваются", L.IceX0 - T, L.IceX1, z1, z1 + T, top, b);
                Wall("стена (запад, за сейвом)", L.IceX0 - T, L.IceX0, L.SandZ + hw, z1 + T, top, b);
                Wall("стена (восток) — прямо вниз не выйти", L.IceX1, L.IceX1 + T, z0 - T, L.IceExitZ0, top, b);
                foreach (var t in L.IceTeeth) Tooth("выступ", new Vector3(t.x, L.IceY(t.x) + 0.02f, t.y), L.ToothSize, b);
            }

            // 7 УЩЕЛЬЕ: высокие стены, выступы на высоте головы
            {
                var b = new GameObject("7 Ущелье").transform; b.SetParent(world, false);
                float z0 = L.GorgeZ0, z1 = L.GorgeZ1, top = L.Y1 + up;
                Floor("дно ущелья", L.GorgeX0, L.GorgeX1, z0, z1, L.YLow, b);
                Wall("стена ущелья (юг)", L.GorgeX0, L.GorgeX1, z0 - T, z0, top, b);
                Wall("стена ущелья (север)", L.GorgeX0, L.GorgeX1, z1, z1 + T, top, b);
                foreach (float x in L.GorgeTeethX)
                {
                    Tooth("выступ (юг)", new Vector3(x, L.YLow + 0.25f, z0), 0.2f, b);
                    Tooth("выступ (север)", new Vector3(x + 0.2f, L.YLow + 0.25f, z1), 0.2f, b);
                }
            }

            // 8 КАМНЕПАД: площадка, сейвы на входе и выходе (камни — точка 5)
            {
                var b = new GameObject("8 Камнепад").transform; b.SetParent(world, false);
                float z0 = L.RockZ0, z1 = L.RockZ1, top = L.YLow + up;
                Floor("площадка камнепада", L.RockX0, L.RockS1, z0, z1, L.YLow, b);
                Wall("стена (юг)", L.RockX0 - T, L.RockS1, z0 - T, z0, top, b);
                Wall("стена (север, к горе)", L.RockX0 - T, L.RockS1, z1, z1 + T, top, b);
                Wall("стена входа (юг)", L.RockX0 - T, L.RockX0, z0 - T, L.GorgeZ0, L.Y1 + up, b);
                Wall("стена входа (север)", L.RockX0 - T, L.RockX0, L.GorgeZ1, z1 + T, L.Y1 + up, b);
                Box("линия входа", L.RockS0 - 0.01f, L.RockS0 + 0.01f, L.YLow, L.YLow + 0.003f, z0, z1, "Линия", MarkC, b).GetComponent<Collider>().enabled = false;
                Box("линия выхода", L.RockX1 - 0.01f, L.RockX1 + 0.01f, L.YLow, L.YLow + 0.003f, z0, z1, "Линия", MarkC, b).GetComponent<Collider>().enabled = false;
            }

            // 10 ЛИФТ: шахта у выхода (платформа и рычаг — точка 6), верхняя площадка
            {
                var b = new GameObject("10 Лифт с рычагом (проём)").transform; b.SetParent(world, false);
                float topW = L.YLift + up;
                Floor("дно шахты", L.ShaftX0, L.ShaftX1, L.ShaftZ0, L.ShaftZ1, L.YLow, b);
                Wall("стена камнепада (восток, юг)", L.ShaftX0, L.ShaftX1, L.RockZ0 - T, L.ShaftZ0 - T, L.YLow + up, b);
                Wall("стена камнепада (восток, север)", L.ShaftX0, L.ShaftX1, L.ShaftZ1 + T, L.RockZ1 + T, L.YLow + up, b);
                Wall("шахта (юг)", L.ShaftX0, L.ShaftX1, L.ShaftZ0 - T, L.ShaftZ0, topW, b);
                Wall("шахта (север)", L.ShaftX0, L.ShaftX1, L.ShaftZ1, L.ShaftZ1 + T, topW, b);
                Floor("верх лифта", L.ShaftX1, L.LiftTopX1, L.LiftTopZ0, L.LiftTopZ1, L.YLift, b);
                Wall("верх лифта (юг)", L.ShaftX1, L.LiftTopX1, L.LiftTopZ0 - T, L.LiftTopZ0, topW, b);
                Wall("верх лифта (север)", L.ShaftX1, L.LiftTopX1, L.LiftTopZ1, L.LiftTopZ1 + T, topW, b);
            }

            // 9, 11, 12 ОБРЫВ ПОД КАНАТКОЙ: скалы внизу, стены по бокам; упал — к сейву «верх лифта»
            {
                var b = new GameObject("9–12 Обрыв под канаткой (проём)").transform; b.SetParent(world, false);
                float x0 = L.ChasmX0, x1 = L.ChasmX1, z0 = L.ChasmZ0, z1 = L.ChasmZ1, top = L.YTop + up;
                Box("дно обрыва", x0, x1, L.Bottom - 0.5f, L.YChasm, z0, z1, "Скала", RockC, b);
                var rnd = new System.Random(9);
                for (int i = 0; i < 18; i++)
                {
                    float x = Mathf.Lerp(x0 + 0.2f, x1 - 0.2f, (float)rnd.NextDouble()), z = Mathf.Lerp(z0 + 0.2f, z1 - 0.2f, (float)rnd.NextDouble());
                    float s = 0.25f + 0.3f * (float)rnd.NextDouble();
                    Solid("скала", new Vector3(x, L.YChasm, z), Vector3.one * s, Quaternion.Euler(45f, (float)rnd.NextDouble() * 90f, 35f), "Скала", RockC, b);
                }
                Wall("стена обрыва (юг)", x0, x1, z0 - T, z0, top, b);
                Wall("стена обрыва (север)", x0, x1, z1, z1 + T, top, b);
                Wall("стена обрыва (запад, юг)", x0 - T, x0, z0 - T, L.LiftTopZ0 - T, L.YLift + up, b);
                Wall("стена обрыва (запад, север)", x0 - T, x0, L.LiftTopZ1 + T, z1 + T, L.YLift + up, b);
                Wall("стена обрыва (восток, юг)", x1, x1 + T, z0 - T, L.TopZ - hw - T, top, b);
                Wall("стена обрыва (восток, север)", x1, x1 + T, L.TopZ + hw + T, z1 + T, top, b);
                var fz = new GameObject("обрыв: назад к сейву «верх лифта»").AddComponent<PfFallZone>(); fz.transform.SetParent(b, false);
                fz.transform.position = new Vector3((x0 + x1) * 0.5f, (L.YChasm + 0.6f) * 0.5f, (z0 + z1) * 0.5f);
                fz.size = new Vector3(x1 - x0, 0.6f - L.YChasm + 0.6f, z1 - z0);
                fz.spawn = L.Saves[4].at; fz.yaw = L.StartYaw; fz.title = "сейв у верха лифта";
            }

            // 13 ВЕРШИНА HA: зеркало старта, ступени к альпинисту, «неприятные камни»
            {
                var b = new GameObject("13 Вершина HA").transform; b.SetParent(world, false);
                float z0 = L.TopZ - hw, z1 = L.TopZ + hw, topW = L.YSummit + up;
                Floor("площадка HA", L.TopX0, L.TopStepsX0, z0, z1, L.YTop, b);
                foreach (var (x0, x1) in L.TopBumps) Box("кочка «2x»", x0, x1, L.YTop, L.YTop + L.BumpH, z0, z1, "Ступень", StepA, b);
                for (int i = 0; i < L.TopSteps; i++)
                    Floor($"ступень к альпинисту {i + 1}", L.TopStepsX0 + i * L.TopTread, L.TopStepsX0 + (i + 1) * L.TopTread, z0, z1, L.YTop + L.TopRise * (i + 1), b, "Ступень", StepA);
                Floor("вершина", L.TopUpX0, L.TopX1, z0, z1, L.YSummit, b, "Снег", SnowC);
                for (int i = 0; i < 4; i++)
                    Solid($"неприятный камень {i + 1}", new Vector3(L.TopUpX0 + 0.2f + 0.13f * i, L.YSummit + 0.02f, L.TopZ + (i % 2 == 0 ? -0.2f : 0.15f)),
                          new Vector3(0.07f, 0.07f, 0.07f), Quaternion.Euler(20f, 40f * i, 35f), "Камень", RockC, b);
                Wall("стена HA (юг)", L.TopX0, L.TopX1, z0 - T, z0, topW, b);
                Wall("стена HA (север)", L.TopX0, L.TopX1, z1, z1 + T, topW, b);
                Wall("стена HA (восток)", L.TopX1, L.TopX1 + T, z0 - T, z1 + T, topW, b);
            }

            // ГОРА — кусок локации, с неё сыплются камни (MeshCollider, статично)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(MountainFbx);
                if (fbx)
                {
                    var mt = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                    mt.name = "Гора (Blender)";
                    mt.transform.SetPositionAndRotation(L.MountainAt, Quaternion.identity);
                    mt.transform.localScale = Vector3.one * L.MountainScale;
                    foreach (var mf in mt.GetComponentsInChildren<MeshFilter>())
                    { mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; mf.gameObject.isStatic = true; }
                }
                else Debug.LogError("[Mountain] нет модели " + MountainFbx);
            }

            var marks = new GameObject("Гора: сейвы и надписи").transform;
            foreach (var (name, at) in L.Saves) Save(name, at, marks);
            foreach (var (at, yaw, text) in L.Hints()) Label(text, at, yaw, marks);

            var run = new GameObject("Забег (сейвы, пауза)"); var pr = run.AddComponent<PfRun>(); pr.coinsHud = false; run.AddComponent<PfPause>();

            var sun = new GameObject("Свет").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefab);
            if (!heroAsset) { Debug.LogError("[Mountain] нет префаба героя " + HeroPrefab); return; }
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
            hero.transform.SetPositionAndRotation(L.Start, Quaternion.Euler(0f, L.StartYaw, 0f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            const string Unt = "Assets/Settings/HDRP/Scenes/Untitled_Atmosphere.asset", Own = "Assets/Settings/HDRP/Scenes/Mountain01_Atmosphere.asset";
            if (AssetDatabase.LoadMainAssetAtPath(Unt) != null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(Own) != null) AssetDatabase.DeleteAsset(Own);
                AssetDatabase.MoveAsset(Unt, Own);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[Mountain] срез собран: " + ScenePath);
        }

        static void WallAlong(string n, Vector3 a, Vector3 b, Vector3 outDir, float t, float y0, float y1, Transform parent)
        {
            Vector3 d = b - a; d.y = 0f; float len = d.magnitude; if (len < 0.01f) return;
            Vector3 mid = (a + b) * 0.5f + outDir * (t * 0.5f); mid.y = (y0 + y1) * 0.5f;
            Solid(n, mid, new Vector3(t, y1 - y0, len), Quaternion.LookRotation(d / len, Vector3.up), "Стена", WallC, parent);
        }
    }
}
