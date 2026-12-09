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
                    float snow = SnowAt(steep, Mathf.Clamp01(hh), u, v);      // то же правило, что в RepaintSnow
                    am[j, i, 0] = snow; am[j, i, 1] = 1f - snow;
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

        // ---------------------------------------------------------------- ПРЕФАБЫ ЛОКАЦИИ
        // Автор 2026-12-05: «всё остальное в префабы тоже». Каждая деталь локации — префаб в Assets/Location/Mountain/Prefabs;
        // в сцене у экземпляра только место, поворот, растяжение и свои числа (ход, линия, название). Префаб собирается
        // один раз; если он уже есть — берётся как есть (правки автора в префабе не затираются).
        /// <summary>Имена префабов, которые сборщик должен пересобрать поверх существующих (когда автор просит переделать саму деталь).</summary>
        public static readonly System.Collections.Generic.HashSet<string> RebuildPrefabs = new System.Collections.Generic.HashSet<string>();

        static GameObject Prefab(string name, System.Func<GameObject> build)
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder(Dir, "Prefabs");
            string path = $"{PrefabDir}/{name}.prefab";
            var have = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (have && !RebuildPrefabs.Remove(name)) return have;
            var tmp = build(); tmp.name = name;
            var saved = PrefabUtility.SaveAsPrefabAsset(tmp, path);
            Object.DestroyImmediate(tmp);
            return saved;
        }
        static GameObject Spawn(GameObject prefab, string name, Transform parent)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); g.name = name; return g;
        }
        static GameObject AllStatic(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true; return g; }
        static GameObject Kit(string path, Transform parent, bool keepColliders)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            if (!keepColliders) foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
            return g;
        }

        /// <summary>Щит настила тропы 0.6 × 0.5 м: четыре доски на двух лагах (blender/mountain/build_walk_parts.py; автор 2026-12-05:
        /// «нормального размера доски, а то они плоские»). Коллайдер — ровная коробка по верху досок (щели и перекос досок тело
        /// не цепляют). Длина пролёта — растяжение экземпляра по Z.</summary>
        static GameObject ShieldPf() => Prefab("Plank_Shield", () =>
        {
            var root = new GameObject();
            root.AddComponent<BoxCollider>().size = new Vector3(PlankW, PlankT, PlankL);
            var m = Part("Plank_Walk.fbx", "доски", root.transform); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            return AllStatic(root);
        });
        /// <summary>ПЕРИЛА: отбойная доска 9 см у настила, две стойки, поручень на RailH. Твёрдое — по форме (сплошная коробка-стенка
        /// заслоняла курсор). ПОРУЧЕНЬ — настоящий зацеп для руки (ProtoHold, как перила арены героя): кисть к нему прилипает и держит
        /// на любом склоне. Без него рука бралась за перила как за стенку — герой повисал и съезжал (запись автора 05.12 14:20).</summary>
        static void BuildRail(Transform rail, bool handhold)
        {
            // Высота отдельного поручня 0.5 м: хват за верх стенки ниже 0.4 контроллер считает ступенью и поднимает тело «на уступ»
            // толщиной 3 см (замер: 56 кадров из 60, путь 2.3 м); выше 0.4 — только упор, без подъёма.
            float H = handhold ? HoldWallH : RailH;
            float RL = PlankL + 0.04f, barY = 0.02f + H - 0.02f;
            void RailBox(Vector3 c, Vector3 size) { var b = rail.gameObject.AddComponent<BoxCollider>(); b.center = c; b.size = size; }
            // Преграда для тела (отбойная доска и стойки) — только у перил тропы. У отдельного поручня её НЕТ, как у камней-зацепов:
            // тело, подтянутое к поручню, упиралось в стойки, контроллер принимал это за ступень и поднимал тело «на уступ» над
            // поручнем, а опоры там нет — падало и лезло снова (запись автора 05.12 14:34: за 6 с хвата тело мотало на ±0.4 м, круг 360°).
            // Вторая запись (14:40) — без преграды: кисть на поручне в 0.26 м над склоном, тело подтягивается ПОД неё, внутрь перил,
            // и крутится вокруг точки хвата (курс прошёл 360°). Итог: поручень — сплошная твёрдая стенка (тело в перила не входит),
            // а зацеп — у её ОСНОВАНИЯ (HoldBar): кисть не выше опоры тела, значит контроллер не начинает подъём «на уступ».
            if (handhold) RailBox(new Vector3(0f, (H + 0.02f) * 0.5f, 0f), new Vector3(0.03f, H + 0.02f, RL));
            else
            {
                RailBox(new Vector3(0f, 0.02f + 0.045f, 0f), new Vector3(0.03f, 0.09f, RL));
                foreach (float z in new[] { -0.2f, 0.2f }) RailBox(new Vector3(0f, 0.02f + RailH * 0.5f, z), new Vector3(0.042f, RailH, 0.042f));
            }
            // Поручень: у ОТДЕЛЬНЫХ перил (ставит автор — на склоне, как поручни) — зацеп для руки; у перил секций тропы — просто
            // твёрдая перекладина. С зацепом на тропе кисть сама липла к перилам, тянула тело вбок через отбойную доску, и герой
            // срывался на первом метре (замер), без зацепа — проходит тропу по оси до конца.
            if (handhold) HoldBar(rail); else RailBox(new Vector3(0f, barY, 0f), new Vector3(0.042f, 0.042f, RL));
            var toe = Spawn(WoodPostPf(), "отбойная доска", rail); toe.transform.localPosition = new Vector3(0f, 0.02f + 0.045f, -RL * 0.5f);
            toe.transform.localRotation = Quaternion.FromToRotation(Vector3.down, Vector3.forward); toe.transform.localScale = new Vector3(0.4f, RL, 1.3f);
            foreach (float z in new[] { -0.2f, 0.2f })
            {
                var st = Spawn(WoodPostPf(), "стойка перил", rail); st.transform.localPosition = new Vector3(0f, 0.02f + H, z);
                st.transform.localRotation = Quaternion.identity; st.transform.localScale = new Vector3(0.6f, H + 0.06f, 0.6f);
            }
            if (handhold)
            {
                var mid = Spawn(WoodPostPf(), "средняя доска", rail); mid.transform.localPosition = new Vector3(0f, 0.02f + H * 0.5f, -RL * 0.5f);
                mid.transform.localRotation = Quaternion.FromToRotation(Vector3.down, Vector3.forward); mid.transform.localScale = new Vector3(0.4f, RL, 1.3f);
            }
            var bar = Spawn(WoodPostPf(), "поручень", rail); bar.transform.localPosition = new Vector3(0f, barY, -RL * 0.5f);
            bar.transform.localRotation = Quaternion.FromToRotation(Vector3.down, Vector3.forward); bar.transform.localScale = new Vector3(0.6f, RL, 0.6f);
        }
        /// <summary>Зацеп — ТОЛЬКО поручень, отдельным объектом. Контроллер делает всё, что помечено зацепом, проходимым для тела
        /// («зацепы только для руки»): зацеп на перилах целиком выключал отбойную доску и стойки как преграду.</summary>
        const float HoldWallH = 0.5f, HoldLineY = 0.03f;
        static void HoldBar(Transform rail)
        {
            float RL = PlankL + 0.04f;
            var old = rail.Find("зацеп поручня"); if (old) Object.DestroyImmediate(old.gameObject);
            // без своего коллайдера: коллайдеры зацепа контроллер делает проходимыми для тела, а твёрдое здесь — стенка на самих перилах
            var g = new GameObject("зацеп поручня"); g.transform.SetParent(rail, false); g.transform.localPosition = new Vector3(0f, HoldLineY, 0f);
            var hold = g.AddComponent<Fortress.Hero.Proto.ProtoHold>(); hold.a = new Vector3(0f, 0f, -RL * 0.5f); hold.b = new Vector3(0f, 0f, RL * 0.5f);
        }
        /// <summary>Привести перила (в префабе) к виду «преграда + поручень-зацеп»: снять зацеп и коробку поручня с самих перил.</summary>
        static bool ReworkRail(Transform rail, bool handhold)
        {
            if (!rail) return false; float RL = PlankL + 0.04f, barY = 0.02f + RailH - 0.02f; bool changed = false;
            var h = rail.GetComponent<Fortress.Hero.Proto.ProtoHold>(); if (h) { Object.DestroyImmediate(h); changed = true; }
            BoxCollider bar = null; foreach (var b in rail.GetComponents<BoxCollider>()) if (Mathf.Abs(b.center.y - barY) < 0.01f && b.size.y < 0.06f) bar = b;
            var hb = rail.Find("зацеп поручня");
            if (handhold)
            {
                foreach (var b in rail.GetComponents<BoxCollider>()) Object.DestroyImmediate(b);
                for (int i = rail.childCount - 1; i >= 0; i--) Object.DestroyImmediate(rail.GetChild(i).gameObject);
                BuildRail(rail, true); changed = true;                              // отдельный поручень пересобирается целиком
            }
            else
            {
                if (hb) { Object.DestroyImmediate(hb.gameObject); changed = true; }
                if (!bar) { var b = rail.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0f, barY, 0f); b.size = new Vector3(0.042f, 0.042f, RL); changed = true; }
            }
            return changed;
        }

        /// <summary>Перила отдельной вещью — ставить где угодно (автор вынес два куска на каменный склон как поручни).</summary>
        static GameObject RailPf() => Prefab("Trail_Rail", () => { var g = new GameObject(); BuildRail(g.transform, true); return g; });

        /// <summary>Починка перил в уже стоящей сцене, НЕ трогая расстановку автора: поручню перил в префабе секции добавляется зацеп
        /// (правка внутри префаба — снятые автором перила у секций остаются снятыми); перила, вынесенные автором отдельными
        /// объектами, заменяются экземплярами префаба Trail_Rail на тех же местах.</summary>
        public static string FixRails()
        {
            int inPrefab = 0, standalone = 0;
            RailPf();                                                                // префаб отдельных перил есть
            foreach (var (path, child) in new[] { ($"{PrefabDir}/Plank_Section.prefab", "перила"), ($"{PrefabDir}/Trail_Rail.prefab", "") })
            {
                var content = PrefabUtility.LoadPrefabContents(path);
                if (ReworkRail(child == "" ? content.transform : content.transform.Find(child), child == "")) { PrefabUtility.SaveAsPrefabAsset(content, path); inPrefab++; }
                PrefabUtility.UnloadPrefabContents(content);
            }
            var pf = RailPf();
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t || !t.name.StartsWith("перила") || PrefabUtility.IsPartOfPrefabInstance(t.gameObject) || !t.Find("поручень")) continue;
                    var g = Spawn(pf, t.name, t.parent); g.transform.SetSiblingIndex(t.GetSiblingIndex());
                    g.transform.SetPositionAndRotation(t.position, t.rotation); g.transform.localScale = t.localScale;
                    Object.DestroyImmediate(t.gameObject); standalone++;
                }
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return $"[Mountain] перила: префабов приведено к виду «преграда + поручень-зацеп» — {inPrefab}; отдельных перил заменено префабом Trail_Rail: {standalone}";
        }

        /// <summary>Секция тропы: щит и его опоры одной единицей — стойка и подкос под началом щита (их длину и наклон под склон ставит
        /// RefitSupports у каждого экземпляра).</summary>
        static GameObject SectionPf() => Prefab("Plank_Section", () =>
        {
            var root = new GameObject();
            var sh = Spawn(ShieldPf(), "щит", root.transform); sh.transform.localPosition = Vector3.zero; sh.transform.localRotation = Quaternion.identity;
            Vector3 o = new Vector3(PlankW * 0.5f - 0.1f, -0.07f, -PlankL * 0.5f);
            var post = Spawn(WoodPostPf(), "стойка", root.transform); post.transform.localPosition = o; post.transform.localRotation = Quaternion.identity;
            var br = Spawn(WoodPostPf(), "подкос", root.transform); br.transform.localPosition = o;
            br.transform.localRotation = Quaternion.FromToRotation(Vector3.down, new Vector3(-1f, -1f, 0f).normalized);
            // ПЕРИЛА по внешнему краю (автор 2026-12-05: «поставь перила» — бот срывался с висящей части тропы шириной 0.6 м):
            // поручень на RailH над досками на двух стойках, из того же бруса. Твёрдые: коробка от досок до поручня — тело за край
            // не съезжает. Стоят со стороны +X; с какой стороны обрыв у конкретной секции — ставит RefitSupports.
            var rail = new GameObject("перила").transform; rail.SetParent(root.transform, false); rail.localPosition = new Vector3(RailX, 0f, 0f);
            BuildRail(rail, false);
            return root;
        });
        /// <summary>Деревянная стойка 1 м (ноль — верх); длина — растяжение экземпляра по Y. Стойки и подкосы тропы.</summary>
        static GameObject WoodPostPf() => Prefab("Wood_Post", () =>
        {
            var root = new GameObject();
            var m = Part("Wood_Post.fbx", "брус", root.transform); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            return AllStatic(root);
        });
        /// <summary>Деревянный настил DeckBaseW × DeckBaseL м из тех же досок, что тропа: четыре щита 0.6 × 0.5 (автор 2026-12-05 о двух
        /// плоских настилах: «эти два места почему остались??»). Коллайдер — ровная коробка. Другой размер — растяжение экземпляра.</summary>
        const float DeckBaseW = 1.2f, DeckBaseL = 1.0f;
        static GameObject DeckPf() => Prefab("Plank_Deck", () =>
        {
            var root = new GameObject();
            root.AddComponent<BoxCollider>().size = new Vector3(DeckBaseW, PlankT, DeckBaseL);
            int k = 0;
            foreach (float x in new[] { -0.3f, 0.3f }) foreach (float z in new[] { -0.25f, 0.25f })
            {
                var m = Part("Plank_Walk.fbx", "доски " + (++k), root.transform);
                m.transform.localPosition = new Vector3(x, 0f, z); m.transform.localRotation = Quaternion.Euler(0f, k % 2 == 0 ? 180f : 0f, 0f);
            }
            return AllStatic(root);
        });
        /// <summary>Настилы, собранные из старого плоского префаба, заменить на месте настилом из досок (место, поворот, размер прежние).</summary>
        public static string RedoDecks()
        {
            RebuildPrefabs.Add("Plank_Deck"); var pf = DeckPf(); int n = 0; string log = "";
            foreach (var (rootName, name, w, l) in new[] { (LiftRoot, "верхний настил", DeckW, DeckLen), (ZoneRoot, "конечный настил", 1.0f, 0.8f) })
            {
                var r = GameObject.Find(rootName); var old = r ? r.transform.Find(name) : null; if (!old) { log += name + ": нет; "; continue; }
                Vector3 pos = old.position; Quaternion rot = old.rotation; int idx = old.GetSiblingIndex(); Transform parent = old.parent;
                Object.DestroyImmediate(old.gameObject);
                var g = Spawn(pf, name, parent); g.transform.SetSiblingIndex(idx);
                g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = new Vector3(w / DeckBaseW, 1f, l / DeckBaseL);
                n++; log += $"{name} {w} × {l} м; ";
            }
            if (n > 0) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return $"настилов из досок: {n} ({log})";
        }
        static void FenceModel(GameObject m, float mLen, float mH, float sx, float sy, float x)
        {
            m.transform.localScale = new Vector3(sx, sy, 1f); m.transform.localPosition = new Vector3(x, -0.05f, 0f);
            var box = m.AddComponent<BoxCollider>();                       // в осях модели: от 0.3 под землёй до верха жердей
            box.center = new Vector3(0f, (mH - 0.4f / sy) * 0.5f, 0f); box.size = new Vector3(mLen, mH + 0.4f / sy, 0.16f);
        }
        /// <summary>Секция забора 2.06 м, высота 0.63; длина — растяжение экземпляра по X.</summary>
        static GameObject FencePf() => Prefab("Fence_Section", () =>
        {
            var root = new GameObject();
            FenceModel(Kit(FencePrefab, root.transform, false), FenceModelLen, FenceModelH, 1f, FenceScaleY, 0f);
            return AllStatic(root);
        });
        /// <summary>Калитка 1.5 м: корень — петля (кинематика + PfClimberGate), створка — металлическая решётка.</summary>
        static GameObject GatePf() => Prefab("Fence_Gate", () =>
        {
            var root = new GameObject();
            root.AddComponent<Rigidbody>().isKinematic = true;
            root.AddComponent<PfClimberGate>().doorway = new Vector3(GateW * 0.5f, 0f, 0f);
            FenceModel(Kit(GatePrefab, root.transform, false), 1.95f, 2.87f, (GateW + 0.04f) / 1.95f, 0.85f / 2.87f, GateW * 0.5f);
            return root;
        });
        /// <summary>Площадка подъёмника LiftW м (0.6; была 0.3 — автор 05.12: «я просил увеличить всё вдвое»): плита с кронштейном, рычаг, ручка, подвеска; PfLift.</summary>
        static GameObject LiftCarPf() => Prefab("Lift_Car", () =>
        {
            var plat = new GameObject();
            plat.AddComponent<Rigidbody>().isKinematic = true;
            var lift = plat.AddComponent<PfLift>(); lift.speed = 0.66f;
            plat.AddComponent<BoxCollider>().size = new Vector3(LiftW, LiftT, LiftW);
            var bc = plat.AddComponent<BoxCollider>(); bc.center = new Vector3(LeverPivot.x, 0f, LeverPivot.z); bc.size = new Vector3(0.12f * LiftK, LiftT, 0.12f * LiftK);
            var pm = Part("Lift_Platform.fbx", "модель", plat.transform);
            pm.transform.localPosition = Vector3.zero; pm.transform.localRotation = Quaternion.identity; pm.transform.localScale = new Vector3(LiftK, 1f, LiftK);
            if (Center(pm).x < 0f) pm.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);      // кронштейн — справа-спереди
            var vis = new GameObject("рычаг").transform; vis.SetParent(plat.transform, false); vis.localPosition = LeverPivot;
            var lm = Part("Lift_Lever.fbx", "модель", vis); lm.transform.localPosition = Vector3.zero; lm.transform.localRotation = Quaternion.identity;
            var hd = new GameObject("ручка"); hd.transform.SetParent(plat.transform, false); hd.transform.localPosition = LeverPivot + new Vector3(0f, 0.19f, 0f);
            var hb = hd.AddComponent<BoxCollider>(); hb.size = new Vector3(0.12f, 0.1f, 0.14f);
            lift.handle = hb; lift.leverVisual = vis;
            Hanger(plat.transform, LiftW, 0.5f * LiftK);
            return plat;
        });
        static GameObject CarBody(float len, float wid)
        {
            var holder = new GameObject();
            holder.AddComponent<Rigidbody>().isKinematic = true;
            var mv = holder.AddComponent<PfMover>(); mv.travel = 0f; mv.spin = 0f;
            holder.AddComponent<BoxCollider>().size = new Vector3(len, 0.04f, wid);
            var m = Part("Metal_Plate.fbx", "плита", holder.transform);
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = new Vector3(len, 1f, wid);
            return holder;
        }
        /// <summary>Вагонетка фуникулёра 0.5 × 0.45 м с подвеской; PfMover.</summary>
        static GameObject CarPf() => Prefab("Funi_Car", () => { var g = CarBody(PieceL, PieceW); Hanger(g.transform, PieceW, PieceL); return g; });
        /// <summary>Вертушка 1.0 × 0.36 м; PfMover (spin).</summary>
        static GameObject SpinnerPf() => Prefab("Funi_Spinner", () => CarBody(SpinL, SpinW));       // автор 06.12: «круг НЕ НАДО — вернуть площадку»
        /// <summary>Неподвижный металлический мостик 0.6 × 1 м; длина — растяжение экземпляра по Z.</summary>
        static GameObject BridgePf() => Prefab("Funi_Bridge", () =>
        {
            var br = new GameObject();
            br.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.04f, 1f);
            var bm = Part("Metal_Plate.fbx", "плита", br.transform); bm.transform.localPosition = Vector3.zero; bm.transform.localRotation = Quaternion.identity; bm.transform.localScale = new Vector3(0.6f, 1f, 1f);
            return AllStatic(br);
        });
        /// <summary>Столб 1 м (ноль — верх); высота — растяжение экземпляра по Y.</summary>
        static GameObject PostPf() => Prefab("Funi_Post", () =>
        {
            var root = new GameObject();
            var p = Part("Funi_Pole.fbx", "столб", root.transform); p.transform.localPosition = Vector3.zero; p.transform.localRotation = Quaternion.identity;
            return AllStatic(root);
        });
        /// <summary>Опора троса: ноль — оголовок столба, плечо с седлом — вдоль +Z; высота столба — растяжение дочернего «столб» по Y.</summary>
        static GameObject PylonPf() => Prefab("Funi_Pylon", () =>
        {
            var root = new GameObject();
            var p = Part("Funi_Pole.fbx", "столб", root.transform); p.transform.localPosition = Vector3.zero; p.transform.localRotation = Quaternion.identity;
            var arm = Part("Funi_Arm.fbx", "кронштейн", root.transform); arm.transform.localPosition = Vector3.zero; arm.transform.localRotation = Quaternion.identity;
            if (Center(arm).z < 0f) arm.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return AllStatic(root);
        });
        /// <summary>Трос: LineRenderer с витой текстурой; точки — у экземпляра.</summary>
        static GameObject CablePf() => Prefab("Funi_Cable", () =>
        {
            var go = new GameObject();
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.widthMultiplier = 0.035f; lr.numCapVertices = 2; lr.numCornerVertices = 2; lr.textureMode = LineTextureMode.Tile;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            string tp = FuniDir + "T_Cable.asset", mp = $"{MatDir}/Трос.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            if (!tex)
            {   // витой стальной трос: косые пряди, блик по середине
                const int W = 32, H = 16; tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "T_Cable", wrapMode = TextureWrapMode.Repeat };
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float strand = Mathf.Repeat((x + y * 1.5f) / 8f, 1f), edge = Mathf.Abs(y - (H - 1) * 0.5f) / (H * 0.5f);
                        float v = Mathf.Lerp(0.62f, 0.22f, Mathf.SmoothStep(0.55f, 0.95f, strand)) * Mathf.Lerp(1.15f, 0.55f, edge * edge);
                        tex.SetPixel(x, y, new Color(v, v * 1.02f, v * 1.08f, 1f));
                    }
                tex.Apply(); AssetDatabase.CreateAsset(tex, tp);
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!m) { m = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(m, mp); }
            m.SetColor("_UnlitColor", Color.white); m.SetTexture("_UnlitColorMap", tex); m.SetTextureScale("_UnlitColorMap", new Vector2(2.5f, 1f)); m.mainTexture = tex;
            EditorUtility.SetDirty(m);
            lr.sharedMaterial = m;
            return go;
        });
        /// <summary>Флажок-сейв: шест — кирка из набора QProps, воткнутая в снег, вымпел — ткань `Banner_2_Cloth` у головки (ep10; раньше цилиндр и куб).
        /// Цвета «не взят / был / горит» — копии материала ткани с оттенком (PfCheckpoint меняет слот ткани).</summary>
        static GameObject FlagPf() => Prefab("Flag_Save", () =>
        {
            var root = new GameObject();
            root.AddComponent<SphereCollider>().center = Vector3.up * 0.2f;
            root.AddComponent<PfCheckpoint>();
            FlagLook(root);
            return root;
        });

        const string FlagDir = "Assets/Kits/QProps/Models/";
        public static float PoleScale = 0.4f, PickSink = 0.04f, BannerScale = 0.22f, BannerDrop = 0.03f;
        
        static Material FlagCloth(string name, Color tint, float glow)
        {
            string path = $"{Dir}/Materials/{name}.mat";
            var have = AssetDatabase.LoadAssetAtPath<Material>(path); if (have) return have;
            var src = AssetDatabase.LoadAllAssetsAtPath(FlagDir + "Banner_2_Cloth.fbx"); Material baseMat = null;
            foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(FlagDir + "Banner_2_Cloth.fbx").GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials) if (m && m.name == "MI_Banner") baseMat = m;
            if (!baseMat) baseMat = AssetDatabase.FindAssets("MI_Banner t:Material").Length > 0 ? AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("MI_Banner t:Material")[0])) : null;
            Material m2 = baseMat ? new Material(baseMat) : Fortress.Rendering.FortRender.NewLit(tint, 0.2f, name);
            m2.name = name; Fortress.Rendering.FortRender.SetBaseMap(m2, null); Fortress.Rendering.FortRender.SetColor(m2, tint);   // ткань однотонная: издалека читается цвет, не рисунок
            m2.SetFloat("_DoubleSidedEnable", 1f);                      // вымпел виден с обеих сторон
            if (glow > 0f) m2.SetColor("_EmissiveColor", tint * glow); else m2.SetColor("_EmissiveColor", Color.black);   // текстура ткани тёмная: состояние читается свечением
            Fortress.Rendering.FortRender.Validate(m2);
            AssetDatabase.CreateAsset(m2, path); return m2;
        }

        /// <summary>Одеть флажок: убрать примитивы и прежние модели, поставить кирку и вымпел, подключить PfCheckpoint. Годится и для готового префаба.</summary>
        public static void FlagLook(GameObject root)
        {
            var kill = new System.Collections.Generic.List<GameObject>();
            foreach (Transform t in root.transform) if (t.name == "древко" || t.name == "полотнище" || t.name == "Флаг: шест" || t.name == "Флаг: вымпел" || t.name == "Флаг: баннер") kill.Add(t.gameObject);
            foreach (var k in kill) Object.DestroyImmediate(k);
            var cp = root.GetComponent<PfCheckpoint>();
            GameObject Model(string fbx, string name)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(FlagDir + fbx); if (!pf) return null;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); g.name = name; g.transform.SetParent(root.transform, false);
                foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                return g;
            }
            // Флажок — готовый баннер на деревянном столбе из набора (`Banner_2.fbx`: столб с отводом, планка, полотнище — материал MI_Banner).
            // Отдельного шеста и флага в наборах нет; полотнище перекрашивается по состоянию (PfCheckpoint.postSlot).
            var ban = Model("Banner_2.fbx", "Флаг: баннер");
            if (ban)
            {
                ban.transform.localScale *= PoleScale;
                var mr = ban.GetComponentInChildren<MeshRenderer>(); var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
                // низ ДЕРЕВА (подматериал 0 — столб) на PickSink в землю; кончик полотнища ниже столба уйдёт в снег
                float woodMin = float.MaxValue; var vs = mesh.vertices;
                foreach (int idx in mesh.GetIndices(0)) woodMin = Mathf.Min(woodMin, mr.transform.TransformPoint(vs[idx]).y);
                ban.transform.position += Vector3.up * (-woodMin - PickSink);
                var rs0 = ban.GetComponentsInChildren<Renderer>(); var bb = rs0[0].bounds; foreach (var r in rs0) bb.Encapsulate(r.bounds);
                ban.transform.position += new Vector3(-bb.center.x, 0f, -bb.center.z);
            }
            if (cp && ban)
            {
                var r = ban.GetComponentInChildren<Renderer>(); cp.post = r;
                int slot = 0; var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.Contains("Banner")) slot = i;
                cp.postSlot = slot;
                cp.idle = FlagCloth("Флаг не взят", new Color(1f, 0.3f, 0.05f), 300f);
                cp.visited = FlagCloth("Флаг был", new Color(0.45f, 0.47f, 0.5f), 0f);
                cp.active = FlagCloth("Флаг горит", new Color(0.3f, 1f, 0.4f), 300f);
                var ms2 = r.sharedMaterials; ms2[slot] = cp.idle; r.sharedMaterials = ms2;
            }
        }

        [MenuItem("Fortress/Mountain/Dress Flag Prefab (кирка и вымпел)")]
        public static void DressFlagPrefab()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Mountain] выйди из Play"); return; }
            string path = $"{PrefabDir}/Flag_Save.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try { FlagLook(root); PrefabUtility.SaveAsPrefabAsset(root, path); } finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets(); Debug.Log("[Mountain] флажок одет: " + path);
        }

        static void Flag(string title, Vector3 at, float yaw, Transform parent) => FlagAt(title, at + Vector3.left * 0.4f, at, yaw, parent);
        static void FlagAt(string title, Vector3 pos, Vector3 spawn, float yaw, Transform parent)
        {
            var root = Spawn(FlagPf(), "Флажок: " + title, parent); root.transform.position = pos;
            var cp = root.GetComponent<PfCheckpoint>(); cp.title = title; cp.spawn = spawn; cp.yaw = yaw;
        }

        /// <summary>Флажок-сейв на уступе у альпиниста (автор 06.12: «на спине альпинист — нажал R и оказался далеко… сюда сохранение
        /// поставить, и потом сохранения в обратку работают»). Возврат — на ровное место на уступе в ~1 м от альпиниста, со стороны
        /// зоны, лицом к нему; флажок — рядом. Спуск вниз: тропа, зона и подъёмник уже имеют свои отметки, они берутся в обратном порядке.</summary>
        [MenuItem("Fortress/Mountain/Place Ledge Flag (сейв у альпиниста)")]
        public static void LedgeFlagMenu() { Debug.Log(LedgeFlag()); }
        public static string LedgeFlag()
        {
            var terrain = Terrain.activeTerrain; var marks = GameObject.Find("Гора: флажки"); var zone = GameObject.Find(ZoneRoot);
            var cl = GameObject.Find(LedgeRoot)?.transform.Find(ClimberName); var end = zone ? zone.transform.Find("конечный настил") : null;
            if (!terrain || !marks || !cl || !end) return "[Mountain] нет уступа, альпиниста, конечного настила или группы флажков";
            var staleFlag = marks.transform.Find("Флажок: Уступ альпиниста"); if (staleFlag) Object.DestroyImmediate(staleFlag.gameObject);    // иначе его же коллайдер «поднимал» землю
            Vector3 cpos = cl.position; Vector3 toDeck = end.position - cpos; toDeck.y = 0f; toDeck.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toDeck);
            float Ground(Vector3 q)
            {
                float best = terrain.SampleHeight(q) + terrain.transform.position.y;
                foreach (var h in Physics.RaycastAll(new Vector3(q.x, cpos.y + 3f, q.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(cl)) best = Mathf.Max(best, h.point.y);
                return best;
            }
            Vector3 spawn = cpos + toDeck * 0.6f; spawn.y = Ground(spawn);
            Vector3 pos = spawn + side * 0.5f; pos.y = Ground(pos);
            float yaw = Mathf.Atan2(-toDeck.x, -toDeck.z) * Mathf.Rad2Deg;
            const string title = "Уступ альпиниста";
            FlagAt(title, pos, spawn, yaw, marks.transform);
            EditorSceneManager.MarkSceneDirty(marks.scene);
            return $"[Mountain] флажок «{title}»: стоит {pos:F2}, возврат {spawn:F2} лицом к альпинисту (курс {yaw:F0}°), от альпиниста {(spawn - cpos).magnitude:F2} м (крюк берёт в 0.75 м), ровность: перепад высот флажок-возврат {pos.y - spawn.y:+0.00;-0.00} м";
        }

        /// <summary>Флажок-сейв у начала тропы из досок (автор 06.12, снимок нижнего конца тропы: «сюда тоже сохранение поставить»).
        /// Возврат — на первый щит тропы лицом вдоль неё; флажок — рядом, со стороны склона (не у обрыва).</summary>
        [MenuItem("Fortress/Mountain/Place Trail Flag (сейв у начала тропы)")]
        public static void TrailFlagMenu() { Debug.Log(TrailFlag()); }
        public static string TrailFlag()
        {
            var terrain = Terrain.activeTerrain; var planks = GameObject.Find(PlanksRoot); var marks = GameObject.Find("Гора: флажки");
            if (!terrain || !planks || !marks) return "[Mountain] нет тропы или группы флажков";
            Transform first = null; foreach (Transform c in planks.transform) if (c.Find("щит")) { first = c; break; }
            if (!first) return "[Mountain] у тропы нет секций";
            var rail = first.Find("перила"); float cliff = rail ? Mathf.Sign(rail.localPosition.x) : 1f;
            Vector3 spawn = first.position + first.up * (PlankT * 0.5f);
            Vector3 pos = first.position - first.right * (cliff * (PlankW * 0.5f + 0.12f)); pos.y = terrain.SampleHeight(pos) + terrain.transform.position.y;
            const string title = "Начало тропы";
            var have = marks.transform.Find("Флажок: " + title); if (have) Object.DestroyImmediate(have.gameObject);
            FlagAt(title, pos, spawn, first.eulerAngles.y, marks.transform);
            EditorSceneManager.MarkSceneDirty(marks.scene);
            return $"[Mountain] флажок «{title}»: стоит {pos:F2} (от оси тропы {PlankW * 0.5f + 0.12f:F2} м, со стороны склона), возврат на первый щит {spawn:F2}, курс {first.eulerAngles.y:F0}°; до центра щита {(pos - spawn).magnitude:F2} м при радиусе отметки 0.6 м";
        }

        /// <summary>Флажки, собранные поштучно, заменить экземплярами префаба на тех же местах с теми же названием, точкой возврата и курсом.</summary>
        public static string ConvertFlags()
        {
            var marks = GameObject.Find("Гора: флажки"); if (!marks) return "флажков нет";
            var list = new System.Collections.Generic.List<(string title, Vector3 pos, Vector3 spawn, float yaw)>();
            var olds = new System.Collections.Generic.List<GameObject>();
            foreach (Transform c in marks.transform)
            {
                var cp = c.GetComponent<PfCheckpoint>(); if (!cp || PrefabUtility.IsOutermostPrefabInstanceRoot(c.gameObject)) continue;
                list.Add((cp.title, c.position, cp.spawn, cp.yaw)); olds.Add(c.gameObject);
            }
            foreach (var o in olds) Object.DestroyImmediate(o);
            foreach (var f in list) FlagAt(f.title, f.pos, f.spawn, f.yaw, marks.transform);
            EditorSceneManager.MarkSceneDirty(marks.scene);
            return $"флажков заменено префабом: {list.Count}";
        }

        // КАМНИ-ЗАЦЕПЫ на первом крутом участке прямой к вершине (автор 2026-12-03: «по такому склону уже интересно —
        // накинуть сверху вспомогательные: камни для зацепиться»). Модель — готовый камень из набора (Kits/Prefabs/Extra/Stone*),
        // зацеп для руки — маркер ProtoNub с коробкой-коллайдером без картинки (как камни склона уровня 01).
        public const string RocksRoot = "Гора: камни-зацепы";
        const float RocksZ0 = 11f, RocksZ1 = 25f, RocksStep = 0.22f, RocksStepLow = 0.17f, RocksMinSteep = 20f;   // верхний шаг 0.3 давал дыры: на склоне 37° следующий камень в 0.61 м от плеча (рука 0.62)
        static readonly string[] StonePrefabs = { "Assets/Kits/Prefabs/Extra/Stone1.prefab", "Assets/Kits/Prefabs/Extra/Stone2.prefab", "Assets/Kits/Prefabs/Extra/Stone3.prefab" };

        [MenuItem("Fortress/Mountain/Scatter Grab Rocks (первый склон)")]
        public static void ScatterRocksMenu() { Debug.Log(ScatterRocks()); }

        // ПРЕФАБЫ КАМНЯ-ЗАЦЕПА: Assets/Location/Mountain/Prefabs/GrabRock_Stone1…3.prefab. Внутри: «зацеп» (коробка-коллайдер +
        // ProtoNub, верх на 5 см над поверхностью) и модель камня из набора (со своими LOD, без коллайдеров), утопленная на 3 см.
        // Модель приведена к RockBase по наибольшему размеру; размер конкретного камня — масштаб экземпляра.
        // Оптимизация: всё статичное (батчинг), тени только от ближнего LOD не трогаю, материалы камня — с GPU-инстансингом.
        public const string PrefabDir = Dir + "/Prefabs";
        const float RockBase = 0.24f;

        // ---------- ep10: коричневые камни-зацепы (только материал: форма, размер и коллайдеры те же) ----------
        const string RockMatPath = Dir + "/Materials/Зацеп камень.mat", RockBrownTex = Dir + "/Models/T_GrabRock_Brown.png", StoneMatPath = "Assets/Kits/Materials/EX_Stone.mat";

        static Material RockMat()
        {
            var have = AssetDatabase.LoadAssetAtPath<Material>(RockMatPath); if (have) return have;
            var src = AssetDatabase.LoadAssetAtPath<Material>(StoneMatPath); var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RockBrownTex);
            if (!src || !tex) return null;
            var m = new Material(src); m.name = "Зацеп камень";
            Fortress.Rendering.FortRender.SetBaseMap(m, tex); m.enableInstancing = true;
            Fortress.Rendering.FortRender.Validate(m);
            AssetDatabase.CreateAsset(m, RockMatPath); return m;
        }

        /// <summary>Всем рендерерам модели камня — коричневый материал (EX_Stone общий для набора — не трогается).</summary>
        static void PaintRock(GameObject vis)
        {
            var m = RockMat(); if (!m) { Debug.LogWarning("[Mountain] нет материала камня"); return; }
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true)) { var ms = new Material[Mathf.Max(1, r.sharedMaterials.Length)]; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; }
        }

        [MenuItem("Fortress/Mountain/Recolor Grab Rocks (коричневые)")]
        public static void RecolorRocksMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Mountain] выйди из Play"); return; }
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("GrabRock_ t:Prefab", new[] { PrefabDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g); var root = PrefabUtility.LoadPrefabContents(path);
                try { foreach (Transform c in root.transform) if (c.name != "зацеп") PaintRock(c.gameObject); PrefabUtility.SaveAsPrefabAsset(root, path); n++; } finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets(); Debug.Log("[Mountain] коричневый материал: префабов камней " + n);
        }

        static GameObject RockPrefab(int kind)
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder(Dir, "Prefabs");
            string name = "GrabRock_" + System.IO.Path.GetFileNameWithoutExtension(StonePrefabs[kind]), path = $"{PrefabDir}/{name}.prefab";
            var have = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (have) return have;
            var stone = AssetDatabase.LoadAssetAtPath<GameObject>(StonePrefabs[kind]); if (!stone) return null;
            var tmp = new GameObject(name);
            var nub = new GameObject("зацеп"); nub.transform.SetParent(tmp.transform, false);
            nub.transform.localPosition = new Vector3(0f, 0.025f, 0f); nub.transform.localScale = new Vector3(0.16f, 0.05f, 0.07f);
            nub.AddComponent<BoxCollider>(); nub.AddComponent<Fortress.Hero.Proto.ProtoNub>();
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(stone, tmp.transform);
            foreach (var c in vis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.Euler(0f, 40f * kind, 0f);
            var rs = vis.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                vis.transform.localScale *= RockBase / Mathf.Max(b.size.x, b.size.y, b.size.z);
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                vis.transform.position += new Vector3(0f, -0.03f, 0f) - b.center;
                foreach (var r in rs) foreach (var m in r.sharedMaterials) if (m && !m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); }
                PaintRock(vis);
            }
            foreach (var t in tmp.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            var saved = PrefabUtility.SaveAsPrefabAsset(tmp, path);
            Object.DestroyImmediate(tmp);
            return saved;
        }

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
                    // камень — ПРЕФАБ (автор 2026-12-05: «ты чего префаб не сделал?»): один из трёх GrabRock_*, в сцене — только
                    // место, поворот по склону и общий размер. Порядок случайных чисел прежний — камни встают на те же места.
                    int kind = rnd.Next(StonePrefabs.Length); R(); float size = (0.2f + 0.08f * R()) / RockBase;
                    var pf = RockPrefab(kind); if (!pf) return "[Mountain] не собрался префаб камня " + kind;
                    var rock = ((GameObject)PrefabUtility.InstantiatePrefab(pf, root)).transform;
                    rock.name = $"камень-зацеп {n + 1}";
                    rock.SetPositionAndRotation(p, Quaternion.LookRotation(upSlope, nrm));
                    rock.localScale = Vector3.one * size;
                    n++;
                }
            }
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] камней-зацепов: {n} (z {RocksZ0}…{RocksZ1} м от старта, где склон круче {RocksMinSteep}°)";
        }

        // ТРОПА ИЗ ДОСОК (автор 2026-12-03: «подвесная дорога — конечно, тропинки, доски»). Первая тропа: от верха поля камней
        // наискось по крутому склону, набор высоты PlankGrade. Настил — готовая модель деревянного пола из набора, ужатая
        // до щита 0.6 × 0.5 м; внутренний край уходит в склон, внешний висит над обрывом. Опор и канатов пока нет.
        public const string PlanksRoot = "Гора: тропа из досок", PlankSupportsRoot = "Гора: опоры тропы";
        const string PlankPrefab = "Assets/Kits/Prefabs/Village/Floor_WoodDark.prefab";
        const float PlankW = 0.6f, PlankL = 0.5f, PlankT = 0.04f, PlankGrade = 12f, PlankOut = 0.15f, RailH = 0.26f, RailX = 0.275f;
        const int PlankCount = 16, RampCount = 0;     // настил-заезд не подошёл: земля у торца выше тропы, под щитами снова пустота — см. SculptTrailHead
        static readonly Vector2 PlankStart = new Vector2(0f, 25.3f);

        [MenuItem("Fortress/Mountain/Lay Plank Walkway (первая тропа)")]
        public static void LayPlanksMenu() { Debug.Log(LayPlanks()); }
        [MenuItem("Fortress/Mountain/Lay Plank Walkway ЗАНОВО по рельефу (сдвинет тропу!)")]
        public static void LayPlanksAnewMenu() { Debug.Log(LayPlanks(true)); }

        /// <summary>Секции уже стоящей тропы пересобрать из префаба НА ТЕХ ЖЕ МЕСТАХ (место, поворот, длина щита — прежние).
        /// Тропу нельзя пересчитывать от рельефа всякий раз: рельеф под её началом подсыпан под саму тропу, и пересчёт
        /// поднимает её (замер: +0.17 м, стык с подъёмником расходится).</summary>
        static string RelaySections(Transform root)
        {
            // Только секции (то, в чём есть «щит»): всё остальное в корне тропы положил автор — не трогаем. Перила, которые автор
            // снял с секции, после пересборки снова снимаются.
            var keep = new System.Collections.Generic.List<(string name, Vector3 pos, Quaternion rot, float len, int index, bool rail)>();
            foreach (Transform sec in root) { var sh = sec.Find("щит"); if (sh) keep.Add((sec.name, sec.position, sec.rotation, sh.localScale.z, sec.GetSiblingIndex(), sec.Find("перила") != null)); }
            for (int k = root.childCount - 1; k >= 0; k--) if (root.GetChild(k).Find("щит")) Object.DestroyImmediate(root.GetChild(k).gameObject);
            foreach (var s in keep)
            {
                var sec = Spawn(SectionPf(), s.name, root).transform; sec.SetSiblingIndex(s.index); sec.SetPositionAndRotation(s.pos, s.rot);
                sec.Find("щит").localScale = new Vector3(1f, 1f, s.len);
                if (!s.rail) { var r = sec.Find("перила"); if (r) { try { Object.DestroyImmediate(r.gameObject); } catch { r.gameObject.SetActive(false); } } }
            }
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] тропа пересобрана на месте: {keep.Count} секций; " + RefitSupports();
        }

        public static string LayPlanks(bool anew = false)
        {
            { var have = GameObject.Find(PlanksRoot); if (have && have.transform.childCount > 0 && !anew) return RelaySections(have.transform); }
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
                // секция — одна группа в иерархии: щит и его опоры внутри (автор 2026-12-05: «в иерархии объединим нормально, чтоб я мог
                // удобно переместить»). Двигается секция — едет всё вместе; опоры под новое место подгоняет RefitSupports.
                // Секция — ПРЕФАБ Plank_Section (автор: «да теперь их в префаб»): щит, стойка и подкос внутри.
                var sec = Spawn(SectionPf(), $"секция тропы {i + 1}", root).transform;
                sec.SetPositionAndRotation(ctr, Quaternion.LookRotation(fwd, up));
                var p = sec.Find("щит").gameObject;
                p.transform.localScale = new Vector3(1f, 1f, ((b - a).magnitude + 0.04f) / PlankL);   // щит 0.5 м → длина пролёта с нахлёстом
            }
            // ЗАЕЗД (запись автора 2026-12-05 13:50: по камням поднялся за 1:20, потом 2.5 минуты не мог забраться на тропу — торец
            // висел в 0.25–0.5 м над землёй, вход на тропу был только «в прыжке»). От земли у верхних камней к торцу тропы — пологий
            // настил из RampCount щитов; стоят первыми в корне (последний ребёнок корня — по-прежнему последняя секция тропы).
            {
                Vector3 endP = pts[0] + outs[0].normalized * PlankOut + Vector3.up * 0.03f;            // центр торца (как у щитов)
                Vector3 back = pts[0] - pts[1]; back.y = 0f; back.Normalize();
                Vector3 foot = endP + back * (RampCount * PlankL); foot.y = td.GetInterpolatedHeight((foot.x - org.x) / td.size.x, (foot.z - org.z) / td.size.z) + org.y + 0.035f;
                for (int k = 0; k < RampCount; k++)
                {
                    Vector3 a = Vector3.Lerp(foot, endP, k / (float)RampCount), b = Vector3.Lerp(foot, endP, (k + 1) / (float)RampCount), fwd = (b - a).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized, up = Vector3.Cross(fwd, side);
                    var sec = Spawn(SectionPf(), $"заезд на тропу {k + 1}", root).transform; sec.SetSiblingIndex(k);
                    sec.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(fwd, up));
                    sec.Find("щит").localScale = new Vector3(1f, 1f, ((b - a).magnitude + 0.04f) / PlankL);
                }
            }            var oldS = GameObject.Find(PlankSupportsRoot); if (oldS) Object.DestroyImmediate(oldS);     // прежний общий корень опор
            string sup = RefitSupports();
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] {sup}. Тропа из досок: {PlankCount} секций, от {pts[0]:F1} до {pts[PlankCount]:F1}, набор высоты {pts[PlankCount].y - pts[0].y:F2} м";
        }

        [MenuItem("Fortress/Mountain/Sculpt Trail Head (подсыпать начало тропы)")]
        public static void SculptTrailHeadMenu() { Debug.Log(SculptTrailHead()); }

        /// <summary>НАЧАЛО ТРОПЫ ЛЕЖИТ НА ЗЕМЛЕ (запись автора 2026-12-05 13:50: 2.5 минуты не мог забраться на тропу — доски первых секций
        /// висели в 0.25–0.53 м над землёй, торец — в воздухе). Под первыми HeadLen метрами тропы рельеф подсыпается до низа досок,
        /// с ВЕРХНЕЙ стороны тропы — полка HeadShelf вровень с досками (вход на тропу: от верхних камней чуть выше по склону и на доски
        /// без ступеньки); с нижней — короткая крутая подсыпка (пологий откос снизу не сходится со склоном: склон круче откоса).
        /// Только насыпь: выше досок рельеф не трогается. Дальше по тропе подсыпка плавно сходит на нет (там тропа висит на опорах).
        /// Повторный запуск ничего не меняет.</summary>
        const float HeadLen = 1.4f, HeadFade = 0.9f, HeadSkirt = 0.42f, HeadShelf = 0.5f, HeadDrop = 1.7f;     // сверху: полка 0.5 м и откос ≈ 23°; снизу: ≈ 60°
        public static string SculptTrailHead()
        {
            var terrain = Terrain.activeTerrain; var root = GameObject.Find(PlanksRoot); if (!terrain || !root) return "[Mountain] нет террейна или тропы";
            var td = terrain.terrainData; Vector3 org = terrain.transform.position;
            // ось настила: начала и концы первых секций
            var line = new System.Collections.Generic.List<Vector3>(); float total = 0f;
            for (int i = 0; i < root.transform.childCount && total < HeadLen + HeadFade + 0.5f; i++)
            {
                Transform sec = root.transform.GetChild(i), sh = sec.Find("щит"); if (!sh) continue;
                float half = PlankL * 0.5f * sh.localScale.z;
                if (line.Count == 0) line.Add(sec.position - sec.forward * half);
                line.Add(sec.position + sec.forward * half); total += 2f * half;
            }
            if (line.Count < 2) return "[Mountain] в тропе нет секций";
            Vector3 lo = line[0], hi = line[0]; foreach (var q in line) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
            float pad = 3f; int res = td.heightmapResolution; float step = td.size.x / (res - 1);
            int i0 = Mathf.Clamp(Mathf.FloorToInt((lo.x - pad - org.x) / step), 0, res - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((hi.x + pad - org.x) / step), 0, res - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((lo.z - pad - org.z) / step), 0, res - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((hi.z + pad - org.z) / step), 0, res - 1);
            var hs = td.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); float filled = 0f, area = 0f;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    Vector3 w = new Vector3(org.x + i * step, 0f, org.z + j * step);
                    // ближайшая точка оси настила (в плане), её высота и путь вдоль тропы до неё; до начала тропы — её продолжение назад
                    float best = float.MaxValue, yAt = 0f, sAt = 0f, run = 0f, sideSign = 0f;
                    for (int k = 0; k + 1 < line.Count; k++)
                    {
                        Vector3 a = line[k], b = line[k + 1]; Vector2 ab = new Vector2(b.x - a.x, b.z - a.z), aw = new Vector2(w.x - a.x, w.z - a.z);
                        float u = Vector2.Dot(aw, ab) / ab.sqrMagnitude; float uc = Mathf.Clamp01(u);
                        float d = (aw - ab * uc).magnitude;
                        if (d < best)
                        {
                            best = d; yAt = Mathf.Lerp(a.y, b.y, uc); sAt = run + ab.magnitude * uc;
                            // с какой стороны от оси точка: + — выше по склону (к вершине), − — ниже
                            Vector2 toPeak = new Vector2(OldPeakW.x - (a.x + ab.x * uc), OldPeakW.y - (a.z + ab.y * uc)); sideSign = Vector2.Dot(aw - ab * uc, toPeak) >= 0f ? 1f : -1f;
                        }
                        run += ab.magnitude;
                    }
                    float fade = 1f - Ramp(HeadLen, HeadLen + HeadFade, sAt); if (fade <= 0f) continue;
                    float outside = Mathf.Max(0f, best - PlankW * 0.5f), target;
                    if (outside <= 0f) target = yAt + 0.02f - PlankT - 0.01f;                                  // под настилом — до низа досок
                    else if (sideSign > 0f) target = yAt + 0.02f - 0.01f - HeadSkirt * Mathf.Max(0f, outside - HeadShelf);   // сверху по склону — полка вровень с досками
                    else target = yAt + 0.02f - PlankT - 0.01f - HeadDrop * outside;                          // снизу — короткая крутая подсыпка, без откоса-заезда
                    target -= org.y;
                    float h = hs[j - j0, i - i0] * td.size.y; if (target <= h) continue;
                    float nh = Mathf.Lerp(h, target, fade);
                    filled = Mathf.Max(filled, nh - h); area += step * step; hs[j - j0, i - i0] = nh / td.size.y;
                }
            if (filled > 1.0f) return $"[Mountain] подсыпка ОТМЕНЕНА: расчёт дал насыпь {filled:F2} м — это ошибка, рельеф не тронут";
            if (area <= 0f) return "[Mountain] начало тропы уже лежит на земле — подсыпать нечего";
            Undo.RegisterCompleteObjectUndo(td, "Sculpt Trail Head");
            td.SetHeights(i0, j0, hs);
            EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            return $"[Mountain] начало тропы подсыпано: первые {HeadLen} м лежат на земле, насыпь до {filled:F2} м на {area:F1} м², откос {Mathf.Atan(HeadSkirt) * Mathf.Rad2Deg:F0}°; " + RefitSupports();
        }

        [MenuItem("Fortress/Mountain/Refit Trail Supports (подогнать опоры под секции)")]
        public static void RefitSupportsMenu() { Debug.Log(RefitSupports()); }

        /// <summary>ОПОРЫ тропы (автор 2026-12-05: «тут подпорки»): у каждой секции, под началом её щита у внешнего (нижнего по склону)
        /// края — стойка до склона (если не выше 2.5 м) и подкос вниз-внутрь к склону; у последней секции — ещё и под концом.
        /// Считается от того, где секция стоит СЕЙЧАС: передвинул секции руками — запусти ещё раз, опоры встанут заново.</summary>
        public static string RefitSupports()
        {
            var terrain = Terrain.activeTerrain; var root = GameObject.Find(PlanksRoot);
            if (!terrain || !root) return "нет террейна или тропы";
            var td = terrain.terrainData; Vector3 org = terrain.transform.position; int posts = 0, braces = 0, n = root.transform.childCount;
            float Ground(Vector3 q) => terrain.SampleHeight(q) + org.y;
            for (int i = 0; i < n; i++)
            {
                Transform sec = root.transform.GetChild(i), shield = sec.Find("щит"); if (!shield) continue;
                Transform post = sec.Find("стойка"), brace = sec.Find("подкос"), rail = sec.Find("перила");
                // добавленное сверх префаба (опоры конца тропы) — убрать, поставится заново
                for (int k = sec.childCount - 1; k >= 0; k--) { var c = sec.GetChild(k); if (c != shield && c != post && c != brace && c != rail) Object.DestroyImmediate(c.gameObject); }
                float half = PlankL * 0.5f * shield.localScale.z;
                Vector3 nrm = td.GetInterpolatedNormal((sec.position.x - org.x) / td.size.x, (sec.position.z - org.z) / td.size.z);
                // «вниз по склону» — от вершины (не по местной нормали: у подсыпанного начала тропы она смотрит куда попало)
                Vector3 down = new Vector3(sec.position.x - OldPeakW.x, 0f, sec.position.z - OldPeakW.y).normalized, side = sec.right; side.y = 0f; side.Normalize();
                if (Vector3.Dot(side, down) < 0f) side = -side;                                  // внешний край — тот, что ниже по склону
                if (rail) rail.localPosition = new Vector3(Vector3.Dot(side, sec.right) >= 0f ? RailX : -RailX, 0f, 0f);   // перила — со стороны обрыва
                // брус из префаба секции ставится на место; не нужен — выключается; сверх префаба — добавляется
                void Stick(Transform tr, string nm, bool need, Vector3 top, Vector3 dir, float length)
                {
                    if (!need) { if (tr) tr.gameObject.SetActive(false); return; }
                    if (!tr) tr = Spawn(WoodPostPf(), nm, sec).transform;
                    tr.gameObject.SetActive(true);
                    tr.SetPositionAndRotation(top, Quaternion.FromToRotation(Vector3.down, dir)); tr.localScale = new Vector3(1f, length, 1f);
                }
                void Bent(string tag, Vector3 at, Transform p, Transform b)
                {
                    Vector3 o = at + side * (PlankW * 0.5f - 0.1f) + Vector3.down * 0.07f;      // под внешней лагой
                    float drop = o.y - Ground(o); bool needPost = drop > 0.05f && drop < 2.5f;
                    Stick(p, "стойка" + tag, needPost, o, Vector3.down, drop + 0.3f); if (needPost) posts++;
                    Vector3 dir = (-side + Vector3.down).normalized; float len = 0.05f;
                    for (; len < 3f; len += 0.03f) { Vector3 q = o + dir * len; if (q.y <= Ground(q)) break; }
                    bool needBrace = len > 0.2f && len < 3f;
                    Stick(b, "подкос" + tag, needBrace, o, dir, len + 0.15f); if (needBrace) braces++;
                }
                Bent("", sec.position - sec.forward * half, post, brace);
                if (i == n - 1) Bent(" (конец)", sec.position + sec.forward * half, null, null);
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
            return $"опоры тропы: стоек {posts}, подкосов {braces}, по секциям";
        }

        // УСТУП АЛЬПИНИСТА (автор 2026-12-05: конечный настил зоны «не прилегает к горе — давай сделаем прямо на ней такой склон
        // естественный, и на него положим человека»; «хватит обычной плоской возвышенности, по которой можно свободно ходить»).
        // В конце зоны из горы выступает ровный уступ: рельеф под ним насыпан, сзади — подрезан в склон (ниша). Конечный
        // настил ложится краем на уступ, столб из-под него убирается. Делается один раз (метка — пустой объект уступа).
        public const string LedgeRoot = "Гора: уступ альпиниста", ClimberName = "Альпинист";
        const string ClimberPrefab = "Assets/Characters/Assembled/Ranger_Male.prefab", ClimberPose = "Assets/Characters/Mixamo/Anim/Sleep_Laying.fbx";
        const float LedgeAlong = 1.7f, LedgeDeep = 1.9f, LedgeEdge = 0.55f, LedgeSkirt = 1.25f, ClimberHeight = 0.85f, ClimberMass = 12f;   // откос ≈ 51°

        [MenuItem("Fortress/Mountain/Sculpt Climber Ledge (уступ альпиниста, один раз)")]
        public static void SculptLedgeMenu() { Debug.Log(SculptLedge()); }

        public static string SculptLedge()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            if (GameObject.Find(LedgeRoot)) return "[Mountain] уступ уже сделан — не трогаю";
            var zone = GameObject.Find(ZoneRoot); var end = zone ? zone.transform.Find("конечный настил") : null; if (!end) return "[Mountain] нет конечного настила зоны";
            var td = terrain.terrainData; Vector3 org = terrain.transform.position;
            Vector3 e = end.position, gl = end.forward; gl.y = 0f; gl.Normalize();        // gl — к горе
            // вдоль склона — прочь от зоны (от последней вагонетки)
            Vector3 tl = Vector3.Cross(Vector3.up, gl); PfMover lastCar = null;
            foreach (var m in zone.GetComponentsInChildren<PfMover>()) lastCar = m;
            if (lastCar && Vector3.Dot(tl, e - lastCar.transform.position) < 0f) tl = -tl;
            float H = e.y - 0.02f - org.y;                                             // верх уступа = низ настила (в метрах террейна)
            Vector3 C = e + tl * (LedgeAlong - 0.1f) + gl * 0.3f;                      // ровная часть начинается под серединой настила
            int res = td.heightmapResolution; float step = td.size.x / (res - 1), reach = Mathf.Max(LedgeAlong, LedgeDeep) + 7f;      // откос от насыпи до 5–6 м расходится далеко
            int i0 = Mathf.Clamp(Mathf.FloorToInt((C.x - org.x - reach) / step), 0, res - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((C.x - org.x + reach) / step), 0, res - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((C.z - org.z - reach) / step), 0, res - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((C.z - org.z + reach) / step), 0, res - 1);
            var hs = td.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); float filled = 0f, cut = 0f;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    Vector3 w = new Vector3(org.x + i * step, 0f, org.z + j * step) - new Vector3(C.x, 0f, C.z);
                    float a = Vector3.Dot(w, tl) / LedgeAlong, b = Vector3.Dot(w, gl) / LedgeDeep, r = Mathf.Sqrt(a * a + b * b);
                    // край неровный: камень, а не циркуль
                    float wob = 1f + 0.16f * (Mathf.PerlinNoise(w.x * 1.3f + 11f, w.z * 1.3f + 5f) - 0.5f) + 0.06f * (Mathf.PerlinNoise(w.x * 4.1f, w.z * 4.1f) - 0.5f);
                    // Форма — отрог, а не столб (первая версия насыпала цилиндр с отвесными стенками 5 м): сверху ровная площадка,
                    // от её края вниз — скальный откос LedgeSkirt, пока не встретит гору; сзади площадка врезана в склон.
                    float h = hs[j - j0, i - i0] * td.size.y, top = H + 0.03f * (Mathf.PerlinNoise(w.x * 2.2f + 3f, w.z * 2.2f + 8f) - 0.5f);   // пол слегка неровный
                    float outside = Mathf.Max(0f, r - wob) * Mathf.Min(LedgeAlong, LedgeDeep);       // метров за краем площадки
                    float rough = 0.35f * (Mathf.PerlinNoise(w.x * 0.9f + 20f, w.z * 0.9f + 30f) - 0.5f) + 0.12f * (Mathf.PerlinNoise(w.x * 3.3f, w.z * 3.3f + 9f) - 0.5f);
                    float skirt = top - LedgeSkirt * outside * (1f + rough) - (outside > 0f ? 0.05f : 0f);
                    float nh = outside <= 0f ? top                                                  // площадка: насыпать или срезать до ровного
                             : Mathf.Max(h, skirt);                                                 // откос: только насыпь, гору выше не трогает
                    if (nh > h) filled = Mathf.Max(filled, nh - h); else cut = Mathf.Max(cut, h - nh);
                    hs[j - j0, i - i0] = nh / td.size.y;
                }
            Undo.RegisterCompleteObjectUndo(td, "Sculpt Climber Ledge");
            td.SetHeights(i0, j0, hs);
            // настил теперь лежит на уступе — столб под ним не нужен
            var rig = zone.transform.Find("оснастка"); var pole = rig ? rig.Find("столб конечного настила") : null; if (pole) Object.DestroyImmediate(pole.gameObject);
            var mark = new GameObject(LedgeRoot); mark.transform.position = new Vector3(C.x, H + org.y, C.z); mark.transform.rotation = Quaternion.LookRotation(gl, Vector3.up);
            EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(mark.scene);
            return $"[Mountain] уступ альпиниста: ровная часть ≈ {2f * LedgeAlong:F1} × {2f * LedgeDeep:F1} м у {mark.transform.position:F1}, насыпано до {filled:F1} м, подрезано в склон до {cut:F1} м; " + RepaintSnow() + "; " + PlaceClimber();
        }

        /// <summary>Плавная ступень: 0 при x ≤ e0, 1 при x ≥ e1.</summary>
        static float Ramp(float e0, float e1, float x) { float u = Mathf.Clamp01((x - e0) / (e1 - e0)); return u * u * (3f - 2f * u); }

        [MenuItem("Fortress/Mountain/Level Climber Ledge (выровнять площадку)")]
        public static void LevelLedgeMenu() { Debug.Log(LevelLedge()); }

        /// <summary>Выровнять площадку уступа после ручной лепки (автор 2026-12-05: «я пересобрал поверхность террейна — если сможешь
        /// выровнять, будет удобно»). В радиусе LevelR от отметки уступа всё, что почти ровное (не круче 25–40°) и близко по высоте
        /// к площадке (до 0.35–0.6 м), приводится к одной высоте. Откосы и склон горы не трогаются — очертания, которые вылепил
        /// автор, остаются.</summary>
        public static string LevelLedge()
        {
            const float LevelR = 4.5f;
            var terrain = Terrain.activeTerrain; var mark = GameObject.Find(LedgeRoot); if (!terrain || !mark) return "[Mountain] нет террейна или уступа";
            var td = terrain.terrainData; Vector3 org = terrain.transform.position, C = mark.transform.position; float H = C.y - org.y;
            int res = td.heightmapResolution; float step = td.size.x / (res - 1);
            int i0 = Mathf.Clamp(Mathf.FloorToInt((C.x - org.x - LevelR) / step), 1, res - 2), i1 = Mathf.Clamp(Mathf.CeilToInt((C.x - org.x + LevelR) / step), 1, res - 2);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((C.z - org.z - LevelR) / step), 1, res - 2), j1 = Mathf.Clamp(Mathf.CeilToInt((C.z - org.z + LevelR) / step), 1, res - 2);
            var hs = td.GetHeights(i0 - 1, j0 - 1, i1 - i0 + 3, j1 - j0 + 3); var outH = (float[,])hs.Clone(); float before = 0f, area = 0f;
            int NJ = hs.GetLength(0), NI = hs.GetLength(1); var m = new float[NJ, NI];
            // маска: всё, что близко по высоте к площадке (до 0.5–0.9 м), в круге LevelR. Без условия по крутизне — оно давало
            // пятнистую маску и рваную площадку с дырами (вторая версия, отменена).
            for (int j = 0; j < NJ; j++)
                for (int i = 0; i < NI; i++)
                {
                    float h = hs[j, i] * td.size.y;
                    Vector2 w = new Vector2(org.x + (i0 - 1 + i) * step - C.x, org.z + (j0 - 1 + j) * step - C.z);
                    m[j, i] = (1f - Ramp(0.5f, 0.9f, Mathf.Abs(h - H))) * (1f - Ramp(LevelR - 1f, LevelR, w.magnitude));
                }
            // растушёвка маски (≈ 0.4 м): край площадки переходит в рельеф плавно, без ступенек по сетке
            for (int pass = 0; pass < 3; pass++)
            {
                var b = new float[NJ, NI]; const int R = 3;
                for (int j = 0; j < NJ; j++)
                    for (int i = 0; i < NI; i++)
                    {
                        float sum = 0f; int cnt = 0;
                        for (int dj = -R; dj <= R; dj++) for (int di = -R; di <= R; di++)
                        { int jj = j + dj, ii = i + di; if (jj < 0 || ii < 0 || jj >= NJ || ii >= NI) continue; sum += m[jj, ii]; cnt++; }
                        b[j, i] = sum / cnt;
                    }
                m = b;
            }
            for (int j = 1; j < NJ - 1; j++)
                for (int i = 1; i < NI - 1; i++)
                {
                    float h = hs[j, i] * td.size.y, k = Ramp(0.15f, 0.75f, m[j, i]);      // середина маски — совсем ровно
                    if (k <= 0.001f) continue;
                    outH[j, i] = Mathf.Lerp(h, H, k) / td.size.y; before = Mathf.Max(before, Mathf.Abs(h - H) * k); area += k * step * step;
                }
            // защита: выравнивание не может двигать рельеф больше чем на 0.6 м и ровнять больше круга LevelR
            if (before > 0.95f || area > Mathf.PI * LevelR * LevelR) return $"[Mountain] выравнивание ОТМЕНЕНО: расчёт дал правку {before:F2} м на {area:F1} м² — это ошибка, рельеф не тронут";
            Undo.RegisterCompleteObjectUndo(td, "Level Climber Ledge");
            td.SetHeights(i0 - 1, j0 - 1, outH);
            EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            return $"[Mountain] площадка выровнена на высоте {C.y:F2} м над стартом: ровного места ≈ {area:F1} м², наибольшая правка {before:F2} м";
        }

        /// <summary>Альпинист лежит на уступе (пока неподвижный: крючок и ношение — отдельный кусок). Имя объекта — «Альпинист»: по нему его находит калитка.</summary>
        public static string PlaceClimber()
        {
            var terrain = Terrain.activeTerrain; var mark = GameObject.Find(LedgeRoot); if (!terrain || !mark) return "нет уступа";
            var old = GameObject.Find(ClimberName); if (old) Object.DestroyImmediate(old);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ClimberPrefab); if (!pf) return "нет модели человека " + ClimberPrefab;
            var holder = new GameObject(ClimberName).transform; holder.SetParent(mark.transform, false);
            Vector3 at = mark.transform.position + mark.transform.right * 0.6f + mark.transform.forward * 0.5f;
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            holder.SetPositionAndRotation(at, Quaternion.Euler(0f, mark.transform.eulerAngles.y + 70f, 0f));
            var body = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder); body.name = "тело";
            foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var mb in body.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
            // рост под героя и поза «лежит»: кадр анимации сна, если она ложится на этот скелет; иначе — просто на спину
            Bounds B() { var rs = body.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            body.transform.localScale *= ClimberHeight / Mathf.Max(0.1f, B().size.y);
            string pose = "на спине";
            var anim = body.GetComponentInChildren<Animator>();
            AnimationClip clip = null; foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ClimberPose)) if (o is AnimationClip ac && !ac.name.StartsWith("__preview")) clip = ac;
            if (anim && clip) { clip.SampleAnimation(anim.gameObject, 0f); if (B().size.y < ClimberHeight * 0.6f) pose = "поза сна из анимации"; }
            if (anim) anim.enabled = false;
            if (B().size.y > ClimberHeight * 0.6f) body.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);     // всё ещё стоит — уложить на спину
            var bb = B(); body.transform.position += new Vector3(at.x - bb.center.x, at.y - bb.min.y + 0.01f, at.z - bb.center.z);
            // твёрдый: сквозь лежащего не проползти
            bb = B(); var cc = holder.gameObject.AddComponent<BoxCollider>();
            cc.center = holder.InverseTransformPoint(bb.center); cc.size = new Vector3(Mathf.Abs(Vector3.Dot(holder.right, bb.size)), bb.size.y, Mathf.Abs(Vector3.Dot(holder.forward, bb.size)));
            cc.size = new Vector3(Mathf.Max(0.15f, Mathf.Min(cc.size.x, bb.size.x)), bb.size.y, Mathf.Max(0.15f, Mathf.Min(cc.size.z, bb.size.z)));
            // физическое тело и блок «на спину» (PfClimber): 12 кг при теле героя 40 кг
            var crb = holder.gameObject.AddComponent<Rigidbody>(); crb.mass = ClimberMass; crb.interpolation = RigidbodyInterpolation.Interpolate;
            crb.linearDamping = 0.2f; crb.angularDamping = 1.5f;
            var pc = holder.gameObject.AddComponent<PfClimber>(); pc.longAlongX = cc.size.x >= cc.size.z;
            pc.backSlot = new Vector3(0f, Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + cc.size.y * 0.5f + 0.01f, -0.03f);
            DressClimber(holder);      // снаряжение — после расчёта коробки: коллайдер остаётся прежним
            EditorSceneManager.MarkSceneDirty(holder.gameObject.scene);
            return $"альпинист на уступе у {at:F1}: длина {Mathf.Max(bb.size.x, bb.size.z):F2} м, высота лёжа {bb.size.y:F2} м, {pose}";
        }

        // ---------- ep10: снаряжение альпиниста (рюкзак и бухта верёвки из набора QProps; дети костей — при рэгдолле едут с телом) ----------
        const string GearDir = "Assets/Kits/QProps/Models/";
        public static float PackScale = 0.22f, RopeScale = 0.2f, PackBack = 0.10f, PackUp = -0.01f, RopeFront = 0.05f, RopeUp = 0.015f;

        [MenuItem("Fortress/Mountain/Dress Climber (рюкзак и верёвка)")]
        public static void DressClimberMenu()
        {
            var cl = GameObject.Find(ClimberName); if (!cl) { Debug.LogWarning("[Mountain] нет альпиниста"); return; }
            Debug.Log(DressClimber(cl.transform)); EditorSceneManager.MarkSceneDirty(cl.scene);
        }

        public static string DressClimber(Transform holder)
        {
            var body = holder.Find("тело"); var anim = body ? body.GetComponentInChildren<Animator>() : null;
            if (!anim) return "нет Animator у альпиниста";
            Transform Bone(HumanBodyBones b) => anim.GetBoneTransform(b);
            var chest = Bone(HumanBodyBones.Chest) ?? Bone(HumanBodyBones.Spine);
            var hips = Bone(HumanBodyBones.Hips); var head = Bone(HumanBodyBones.Head);
            var la = Bone(HumanBodyBones.LeftUpperArm); var ra = Bone(HumanBodyBones.RightUpperArm);
            if (!chest || !hips || !head || !la || !ra) return "нет костей торса";
            // оси торса по костям (поза «лежит» — мировые оси не годятся): вверх вдоль позвоночника, вперёд = (правое плечо − левое) × вверх (в позе «лежит на спине» это мировой вверх; проверено числами)
            Vector3 up = (head.position - hips.position).normalized, side = (ra.position - la.position).normalized, front = Vector3.Cross(side, up).normalized;
            foreach (var n in new[] { "Снаряжение: рюкзак", "Снаряжение: верёвка" }) { var o = FindDeep(body, n); while (o) { Object.DestroyImmediate(o.gameObject); o = FindDeep(body, n); } }
            Transform Put(string fbx, string name, float scale, Vector3 pos, Quaternion rot)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(GearDir + fbx); if (!pf) return null;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); g.name = name;
                foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                g.transform.SetParent(chest, false);
                g.transform.SetPositionAndRotation(pos, rot);
                Vector3 pl = chest.lossyScale; float k = scale * pf.transform.localScale.x;   // модель в файле — масштаб 100 на корне (сантиметры): scale — доля её размера, не мировой множитель
                g.transform.localScale = new Vector3(k / pl.x, k / pl.y, k / pl.z);
                return g.transform;
            }
            var rotBack = Quaternion.LookRotation(front, up);
            var pack = Put("Bag.fbx", "Снаряжение: рюкзак", PackScale, chest.position - front * PackBack + up * PackUp, rotBack);
            // бухта плашмя на груди: ось колец (толщина 0.1 в файле — по Z) вдоль «вперёд»
            var rope = Put("Rope_1.fbx", "Снаряжение: верёвка", RopeScale, chest.position + front * RopeFront + up * RopeUp, rotBack);
            return "[Mountain] снаряжение альпиниста: " + (pack ? "рюкзак" : "нет Bag.fbx") + ", " + (rope ? "верёвка" : "нет Rope_1.fbx");
        }

        static Transform FindDeep(Transform t, string n)
        {
            foreach (Transform c in t) { if (c.name == n) return c; var r = FindDeep(c, n); if (r) return r; }
            return null;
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
            Transform Section(bool isGate, Vector3 a, Vector3 b, string name)
            {
                Vector3 t = (b - a).normalized, fwd = Vector3.Cross(t, Vector3.up).normalized, up = Vector3.Cross(fwd, t);
                var g = Spawn(isGate ? GatePf() : FencePf(), name, root).transform;
                g.SetPositionAndRotation(isGate ? a : (a + b) * 0.5f, Quaternion.LookRotation(fwd, up));
                if (!isGate) g.localScale = new Vector3(((b - a).magnitude + 0.04f) / FenceModelLen, 1f, 1f);
                return g;
            }
            foreach (float side in new[] { 1f, -1f })
            {
                float a0 = FenceGapHalf, a1 = 180f - gateHalf; int cnt = Mathf.CeilToInt((a1 - a0) / 27f);
                for (int i = 0; i < cnt; i++)
                {
                    float d0 = Mathf.Lerp(a0, a1, i / (float)cnt) * side, d1 = Mathf.Lerp(a0, a1, (i + 1) / (float)cnt) * side;
                    Section(false, On(d0), On(d1), $"секция забора {++n}");
                }
            }
            // калитка: петля на одном столбе проёма, створка до другого; открывается наружу, только когда рядом альпинист
            Vector3 hA = On(180f - gateHalf), hB = On(-(180f - gateHalf));
            var gate = Section(true, hA, hB, "калитка (только с альпинистом)");
            var cg = gate.GetComponent<PfClimberGate>();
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
        const float LiftW = 0.6f, LiftT = 0.04f, LiftRun = 5f, DeckLen = 1.0f, DeckW = 1.2f, LiftClear = 0.45f, LiftGap = 0.15f;
        const float LiftK = LiftW / 0.3f;                                             // модель площадки сделана под плиту 0.3 м
        static readonly Vector3 LeverPivot = new Vector3(0.21f * LiftK, 0.05f, 0.09f * LiftK);     // ось рычага в осях площадки (как в модели, с её растяжением)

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

            var lastSec = planks.transform.GetChild(planks.transform.childCount - 1);
            var last = lastSec.Find("щит") ?? lastSec;                                 // секция тропы → её щит
            Vector3 end = last.position + last.forward * (PlankL * 0.5f * last.localScale.z);   // конец последнего щита (префаб 0.5 м × scale.z)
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
            var plat = Spawn(LiftCarPf(), "площадка подъёмника", root);
            plat.transform.SetPositionAndRotation(A, Quaternion.LookRotation(g, Vector3.up));
            var lift = plat.GetComponent<PfLift>(); lift.a = A; lift.b = B; lift.path = pathPts; lift.speed = 0.66f;
            // верхняя площадка: настил за верхней точкой хода, вровень с площадкой, дальним краем в склон
            Vector3 topC = B + g * (LiftW * 0.5f + 0.02f + DeckLen * 0.5f); topC.y = B.y + LiftT * 0.5f - 0.02f;
            var land = Spawn(DeckPf(), "верхний настил", root);
            land.transform.SetPositionAndRotation(topC, Quaternion.LookRotation(g, Vector3.up));
            land.transform.localScale = new Vector3(DeckW / DeckBaseW, 1f, DeckLen / DeckBaseL);

            RigLift();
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
                    float snow = SnowAt(steep, Mathf.Clamp01(hh), u, v);      // то же правило, что в RepaintSnow
                    am[j, i, 0] = snow; am[j, i, 1] = 1f - snow;
                }
            td.SetAlphamaps(0, 0, am);
            EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            return $"[Mountain] гора увеличена: террейн {BigSize} × {BigSize} м, вершина {top + org0.y:F0} м над стартом в {BigPeakW.y:F0} м от него{(spire ? "; шпиль убран" : "")}; защищено мест: {pts.Count}";
        }

        // ---------------------------------------------------------------- ВИД ГОРЫ: текстуры камня и снега
        // Автор 2026-12-05: «нормальную текстуру у самой горы — не зеркальной, и пиксели вблизи; взять текстуру горы + нормаль».
        // Было: слои — одноцветные заглушки 4 × 4, гладкость бралась из альфы цвета (= 1 → зеркало), маска слоёв 12 см на точку
        // (вблизи — ступеньки). Стало: бесшовные текстуры камня и снега 1024² с нормалями и масками (AO, высота, гладкость),
        // смешивание слоёв по высоте (граница снег/камень идёт по трещинам, а не по сетке), маска слоёв 6 см на точку.
        // Готовых текстур скалы в наборах нет — текстуры считаются здесь (шум), в стиле: спокойный рисованный камень, матовый снег.
        const string TexDir = Dir + "/Textures";

        static float Hash(int x, int y, int seed)
        {
            unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; }
        }
        static float VNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % period) + period) % period, xb = (xa + 1) % period, ya = ((y0 % period) + period) % period, yb = (ya + 1) % period;
            return Mathf.Lerp(Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx), Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx), fy);
        }
        /// <summary>Бесшовный шум на [0, 1)²: период удваивается с каждой октавой.</summary>
        static float Fbm(float u, float v, int basePeriod, int oct, int seed, bool ridged)
        {
            float s = 0f, a = 0.5f, n = 0f; int p = basePeriod;
            for (int o = 0; o < oct; o++)
            {
                float val = VNoise(u * p, v * p, p, seed + o * 17); if (ridged) val = 1f - Mathf.Abs(2f * val - 1f);
                s += val * a; n += a; a *= 0.5f; p *= 2;
            }
            return s / n;
        }

        static Texture2D SaveTex(string name, Color[] px, int N, bool normal, bool linear)
        {
            if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder(Dir, "Textures");
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false); t.SetPixels(px); t.Apply();
            string path = $"{TexDir}/{name}.png";
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), path), t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !normal && !linear; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.anisoLevel = 8; imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Набор «цвет, нормаль, маска» из карты высот рельефа материала.</summary>
        static (Texture2D albedo, Texture2D normal, Texture2D mask) TexSet(string name, int N, System.Func<float, float, float> height,
            System.Func<float, float, float, Color> color, float bump, System.Func<float, float> smoothness)
        {
            var h = new float[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) h[y * N + x] = Mathf.Clamp01(height((x + 0.5f) / N, (y + 0.5f) / N));
            var al = new Color[N * N]; var nr = new Color[N * N]; var mk = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x; float hh = h[i];
                    float dx = (h[y * N + (x + 1) % N] - h[y * N + (x + N - 1) % N]) * bump, dy = (h[((y + 1) % N) * N + x] - h[((y + N - 1) % N) * N + x]) * bump;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    Color c = color((x + 0.5f) / N, (y + 0.5f) / N, hh); c.a = smoothness(hh);       // альфа цвета = та же гладкость (на случай слоя без маски)
                    al[i] = c; nr[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    mk[i] = new Color(0f, Mathf.Lerp(0.55f, 1f, hh), hh, smoothness(hh));                // металл 0, AO, высота, гладкость
                }
            return (SaveTex(name + "_Albedo", al, N, false, false), SaveTex(name + "_Normal", nr, N, true, true), SaveTex(name + "_Mask", mk, N, false, true));
        }

        [MenuItem("Fortress/Mountain/Terrain Look (текстуры горы)")]
        public static void TerrainLookMenu() { Debug.Log(TerrainLook()); }

        public static string TerrainLook()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var td = terrain.terrainData; const int N = 1024;
            // камень: гребни, слоистость (пласты слегка волнами), трещины темнее
            var rock = TexSet("T_MtnRock", N,
                (u, v) =>
                {
                    float ridge = Fbm(u, v, 4, 6, 1, true), fine = Fbm(u, v, 16, 4, 7, false);
                    float strata = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (v * 6f + 1.2f * Fbm(u, v, 3, 3, 3, false)));
                    float crack = Mathf.Pow(Fbm(u, v, 6, 4, 11, true), 6f);
                    return 0.50f * ridge + 0.22f * strata + 0.28f * fine - 0.35f * crack;
                },
                (u, v, h) =>
                {
                    Color c = Color.Lerp(new Color(0.15f, 0.15f, 0.18f), new Color(0.40f, 0.39f, 0.40f), h);
                    float tint = Fbm(u, v, 2, 3, 21, false);
                    c *= 0.82f + 0.36f * tint; c.r *= 1f + 0.06f * (tint - 0.5f); return c;
                },
                9f, h => 0.08f + 0.08f * h);
            // снег: мягкие наддувы и мелкое зерно
            var snow = TexSet("T_MtnSnow", N,
                (u, v) => 0.72f * Fbm(u, v, 3, 5, 31, false) + 0.28f * Fbm(u, v, 24, 3, 37, false),
                (u, v, h) => Color.Lerp(new Color(0.74f, 0.81f, 0.92f), new Color(0.96f, 0.97f, 0.98f), Mathf.SmoothStep(0.2f, 0.8f, h)),
                3.5f, h => 0.26f - 0.10f * h);

            var ls = AssetDatabase.LoadAssetAtPath<TerrainLayer>($"{Dir}/Layer_Snow.terrainlayer"); var lr = AssetDatabase.LoadAssetAtPath<TerrainLayer>($"{Dir}/Layer_Rock.terrainlayer");
            if (!ls || !lr) return "[Mountain] нет слоёв террейна";
            void Set(TerrainLayer l, (Texture2D albedo, Texture2D normal, Texture2D mask) t, float tile, float normalScale)
            {
                l.diffuseTexture = t.albedo; l.normalMapTexture = t.normal; l.maskMapTexture = t.mask;
                l.tileSize = new Vector2(tile, tile); l.normalScale = normalScale; l.metallic = 0f; l.smoothness = 0.12f;
                l.maskMapRemapMin = Vector4.zero; l.maskMapRemapMax = Vector4.one;
                EditorUtility.SetDirty(l);
            }
            Set(ls, snow, 2.0f, 0.7f); Set(lr, rock, 2.5f, 1.2f);
            td.terrainLayers = new[] { ls, lr };
            var tm = terrain.materialTemplate;
            if (tm)
            {   // смешивание слоёв по высоте из маски: граница снег/камень — по рельефу текстуры, а не по сетке маски
                tm.SetFloat("_EnableHeightBlend", 1f); tm.SetFloat("_HeightTransition", 0.12f); tm.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
                EditorUtility.SetDirty(tm);
            }
            AssetDatabase.SaveAssets();
            return "[Mountain] текстуры горы: камень и снег 1024² (цвет, нормаль, маска), смешивание по высоте; " + RepaintSnow();
        }

        /// <summary>Доля снега в точке (ep10: «сверху много снега, снизу мало»). Снег держится на круче, которая растёт с высотой (внизу 36°, наверху 90°),
        /// а ниже снеговой линии лежит только пятнами. hh — высота 0 (подножие) … 1 (вершина); шум границы — тот же, что был.</summary>
        static float SnowAt(float steep, float hh, float u, float v)
        {
            float Sm(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
            float n = Fbm(u * 8f % 1f, v * 8f % 1f, 8, 4, 51, false) - 0.5f;
            float hold = Mathf.Lerp(SnowHoldFoot, SnowHoldTop, Sm(SnowRampLo, SnowRampHi, hh));
            float rockBySteep = Mathf.InverseLerp(hold - 6f, hold + 6f, steep + n * 14f);
            float patch = Fbm(u * 5f % 1f, v * 5f % 1f, 5, 3, 77, false);
            float cover = Mathf.Lerp(SnowFootPatch * Sm(0.45f, 0.7f, patch), 1f, Sm(SnowLineLo, SnowLineHi, hh + n * 0.15f));
            return (1f - rockBySteep) * cover;
        }
        public static float SnowHoldFoot = 36f, SnowHoldTop = 90f, SnowRampLo = 0.05f, SnowRampHi = 0.70f, SnowFootPatch = 0.40f, SnowLineLo = 0.08f, SnowLineHi = 0.40f;   // гора крутая: выше подножия 50–75° (замер по высотам), поэтому «держит снег» 22°→62° из инструкции давало 95 % камня

        /// <summary>Слои заново по правилу SnowAt: снег держится на круче, растущей с высотой; ниже снеговой линии — пятнами.</summary>
        [MenuItem("Fortress/Mountain/Repaint Snow (слои заново)")]
        public static void RepaintSnowMenu() { Debug.Log(RepaintSnow()); }

        public static string RepaintSnow()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var td = terrain.terrainData;
            if (td.size.x > Size + 1f && td.alphamapResolution < 2048) td.alphamapResolution = 2048;
            int AR = td.alphamapResolution; var am = new float[AR, AR, 2]; float rockShare = 0f;
            float peak = td.size.x > Size + 1f ? BigPeakH : PeakH;
            for (int j = 0; j < AR; j++)
                for (int i = 0; i < AR; i++)
                {
                    float u = i / (AR - 1f), v = j / (AR - 1f), steep = td.GetSteepness(u, v), hh = Mathf.Clamp01((td.GetInterpolatedHeight(u, v) - FootH) / peak);
                    float snow = SnowAt(steep, hh, u, v), rock = 1f - snow;      // граница снега неровная — шум внутри SnowAt
                    am[j, i, 0] = snow; am[j, i, 1] = rock; rockShare += rock;
                }
            td.SetAlphamaps(0, 0, am); EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
            return $"[Mountain] слои перекрашены: камня {rockShare / (AR * AR) * 100f:F0} %";
        }
        // ---------------------------------------------------------------- ФУНИКУЛЁРЫ: трос, опоры, подвеска
        // Автор 2026-12-05: «на фуникулёр модели не похожи; линии просто висят в воздухе — где подпорки и крепления; сами линии
        // без текстуры». Трос идёт НАД вагонеткой на FuniHang; вагонетка висит на подвеске (стойка со стороны горы, зажим
        // с роликами на тросе); трос лежит в сёдлах кронштейнов, кронштейны — на столбах, столбы — в склоне. Вертушка стоит
        // на столбе. Модели — blender/mountain/build_lift_parts.py.
        const float FuniHang = 0.80f, FuniArm = 0.45f;
        const string FuniDir = Dir + "/";

        static GameObject Part(string file, string name, Transform parent)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(FuniDir + file);
            if (!pf) { Debug.LogError("[Mountain] нет модели " + file + " (blender/mountain/build_lift_parts.py)"); return new GameObject(name + " (нет модели)"); }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent); g.name = name; return g;
        }
        static Vector3 Center(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return g.transform.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b.center;
        }

        /// <summary>Трос между точками (мир) — экземпляр префаба Funi_Cable.</summary>
        static void Cable(string name, Vector3[] pts, bool loop, Transform parent)
        {
            var lr = Spawn(CablePf(), name, parent).GetComponent<LineRenderer>();
            lr.loop = loop; lr.positionCount = pts.Length; lr.SetPositions(pts);
        }

        /// <summary>Столб от точки top вниз до склона (и на 0.3 в него) — экземпляр Funi_Post.</summary>
        static void Pole(string name, Vector3 top, Terrain terrain, Transform parent)
        {
            float ground = terrain.SampleHeight(top) + terrain.transform.position.y;
            var g = Spawn(PostPf(), name, parent);
            g.transform.SetPositionAndRotation(top, Quaternion.identity);
            g.transform.localScale = new Vector3(1f, Mathf.Max(0.15f, top.y - ground + 0.3f), 1f);
        }

        /// <summary>Опора троса — экземпляр Funi_Pylon: столб сбоку от троса (side — куда от троса стоит столб), седло кронштейна в точке at.</summary>
        static void Pylon(string name, Vector3 at, Vector3 side, Terrain terrain, Transform parent)
        {
            side.y = 0f; side.Normalize();
            Vector3 head = at + side * FuniArm; float ground = terrain.SampleHeight(head) + terrain.transform.position.y;
            var g = Spawn(PylonPf(), name, parent);
            g.transform.SetPositionAndRotation(head, Quaternion.LookRotation(-side, Vector3.up));
            g.transform.Find("столб").localScale = new Vector3(1f, Mathf.Max(0.15f, head.y - ground + 0.3f), 1f);
        }

        /// <summary>Подвеска вагонетки: едет вместе с ней (дочерняя), стойка — со стороны wallSide (локальная ось вагонетки +Z или −Z).</summary>
        static void Hanger(Transform car, float width, float len = 0.5f)
        {
            var h = Part("Funi_Hanger.fbx", "подвеска", car);
            h.transform.localPosition = Vector3.zero; h.transform.localRotation = Quaternion.identity;
            h.transform.localScale = new Vector3(len / 0.5f, 1f, width / 0.45f);                 // стойка — у края плиты
            if (Vector3.Dot(Center(h) - car.position, car.forward) < 0f) h.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // стойка твёрдая: рука и тело сквозь неё не проходят
            var post = new GameObject("стойка (коллайдер)"); post.transform.SetParent(car, false);
            post.transform.localPosition = new Vector3(0f, FuniHang * 0.5f, 0.2f * width / 0.45f);
            post.AddComponent<BoxCollider>().size = new Vector3(0.03f, FuniHang, 0.03f);
        }

        /// <summary>Площадка уже стоящего подъёмника — под новый размер LiftW, БЕЗ пересборки подъёмника: тропа, верхний настил и всё,
        /// что от него построено (зона, уступ альпиниста), остаются на местах. Концы хода сдвигаются на половину прироста: внизу —
        /// от конца тропы, вверху — от настила (кромки площадки у стыков там же, где были). Над склоном линия хода поднимается
        /// там, где более широкой площадке его не хватает; высота концов не меняется.</summary>
        [MenuItem("Fortress/Mountain/Resize Lift Car (площадка под LiftW)")]
        public static void ResizeLiftMenu() { Debug.Log(ResizeLift()); }
        public static string ResizeLift()
        {
            var terrain = Terrain.activeTerrain; var root = GameObject.Find(LiftRoot); if (!root || !terrain) return "[Mountain] нет подъёмника";
            var lift = root.GetComponentInChildren<PfLift>(); if (!lift || lift.path == null || lift.path.Length < 3) return "[Mountain] у подъёмника нет линии хода";
            var planks = GameObject.Find(PlanksRoot); if (!planks) return "[Mountain] нет тропы";
            float oldW = lift.GetComponent<BoxCollider>().size.x, d = (LiftW - oldW) * 0.5f;
            if (Mathf.Abs(d) < 0.005f) return $"[Mountain] площадка подъёмника уже {oldW:F2} м";
            Vector3 org = terrain.transform.position; float Terr(Vector3 p) => terrain.SampleHeight(p) + org.y;
            int n = lift.path.Length; var p0 = (Vector3[])lift.path.Clone();
            Vector3 g = p0[n - 1] - p0[0]; g.y = 0f; g.Normalize(); Vector3 across = Vector3.Cross(Vector3.up, g);
            Transform lastSec = null; foreach (Transform c in planks.transform) if (c.Find("щит")) lastSec = c;
            Vector3 along = (lastSec ? lastSec.forward : g); along.y = 0f; along.Normalize();
            float clear = LiftClear + d;
            float TerrMaxAt(Vector3 c)
            {
                float m = float.MinValue;
                foreach (float u in new[] { -1f, 0f, 1f }) foreach (float w in new[] { -1f, 0f, 1f }) m = Mathf.Max(m, Terr(c + g * (u * clear) + across * (w * clear)));
                return m;
            }
            var pts = new Vector3[n]; var ys = new float[n]; var req = new float[n]; float worstBefore = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f); pts[i] = p0[i] + Vector3.Lerp(along * d, -g * d, k); ys[i] = p0[i].y;
                req[i] = TerrMaxAt(pts[i]) + LiftT * 0.5f + LiftGap;
                if (i > 0 && i < n - 1) worstBefore = Mathf.Min(worstBefore, ys[i] - req[i]);
            }
            float endLow = ys[0] - LiftT * 0.5f - TerrMaxAt(pts[0]), endTop = ys[n - 1] - LiftT * 0.5f - Terr(pts[n - 1]);
            // поднять над склоном и сгладить; концы закреплены (первые и последние две точки подходят к станциям как раньше)
            for (int it = 0; it < 60; it++)
            {
                var sm = (float[])ys.Clone();
                for (int i = 1; i < n - 1; i++) sm[i] = (ys[i - 1] + ys[i] * 2f + ys[i + 1]) * 0.25f;
                for (int i = 2; i < n - 2; i++) ys[i] = Mathf.Max(sm[i], req[i], p0[i].y);
            }
            float raised = 0f; for (int i = 0; i < n; i++) { raised = Mathf.Max(raised, ys[i] - p0[i].y); pts[i].y = ys[i]; }
            float speed = lift.speed; string name = lift.name; int sib = lift.transform.GetSiblingIndex();
            Object.DestroyImmediate(lift.gameObject);
            RebuildPrefabs.Add("Lift_Car");
            var plat = Spawn(LiftCarPf(), name, root.transform); plat.transform.SetSiblingIndex(sib);
            plat.transform.SetPositionAndRotation(pts[0], Quaternion.LookRotation(g, Vector3.up));
            var nl = plat.GetComponent<PfLift>(); nl.a = pts[0]; nl.b = pts[n - 1]; nl.path = pts; nl.speed = speed;
            string rig = RigLift();
            EditorSceneManager.MarkSceneDirty(root.scene);
            var deck = root.transform.Find("верхний настил");
            float topGap = deck ? Vector3.Dot(deck.position - pts[n - 1], g) - deck.localScale.z * DeckBaseL * 0.5f - LiftW * 0.5f : float.NaN;
            float lowGap = lastSec ? Vector3.Dot(pts[0] - (lastSec.position + lastSec.forward * (PlankL * 0.5f * lastSec.Find("щит").localScale.z)), along) - LiftW * 0.5f : float.NaN;
            return $"[Mountain] площадка подъёмника {oldW:F2} → {LiftW:F2} м; концы хода сдвинуты на {d:F2} м (низ — от тропы, верх — от настила); зазор у тропы {lowGap:+0.00;-0.00} м, у верхнего настила {topGap:+0.00;-0.00} м; " +
                   $"запас над склоном по ходу был не меньше {worstBefore:+0.00;-0.00} м (нужно ≥ 0) — линия поднята не больше чем на {raised:F2} м; на нижней станции склон ниже низа площадки на {endLow:+0.00;-0.00} м, на верхней {endTop:+0.00;-0.00} м; {rig}";
        }

        /// <summary>Оснастка уже стоящего подъёмника: трос над линией хода, опоры, подвеска площадки (сам подъёмник не пересобирается).</summary>
        public static string RigLift()
        {
            var terrain = Terrain.activeTerrain; var root = GameObject.Find(LiftRoot); if (!root || !terrain) return "нет подъёмника";
            var lift = root.GetComponentInChildren<PfLift>(); if (!lift || lift.path == null) return "у подъёмника нет линии хода";
            foreach (string n in new[] { "трос подъёмника", "оснастка подъёмника" }) { var o = root.transform.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
            var rig = new GameObject("оснастка подъёмника").transform; rig.SetParent(root.transform, false);
            int n2 = lift.path.Length; var pts = new Vector3[n2 + 2];
            Vector3 d0 = (lift.path[1] - lift.path[0]).normalized, d1 = (lift.path[n2 - 1] - lift.path[n2 - 2]).normalized;
            pts[0] = lift.path[0] - d0 * 0.5f + Vector3.up * FuniHang; pts[n2 + 1] = lift.path[n2 - 1] + d1 * 0.5f + Vector3.up * FuniHang;
            for (int i = 0; i < n2; i++) pts[i + 1] = lift.path[i] + Vector3.up * FuniHang;
            Cable("трос подъёмника", pts, false, rig);
            Vector3 side = lift.transform.right; int k = 0;
            for (int i = 0; i < pts.Length; i += 5) { Pylon($"опора {++k}", pts[i], side, terrain, rig); if (i + 5 >= pts.Length && i != pts.Length - 1) Pylon($"опора {++k}", pts[pts.Length - 1], side, terrain, rig); }
            EditorSceneManager.MarkSceneDirty(root.scene);
            return $"подъёмник: трос над ходом на {FuniHang} м, опор {k}";
        }

        // ЗОНА БЫСТРОЙ ДИНАМИКИ (автор 2026-12-05: «двигающиеся сами собой, без управления, платформы — какая двигается,
        // какая крутится, всё вперемешку»; «металлические», «это фуникулёры»). От верхнего настила подъёмника вдоль склона:
        // вагонетка-челнок → вертушка на столбе → вагонетка вверх-вниз по мачте → вертушка → челнок → конечный настил.
        // ВСЕ стоят на ОДНОЙ линии — на общем расстоянии от склона (первая версия прижимала каждую к склону отдельно, и соседи
        // разъезжались: автор — «здесь не перебраться»). Зазор на каждом переходе считается и печатается. Механика — PfMover.
        public const string ZoneRoot = "Гора: зона быстрой динамики";
        /// <summary>Разовая подсказка сборке зоны: где внутренняя кромка конечного настила (если настила в сцене нет или он сдвинут).</summary>
        public static Vector3? ZoneEndInner;
        const float ZoneDwell = 3f;        // стоянка челнока и вагонетки у края, с
        const float ZoneGap = 0.08f, PieceL = 1.0f, PieceW = 0.9f, SpinL = 2.0f, SpinW = 0.72f, ZoneWallGap = 0.15f;

        [MenuItem("Fortress/Mountain/Build Dynamic Zone (фуникулёры)")]
        public static void BuildZoneMenu() { Debug.Log(BuildZone()); }

        public static string BuildZone()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            Vector3 org = terrain.transform.position;
            var deck = GameObject.Find(LiftRoot)?.transform.Find("верхний настил"); if (!deck) return "[Mountain] нет верхнего настила подъёмника — зона начинается от него";
            var floor = AssetDatabase.LoadAssetAtPath<GameObject>(PlankPrefab); if (!floor) return "[Mountain] нет модели настила";
            float Terr(Vector3 p) => terrain.SampleHeight(p) + org.y;
            Vector3 g = deck.forward; g.y = 0f; g.Normalize();
            Vector3 c = Vector3.Cross(Vector3.up, g);
            float y0 = deck.position.y + 0.02f, lowTop = y0 + 0.15f, v = 0.66f, travel = 1.25f;
            Vector3 D = deck.position;
            Vector3 ToPeak(Vector3 p) => new Vector3(BigPeakW.x - p.x, 0f, BigPeakW.y - p.z).normalized;
            Vector3 Tangent(Vector3 p) { Vector3 t = Vector3.Cross(Vector3.up, ToPeak(p)); return Vector3.Dot(t, c) >= 0f ? t : -t; }
            // склон на высоте нижней площадки, сглаженный вдоль хода (складки ±0.3 м не должны дёргать линию)
            Vector3 Wall(Vector3 q)
            {
                Vector3 gl = ToPeak(q), tl = Tangent(q); float sum = 0f; int n = 0;
                for (float k = -0.75f; k <= 0.76f; k += 0.25f)
                {
                    Vector3 qq = q + tl * k; float t = -6f;
                    for (; t < 6f; t += 0.03f) if (Terr(qq + gl * t) >= lowTop + 0.3f) break;
                    sum += t; n++;
                }
                return q + gl * (sum / n);
            }
            var old = GameObject.Find(ZoneRoot);
            var oldDeck = old ? old.transform.Find("конечный настил") : null; // якорь конца зоны — ВНУТРЕННЯЯ кромка конечного настила (у уступа альпиниста): она не меняется от пересборки к пересборке
            bool haveOld = oldDeck || ZoneEndInner.HasValue;
            Vector3 oldEnd = ZoneEndInner ?? (oldDeck ? oldDeck.position + oldDeck.forward * (oldDeck.localScale.z * DeckBaseL * 0.5f) : Vector3.zero); ZoneEndInner = null;
            if (old) Object.DestroyImmediate(old);
            Transform root = null; string report = ""; float extra = 0f, pathLen = 0f;
            float endErr = 0f;
            for (int pass = 0; pass < 8; pass++)
            {
            for (extra = 0f; extra < 3.01f; extra += 0.1f)
            {
                if (root) Object.DestroyImmediate(root.gameObject);
                root = new GameObject(ZoneRoot).transform;
                var rep = new System.Text.StringBuilder(); float path = 0f, worstClear = float.MaxValue;
                Vector3 Place(Vector3 q0, float top) { Vector3 p = Wall(q0) - ToPeak(q0) * (SpinL * 0.5f + ZoneWallGap + extra); p.y = top - 0.02f; return p; }
                PfMover Car(string name, Vector3 at, float len, float wid)
                {
                    var holder = Spawn(len > PieceL + 0.01f ? SpinnerPf() : CarPf(), name, root);
                    holder.transform.SetPositionAndRotation(at, Quaternion.LookRotation(ToPeak(at), Vector3.up));
                    var mv = holder.GetComponent<PfMover>(); mv.travel = 0f; mv.spin = 0f; mv.axis = Vector3.forward; mv.phase = 0f;
                    return mv;
                }
                float Clear(PfMover mv, float rad)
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
                // переход: горизонтальный зазор между кромками и ступенька по высоте (с какой на какую)
                void Cross(string from, Vector3 a, float ra, string to, Vector3 b, float rb)
                {
                    Vector3 d = b - a; d.y = 0f;
                    rep.Append($"\n  {from} → {to}: зазор {d.magnitude - ra - rb:+0.00;-0.00} м, ступенька {b.y - a.y:+0.00;-0.00} м");
                }
                Vector3 q = D + c * (DeckW * 0.5f);
                Vector3 Step(float dist) { q += Tangent(q) * dist; path += dist; return q; }
                // следующее место РОВНО в want метрах (по горизонтали) от prev: шаг вдоль склона, прижать к линии, поправить шаг
                Vector3 Next(Vector3 prev, float want, float top)
                {
                    q = prev; Step(want); Vector3 p = Place(q, top);
                    for (int it = 0; it < 6; it++)
                    {
                        Vector3 d = p - prev; d.y = 0f; float err = Mathf.Clamp(want - d.magnitude, -0.3f, 0.3f); if (Mathf.Abs(err) < 0.004f) break;
                        q += Tangent(q) * err; p = Place(q, top);
                    }
                    q = p; return p;
                }
                // 0 → 1: край настила; площадка 1 стартует вплотную к нему
                Vector3 deckEdge = Place(q, y0); deckEdge.y = y0 - 0.02f;
                // 1 челнок
                // мостик: настил подъёмника сидит в склоне, а линия площадок идёт на расстоянии от склона — между ними неподвижная плита
                Vector3 e0 = D + c * (DeckW * 0.5f); e0.y = y0 - 0.02f; Vector3 gl0 = ToPeak(e0);
                float off0 = Vector3.Dot(deckEdge - e0, gl0);
                Vector3 bridgeC = e0 + c * 0.3f + gl0 * (off0 * 0.5f), bridgeEnd = deckEdge + c * 0.6f; bridgeEnd.y = y0 - 0.02f;
                float bridgeLen = Mathf.Abs(off0) + 0.6f;
                // Автор 05.12 (видео 21:36): «платформы двигающиеся увеличить вдвое — пространство для движения и поворота (слишком
                // сложно и душно сейчас — наказание игрока за просто так)». Площадки вдвое крупнее; пять таких до уступа альпиниста
                // не помещаются (нужно 8 м без хода, есть 6) — осталось три: челнок → вертушка → вверх-вниз.
                float rise = 1.25f;
                Vector3 a1 = Next(bridgeEnd, ZoneGap + PieceL * 0.5f, y0 + 0.15f), b1 = Next(a1, travel, y0 + 0.15f);
                var m1 = Car("1 вагонетка-челнок", a1, PieceL, PieceW); // СИНХРОННО (автор 06.12: «долго ждать… круг НЕ НАДО — вернуть площадку — просто время подобрать пересечения»).
                // У всех трёх один период T. Челнок стоит у вертушки ZoneDwell секунд — в середине этой стоянки вертушка стоит
                // торцами вдоль линии (к челноку и к вагонетке 3), и вагонетка 3 в это же время стоит внизу. Вертушка делает
                // пол-оборота за T: торец, на который герой перелез с челнока, к следующей стоянке приходит к вагонетке 3.
                m1.axis = (b1 - a1).normalized; m1.travel = (b1 - a1).magnitude; m1.speed = 2f * v; m1.dwell = ZoneDwell;
                float tm1 = m1.travel * Mathf.PI / (2f * m1.speed), period = 2f * (tm1 + ZoneDwell);
                Step(PieceL * 0.5f);
                // 2 вертушка
                Vector3 p2 = Next(b1, PieceL * 0.5f + ZoneGap + SpinL * 0.5f, y0 + 0.3f);
                var m2 = Car("2 вертушка", p2, SpinL, SpinW); m2.spin = 1f; m2.spinDwell = ZoneDwell; m2.spinMove = tm1; m2.phase = tm1;     // ориентация и шаги — ниже, когда известна вагонетка 3 Step(SpinL * 0.5f);
                // 3 вагонетка вверх-вниз
                Vector3 a3 = Next(p2, SpinL * 0.5f + ZoneGap + PieceL * 0.5f, y0 + 0.45f);
                var m3 = Car("3 вагонетка вверх-вниз", a3, PieceL, PieceW); m3.axis = Vector3.up; m3.travel = rise; m3.dwell = ZoneDwell; m3.speed = rise * Mathf.PI / (2f * tm1); m3.phase = 0f;       // тот же период; внизу — когда вертушка смотрит на неё
                {   // ВЕРТУШКА: линия площадок изгибается, и ось балки на стоянках по очереди смотрит на челнок и на вагонетку 3 (иначе зазор до 0.28 м).
                    // Стоянка А (ось на челнок) — пока челнок у неё; шаг на 180° + изгиб — и ось смотрит на вагонетку 3, пока она внизу; шаг на 180° − изгиб — обратно.
                    Vector3 u1 = p2 - b1; u1.y = 0f; u1.Normalize(); Vector3 u2 = a3 - p2; u2.y = 0f; u2.Normalize();
                    float bend = Vector3.SignedAngle(u1, u2, Vector3.up);
                    m2.transform.rotation = Quaternion.LookRotation(Vector3.Cross(u1, Vector3.up), Vector3.up);
                    m2.spinStepA = 180f + bend; m2.spinStepB = 180f - bend;
                    rep.Append($"\n  вертушка: изгиб линии {bend:+0;-0}°, шаги {m2.spinStepA:F0}° и {m2.spinStepB:F0}° (в сумме оборот), шаг {tm1:F1} с, стоянка {ZoneDwell:F0} с, период {period:F1} с");
                }
                Step(PieceL * 0.5f);
                // конечный настил
                Vector3 e = Next(a3, PieceL * 0.5f + ZoneGap + 0.5f, y0 + 1.8f);
                float carRad = Mathf.Sqrt(PieceL * PieceL + PieceW * PieceW) * 0.5f;
                foreach (var (mv, rad) in new[] { (m1, carRad), (m2, SpinL * 0.5f), (m3, carRad) }) worstClear = Mathf.Min(worstClear, Clear(mv, rad));
                if (worstClear < 0.05f && extra < 2.95f) continue;          // где-то в склоне — всю линию дальше от склона

                // переходы
                Cross("мостик", bridgeEnd, 0f, "1", a1, PieceL * 0.5f);
                Cross("1", b1, PieceL * 0.5f, "2", p2, SpinL * 0.5f);
                Cross("2", p2, SpinL * 0.5f, "3 (внизу)", a3, PieceL * 0.5f);
                Cross("3 (вверху)", a3 + Vector3.up * rise, PieceL * 0.5f, "конечный настил", e, 0.5f);
                rep.Append($"\n  линия в {SpinL * 0.5f + ZoneWallGap + extra:F2} м от склона; ни одна площадка не ниже {worstClear:+0.00;-0.00} м над склоном; настил подъёмника от линии: {Vector3.Dot(deckEdge - (D + c * (DeckW * 0.5f)), ToPeak(D)):+0.00;-0.00} м");

                // ОСНАСТКА
                var rig = new GameObject("оснастка").transform; rig.SetParent(root, false);
                {
                    Vector3 ax = (b1 - a1).normalized, ca = a1 - ax * (PieceL * 0.5f + 0.1f) + Vector3.up * FuniHang, cb = b1 + ax * (PieceL * 0.5f + 0.1f) + Vector3.up * FuniHang;
                    Cable("трос 1", new[] { ca, cb }, false, rig);
                    Pylon("опора 1а", ca, ToPeak(ca), terrain, rig); Pylon("опора 1б", cb, ToPeak(cb), terrain, rig);
                }
                {   // 3: мачта со стороны горы, наверху кронштейн, трос вниз к вагонетке
                    Vector3 head = a3 + Vector3.up * (rise + FuniHang + 0.15f);
                    Pylon("мачта 3", head, ToPeak(a3), terrain, rig);
                    Cable("трос 3", new[] { head, a3 + Vector3.up * FuniHang }, false, rig);
                }
                Pole("столб вертушки 2", m2.transform.position + Vector3.down * 0.02f, terrain, rig);     // вертушка стоит на столбе
                {
                    var br = Spawn(BridgePf(), "мостик от настила", root);
                    br.transform.SetPositionAndRotation(bridgeC, Quaternion.LookRotation(gl0, Vector3.up));
                    br.transform.localScale = new Vector3(1f, 1f, bridgeLen);
                    Pole("столб мостика", bridgeC + gl0 * (off0 * 0.4f) + Vector3.down * 0.02f, terrain, rig);
                    rep.Append($"\n  мостик от настила: 0.6 × {bridgeLen:F2} м, над склоном {bridgeC.y - 0.02f - Terr(bridgeC):+0.00;-0.00} м в середине");
                }
                {   // конечный настил: по линии площадок, но вглубь — до прежнего места у уступа альпиниста (линия ушла от склона)
                    Vector3 gle = ToPeak(e); float shift = haveOld ? Mathf.Max(0f, Vector3.Dot(oldEnd - e, gle) - 0.4f) : 0f, depth = 0.8f + shift;
                    var end = Spawn(DeckPf(), "конечный настил", root);
                    end.transform.SetPositionAndRotation(e + gle * (shift * 0.5f), Quaternion.LookRotation(gle, Vector3.up)); end.transform.localScale = new Vector3(1.0f / DeckBaseW, 1f, depth / DeckBaseL);
                    Pole("столб конечного настила", e + Vector3.down * 0.02f, terrain, rig);
                    endErr = haveOld ? Vector3.Dot(oldEnd - e, Tangent(e)) : 0f;
                    rep.Append($"\n  конечный настил: 1.0 × {depth:F2} м, от прежнего места вдоль склона {endErr:+0.00;-0.00} м, глубже к склону на {shift:F2} м");
                }
                report = rep.ToString(); pathLen = path; break;
            }
                // конец зоны должен остаться у уступа альпиниста: длину подгоняет ход челнока
                if (!haveOld || Mathf.Abs(endErr) < 0.01f) break;
                travel = Mathf.Clamp(travel + endErr, 0.4f, 2.5f);
            }
            // флажок-сейв на верхнем настиле подъёмника: упал — R возвращает сюда
            var marks = GameObject.Find("Гора: флажки"); var have = marks ? marks.transform.Find("Флажок: Перед зоной динамики") : null;
            if (have) Object.DestroyImmediate(have.gameObject);
            if (marks) Flag("Перед зоной динамики", new Vector3(D.x, y0, D.z) - g * 0.2f, Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg, marks.transform);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"[Mountain] зона динамики: 3 площадки вдвое крупнее (вагонетка {PieceL} × {PieceW}, вертушка {SpinL} × {SpinW}) + конечный настил, {pathLen + 0.5f:F1} м вдоль склона, набор высоты 1.8 м; ход челнока {travel:F2} м" + report;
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
