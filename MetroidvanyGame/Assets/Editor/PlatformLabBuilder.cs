using Fortress.Platformer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>СБОРЩИК ЛАБОРАТОРИИ ДВИЖУЩИХСЯ ПЛОЩАДОК (design/platform_lab.md, 2026-12-09). Ровный пол, герой и пять стендов из готовых
    /// префабов горы (Funi_Car, Funi_Spinner, Plank_Deck): размеры и скорости — как в зоне динамики «Горы 01». Новых моделей нет.
    /// Имена и места стендов — константы здесь: ими же пользуется бот (PlatformLabSim).</summary>
    public static class PlatformLabBuilder
    {
        public const string ScenePath = "Assets/Scenes/PlatformLab.unity";
        const string HeroPrefab = "Assets/Characters/Hero/HeroArm2.prefab", PrefabDir = "Assets/Location/Mountain/Prefabs";
        // как на горе (MountainBuilder.BuildZone): вагонетка 1.0 × 0.9, вертушка 2.0 × 0.72, зазор 0.08, ход челнока 1.75 при 1.32 м/с,
        // вверх-вниз 1.25 м, стоянка 3 с, ступеньки 0.15 / 0.15 / 0.15 / 0.10
        public const float CarL = 1.0f, CarW = 0.9f, SpinL = 2.0f, SpinW = 0.72f, Gap = 0.08f, Travel = 1.75f, Speed = 1.32f, Rise = 1.25f, Dwell = 3f;
        public const float DeckL = 1.2f, DeckW = 1.0f, Half = 0.02f, LowTop = 0.3f, HighTop = 0.8f;
        public static float MoveTime => Travel * Mathf.PI / (2f * Speed);
        public const string S1Car = "Стенд 1: челнок", S2Spin = "Стенд 2: вертушка", S3Car = "Стенд 3: вверх-вниз",
                            S4Deck = "Стенд 4: настил начала", S4Car = "Стенд 4: челнок", S4Spin = "Стенд 4: вертушка", S4Up = "Стенд 4: вверх-вниз", S4End = "Стенд 4: конечный настил",
                            S5Deck = "Стенд 5: настил", S5Car = "Стенд 5: челнок";

        static GameObject Pf(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");
        static Transform Deck(string name, float x0, float x1, float top, float z, Transform parent, float width = DeckW)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Pf("Plank_Deck"), parent); g.name = name;
            g.transform.position = new Vector3((x0 + x1) * 0.5f, top - Half, z);
            g.transform.localScale = new Vector3((x1 - x0) / DeckL, 1f, width / DeckW);
            return g.transform;
        }
        static PfMover Mover(string prefab, string name, float x, float top, float z, Transform parent, float yaw = 0f)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Pf(prefab), parent); g.name = name;
            g.transform.SetPositionAndRotation(new Vector3(x, top - Half, z), Quaternion.Euler(0f, yaw, 0f));
            var mv = g.GetComponent<PfMover>(); mv.travel = 0f; mv.spin = 0f; mv.axis = Vector3.right; mv.phase = 0f; mv.dwell = Dwell;
            return mv;
        }
        static PfMover Shuttle(string name, float x, float top, float z, Transform parent, float yaw = 0f)
        { var mv = Mover("Funi_Car", name, x, top, z, parent, yaw); mv.travel = Travel; mv.speed = Speed; return mv; }
        static PfMover Spinner(string name, float x, float top, float z, Transform parent)
        { var mv = Mover("Funi_Spinner", name, x, top, z, parent); mv.spin = 1f; mv.spinDwell = Dwell; mv.spinMove = MoveTime; mv.spinStepA = 180f; mv.spinStepB = 180f; return mv; }
        static PfMover UpDown(string name, float x, float top, float z, Transform parent)
        { var mv = Mover("Funi_Car", name, x, top, z, parent); mv.axis = Vector3.up; mv.travel = Rise; mv.speed = Rise * Mathf.PI / (2f * MoveTime); return mv; }

        static void Sign(string text, Vector3 pos, Transform parent)
        {
            var g = new GameObject("Подпись: " + text);
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(pos + Vector3.up * 0.01f, Quaternion.Euler(70f, 0f, 0f));
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 64; tm.characterSize = 0.02f; tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center; tm.color = new Color(0.95f, 0.93f, 0.85f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        public const string ClimberName = "Альпинист";
        /// <summary>АЛЬПИНИСТ — тот же, что на горе (MountainBuilder.PlaceClimber): та же модель и поза, рост 0.85 м, коробка по модели,
        /// 12 кг, блок PfClimber («на спину» по F), рюкзак и верёвка. Лежит на полу у старта: зацепить (F) и клавишей стенда
        /// переехать на площадку вместе с ним.</summary>
        static string Climber(Vector3 at, float yaw)
        {
            const string ClimberPrefab = "Assets/Characters/Assembled/Ranger_Male.prefab", ClimberPose = "Assets/Characters/Mixamo/Anim/Sleep_Laying.fbx";
            const float ClimberHeight = 0.85f, ClimberMass = 12f;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ClimberPrefab); if (!pf) return "нет модели человека " + ClimberPrefab;
            var holder = new GameObject(ClimberName).transform;
            holder.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var body = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder); body.name = "тело";
            foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var mb in body.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
            Bounds B() { var rs = body.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            body.transform.localScale *= ClimberHeight / Mathf.Max(0.1f, B().size.y);
            var anim = body.GetComponentInChildren<Animator>();
            AnimationClip clip = null; foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ClimberPose)) if (o is AnimationClip ac && !ac.name.StartsWith("__preview")) clip = ac;
            if (anim && clip) clip.SampleAnimation(anim.gameObject, 0f);
            if (anim) anim.enabled = false;
            if (B().size.y > ClimberHeight * 0.6f) body.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var bb = B(); body.transform.position += new Vector3(at.x - bb.center.x, at.y - bb.min.y + 0.01f, at.z - bb.center.z);
            bb = B(); var cc = holder.gameObject.AddComponent<BoxCollider>();
            cc.center = holder.InverseTransformPoint(bb.center); cc.size = new Vector3(Mathf.Abs(Vector3.Dot(holder.right, bb.size)), bb.size.y, Mathf.Abs(Vector3.Dot(holder.forward, bb.size)));
            cc.size = new Vector3(Mathf.Max(0.15f, Mathf.Min(cc.size.x, bb.size.x)), bb.size.y, Mathf.Max(0.15f, Mathf.Min(cc.size.z, bb.size.z)));
            // коробка — ровно как у альпиниста в сцене «Гора 01» (замер 10.12: 0.34 × 0.27 × 0.74 м, длинная сторона вдоль Z): там она
            // посчитана при другом повороте модели, а для замеров нужен тот же груз
            cc.size = new Vector3(0.34f, cc.size.y, 0.74f);
            var crb = holder.gameObject.AddComponent<Rigidbody>(); crb.mass = ClimberMass; crb.interpolation = RigidbodyInterpolation.Interpolate;
            crb.linearDamping = 0.2f; crb.angularDamping = 1.5f;
            var pc = holder.gameObject.AddComponent<PfClimber>(); pc.longAlongX = cc.size.x >= cc.size.z;
            pc.backSlot = new Vector3(0f, Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + cc.size.y * 0.5f + 0.01f, -0.03f);
            MountainBuilder.DressClimber(holder);
            return $"альпинист: коробка {cc.size.x:F2} × {cc.size.y:F2} × {cc.size.z:F2} м, {ClimberMass} кг";
        }

        [MenuItem("Fortress/Platform Lab/Build Platform Lab (лаборатория площадок)")]
        public static void BuildMenu() { Debug.Log(Build()); }

        public static string Build()
        {
            if (EditorApplication.isPlaying) return "[PlatformLab] сборка: выйди из Play";
            foreach (var n in new[] { "Funi_Car", "Funi_Spinner", "Plank_Deck" }) if (!Pf(n)) return "[PlatformLab] нет префаба " + n;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "[PlatformLab] сборка отменена";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Лаборатория: мир").transform; var decor = new GameObject("Лаборатория: подписи").transform;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Пол"; floor.transform.SetParent(world, false);
            floor.transform.position = new Vector3(0f, -0.1f, 6f); floor.transform.localScale = new Vector3(40f, 0.2f, 28f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = HeroProtoBuilder.Mat("Лаборатория пол", new Color(0.20f, 0.21f, 0.22f)); floor.isStatic = true;

            var lab = new GameObject("Лаборатория: клавиши 1…5").AddComponent<PfLab>();
            var stands = new System.Collections.Generic.List<PfLab.Stand>();
            const float z = 4f;
            {   // 1 ЧЕЛНОК: настил → челнок → настил
                float x = -13f; var s = new GameObject("Стенд 1").transform; s.SetParent(world, false);
                Deck("Стенд 1: настил А", x, x + DeckL, LowTop, z, s);
                float a = x + DeckL + Gap + CarL * 0.5f; var car = Shuttle(S1Car, a, LowTop, z, s);
                float b = a + Travel + CarL * 0.5f + Gap; Deck("Стенд 1: настил Б", b, b + DeckL, LowTop, z, s);
                Sign("1 челнок: ход 1.75 м, до 1.32 м/с, стоянка 3 с", new Vector3(a + Travel * 0.5f, 0f, z - 1.3f), decor);
                stands.Add(new PfLab.Stand { name = "челнок", support = car.transform, local = new Vector3(0f, Half, 0f), yaw = 0f });
            }
            {   // 2 ВЕРТУШКА: настил → вертушка
                float x = -6f; var s = new GameObject("Стенд 2").transform; s.SetParent(world, false);
                Deck("Стенд 2: настил", x, x + DeckL, LowTop, z, s);
                float c = x + DeckL + Gap + SpinL * 0.5f; var sp = Spinner(S2Spin, c, LowTop, z, s); sp.phase = MoveTime;      // начинает со стоянки, как челнок
                Sign("2 вертушка: шаги по 180° за 2.1 с, стоянка 3 с", new Vector3(c, 0f, z - 1.6f), decor);
                stands.Add(new PfLab.Stand { name = "вертушка", support = sp.transform, local = new Vector3(0.55f, Half, 0f), yaw = 0f });
            }
            {   // 3 ВВЕРХ-ВНИЗ: настил → вагонетка → верхний настил
                float x = -1f; var s = new GameObject("Стенд 3").transform; s.SetParent(world, false);
                Deck("Стенд 3: настил", x, x + DeckL, LowTop, z, s);
                float c = x + DeckL + Gap + CarL * 0.5f; var car = UpDown(S3Car, c, LowTop, z, s);
                float b = c + CarL * 0.5f + Gap; Deck("Стенд 3: верхний настил", b, b + DeckL, LowTop + Rise, z, s);
                Sign("3 вверх-вниз: ход 1.25 м, до 0.94 м/с, стоянка 3 с", new Vector3(c, 0f, z - 1.3f), decor);
                stands.Add(new PfLab.Stand { name = "вверх-вниз", support = car.transform, local = new Vector3(0f, Half, 0f), yaw = 0f });
            }
            {   // 4 ЛИНИЯ КАК НА ГОРЕ (по прямой): настил → челнок → вертушка → вверх-вниз → настил; та же синхронность
                float x = -5f, z4 = 10f, y0 = HighTop; var s = new GameObject("Стенд 4").transform; s.SetParent(world, false);
                var d0 = Deck(S4Deck, x, x + DeckL, y0, z4, s);
                float a1 = x + DeckL + Gap + CarL * 0.5f; Shuttle(S4Car, a1, y0 + 0.15f, z4, s);
                float p2 = a1 + Travel + CarL * 0.5f + Gap + SpinL * 0.5f; var sp = Spinner(S4Spin, p2, y0 + 0.3f, z4, s); sp.phase = MoveTime;
                float a3 = p2 + SpinL * 0.5f + Gap + CarL * 0.5f; UpDown(S4Up, a3, y0 + 0.45f, z4, s);
                float e = a3 + CarL * 0.5f + Gap; Deck(S4End, e, e + DeckL, y0 + 1.8f, z4, s);
                Sign("4 линия как на горе: настил → челнок → вертушка → вверх-вниз → настил", new Vector3(p2 - 1f, 0f, z4 - 1.6f), decor);
                stands.Add(new PfLab.Stand { name = "линия как на горе", support = d0, local = new Vector3(0f, Half, 0f), yaw = 90f });
            }
            {   // 5 ПЛОЩАДКА ↔ НАСТИЛ: длинный настил, вдоль него ездит челнок (на ступеньку 0.15 выше, как на горе)
                float x = 5f; var s = new GameObject("Стенд 5").transform; s.SetParent(world, false);
                var d = Deck(S5Deck, x, x + 3f, HighTop, z, s);
                Shuttle(S5Car, x + 0.6f, HighTop + 0.15f, z - DeckW * 0.5f - Gap - CarW * 0.5f, s, 180f);   // развёрнут: стойка подвески — с дальней от настила стороны
                Sign("5 площадка ↔ настил: челнок едет вдоль настила", new Vector3(x + 1.5f, 0f, z - 2.4f), decor);
                stands.Add(new PfLab.Stand { name = "настил у челнока", support = d, local = new Vector3(0f, Half, -0.15f), yaw = 180f });
            }
            stands.Add(new PfLab.Stand { name = "пол (клавиша 6)", support = null, local = Vector3.zero, yaw = 0f });
            lab.stands = stands.ToArray();
            Sign("ЛАБОРАТОРИЯ ПЛОЩАДОК — клавиши 1…5 ставят героя на стенд, 6 — на пол", new Vector3(0f, 0f, 1.2f), decor);

            // АЛЬПИНИСТ НА СПИНЕ (строка И): лежит справа от старта; F — на спину, потом клавиша стенда
            string climber = Climber(new Vector3(0.75f, 0f, 0.1f), 0f);
            Sign("альпинист: F — на спину, потом клавиша стенда", new Vector3(1.2f, 0f, -0.9f), decor);
            new GameObject("Забег (подписи, пауза)").AddComponent<PfRun>().coinsHud = false;

            var sun = new GameObject("Свет").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefab); if (!heroAsset) return "[PlatformLab] нет префаба героя " + HeroPrefab;
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
            hero.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            EditorSceneManager.SaveScene(scene, ScenePath);
            const string Unt = "Assets/Settings/HDRP/Scenes/Untitled_Atmosphere.asset", Own = "Assets/Settings/HDRP/Scenes/PlatformLab_Atmosphere.asset";
            if (AssetDatabase.LoadMainAssetAtPath(Unt) != null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(Own) != null) AssetDatabase.DeleteAsset(Own);
                AssetDatabase.MoveAsset(Unt, Own);
                AssetDatabase.SaveAssets();
            }
            return "[PlatformLab] сцена собрана: " + ScenePath + $" — 5 стендов, ход челнока {Travel} м за {MoveTime:F2} с; " + climber;
        }
    }
}
