using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortress.Hero.Arm2
{
    /// <summary>ПОЛЗУНКИ НАСТРОЙКИ В ИГРЕ (инструмент). F1 — окно: все поля с [Arm2Tune] у блоков героя (жёсткость, массы, шаг
    /// физики, скорости). Меняются прямо в Play; «Сохранить в префаб» пишет числа в префаб героя.
    /// Автор: «ощущение настраивает автор сам, не дожидаясь правок». Сам ничего не двигает.</summary>
    public class Arm2Tuning : MonoBehaviour
    {
        public bool show;
        [Tooltip("Префаб героя, куда кнопка «Сохранить в префаб» пишет числа (ставит сборщик).")]
        public string prefabPath;
        struct Row { public MonoBehaviour owner; public FieldInfo field; public Arm2TuneAttribute at; }
        readonly List<Row> rows = new List<Row>();
        Vector2 scroll; string note = "";

        // ---------- ВАРИАНТЫ УПРАВЛЕНИЯ (автор 2026-11-29: «собери 3–5 вариантов настроек… в F1 — не все параметры, а только кнопка
        // вариант 1 2 3 и микроописание») ----------
        // Вариант — набор МНОЖИТЕЛЕЙ к числам героя, какими они были на старте сцены (то есть к префабу): «как сейчас» = всё × 1.
        // Меняются только числа ввода и ощущения (чувствительность жестов, сила и мягкость тяги, скорость кисти, камера);
        // правила (зоны, пороги, хват) не трогаются. Выбранный вариант запоминается между запусками (PlayerPrefs).
        public struct Mul { public string type, field; public float k; public Mul(string t, string f, float k) { type = t; field = f; this.k = k; } }
        public class Variant { public string name, about; public Mul[] muls; }
        public static readonly Variant[] Variants =
        {
            new Variant { name = "Как сейчас", about = "Числа из префаба, без изменений. Точка отсчёта. С 29.11 это бывший «Лёгкий поворот» (поворот вдвое чувствительнее) — автор сохранил его как базу.", muls = new Mul[0] },
            new Variant { name = "Сильный", about = "Тот же жест мыши двигает тело в 1,6 раза дальше, кисть летает быстрее. Меньше водить мышью.",
                muls = new[] { new Mul("Arm2Intent", "pullGain", 1.6f), new Mul("Arm2Intent", "hangMetersPerPx", 1.5f), new Mul("Arm2Arm", "maxSpeed", 1.25f) } },      // силу тяги не трогаем: при × 1.3 тело вдавливалось в преграду на 6,8 мм (порог 5)
            new Variant { name = "Слабый, точный", about = "Жест двигает тело на 0,6 от обычного; кисть медленнее и мягче. Больше водить мышью, зато легко попадать и подползать по чуть-чуть.",
                muls = new[] { new Mul("Arm2Intent", "pullGain", 0.6f), new Mul("Arm2Intent", "hangMetersPerPx", 0.7f), new Mul("Arm2Arm", "pullForce", 0.85f), new Mul("Arm2Arm", "maxSpeed", 0.75f), new Mul("Arm2Arm", "ghostSmooth", 1.6f) } },
            new Variant { name = "Тяжёлый, плавный", about = "Всё мягче и с весом: тяга вязче, кисть разгоняется и тормозит плавно, поворот спокойнее, камера догоняет медленнее.",
                muls = new[] { new Mul("Arm2Arm", "pullDamping", 1.6f), new Mul("Arm2Arm", "ghostSmooth", 2f), new Mul("Arm2Arm", "maxSpeed", 0.8f), new Mul("Arm2Intent", "turnSensitivity", 0.7f), new Mul("Arm2Camera", "follow", 0.7f) } },
            new Variant { name = "Резкий", about = "Всё быстрее и отзывчивее: кисть резче и быстрее, тяга в 1,3 раза чувствительнее, камера догоняет быстрее.",
                muls = new[] { new Mul("Arm2Arm", "ghostSmooth", 0.5f), new Mul("Arm2Arm", "maxSpeed", 1.4f), new Mul("Arm2Arm", "stiffness", 1.4f), new Mul("Arm2Arm", "damping", 1.2f), new Mul("Arm2Intent", "pullGain", 1.3f), new Mul("Arm2Camera", "follow", 1.5f) } },
        };
        const string PrefKey = "Arm2.Variant2";      // «2»: список вариантов сменился 29.11 — старый выбор не переносится
        /// <summary>Какой вариант сейчас применён (0 — «как сейчас»).</summary>
        public int Current { get; private set; }
        public bool allSliders;
        float[] baseline;

        void Start()
        {
            Collect();
            baseline = new float[rows.Count];
            for (int i = 0; i < rows.Count; i++) baseline[i] = (float)rows[i].field.GetValue(rows[i].owner);
            Apply(Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, Variants.Length - 1), false);
        }

        /// <summary>Применить вариант: числа старта × множители варианта. remember — запомнить выбор между запусками.</summary>
        public void Apply(int index, bool remember = true)
        {
            if (baseline == null || index < 0 || index >= Variants.Length) return;
            var v = Variants[index];
            var touched = new HashSet<MonoBehaviour>();
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i]; if (!r.owner) continue;
                float k = 1f; string tn = r.owner.GetType().Name;
                foreach (var m in v.muls) if (m.type == tn && m.field == r.field.Name) k = m.k;
                float nv = Mathf.Clamp(baseline[i] * k, r.at.min, r.at.max);
                if (!Mathf.Approximately(nv, (float)r.field.GetValue(r.owner))) { r.field.SetValue(r.owner, nv); touched.Add(r.owner); }
            }
            foreach (var mb in touched) if (mb is IArm2Tunable t) t.ApplyTuning();
            Current = index;
            if (remember) { PlayerPrefs.SetInt(PrefKey, index); PlayerPrefs.Save(); }
        }

        Vector2 scrollAll;
        /// <summary>Ползунок настройки схемы: подпись, значение, границы. Возвращает новое значение.</summary>
        static float SchemeSlider(string label, float v, float min, float max, string unit)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Space(18f); GUILayout.Label(label, GUILayout.Width(190f));
            float nv = GUILayout.HorizontalSlider(v, min, max, GUILayout.Width(140f));
            GUILayout.Label(nv.ToString(max >= 10f ? "F0" : "F2") + " " + unit, GUILayout.Width(80f));
            GUILayout.EndHorizontal();
            return nv;
        }
        /// <summary>Настройки выбранной схемы — прямо под ней. Числа схем запоминаются между запусками; числа героя (скорость руки,
        /// поворот) действуют до конца запуска — чтобы оставить насовсем, «все ползунки» → «Сохранить в префаб».</summary>
        void SchemeSettings(int i)
        {
            var hero = GetComponent<Arm2Hero>(); if (!hero) hero = GetComponentInParent<Arm2Hero>();
            var it = hero ? hero.intent : null; var au = hero ? hero.auto : null; var cam = hero ? hero.cam : null;
            if (i == 0 && it)
            {
                it.pullGain = SchemeSlider("жест: сила тяги", it.pullGain, 0.2f, 3f, "×");
                it.turnSensitivity = SchemeSlider("жест: поворот", it.turnSensitivity, 0.1f, 1.5f, "×");
            }
            else if (i == 1)
            {
                float v = SchemeSlider("скорость тяги", Arm2Scheme.holdSpeed, 0.2f, 2.5f, "м/с");
                if (!Mathf.Approximately(v, Arm2Scheme.holdSpeed)) { Arm2Scheme.holdSpeed = v; Arm2Scheme.SaveNumbers(); }
                if (it) it.turnSensitivity = SchemeSlider("поворот мышью вбок", it.turnSensitivity, 0.1f, 1.5f, "×");
            }
            else if (i == 2)
            {
                float v = SchemeSlider("скорость подтяга", Arm2Scheme.clickSpeed, 0.3f, 3f, "м/с");
                if (!Mathf.Approximately(v, Arm2Scheme.clickSpeed)) { Arm2Scheme.clickSpeed = v; Arm2Scheme.SaveNumbers(); }
            }
            else if ((i == 3 || i == 4) && au)
            {
                au.speed = SchemeSlider("скорость хода", au.speed, 0.2f, 3f, "м/с");
                au.turn = SchemeSlider(i == 3 ? "поворот на A / D" : "поворот на полном стике", au.turn, 0f, 240f, "°/с");
                if (i == 4)
                {
                    au.stickRange = SchemeSlider("полный поворот на", au.stickRange, 40f, 500f, "px");
                    au.margin = SchemeSlider("нажатие дальше руки на", au.margin, 0.05f, 1f, "м");
                }
            }
            if (cam) cam.pitch = SchemeSlider("камера: наклон", cam.pitch, cam.minPitch, cam.maxPitch, "°");
        }

        void Collect()
        {
            rows.Clear();
            foreach (var mb in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!mb) continue;
                foreach (var f in mb.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    var at = f.GetCustomAttribute<Arm2TuneAttribute>();
                    if (at != null && f.FieldType == typeof(float)) rows.Add(new Row { owner = mb, field = f, at = at });
                }
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) show = !show;
            if (kb != null && kb.f3Key.wasPressedThisFrame && !Arm2Hero.Manual) Arm2Scheme.Select((Arm2Scheme.Current + 1) % Arm2Scheme.Names.Length);   // F3 — следующая схема
        }

        int hintScheme = -1, hintFeel = -1; string hintText;
        void OnGUI()
        {
            if (!show)
            {   // строка подсказки — только при смене схемы или ощущения, не каждый кадр
                if (hintScheme != Arm2Scheme.Current || hintFeel != Current || hintText == null)
                { hintScheme = Arm2Scheme.Current; hintFeel = Current; hintText = $"F1 — управление (схема {Arm2Scheme.Current + 1} — {Arm2Scheme.Names[Arm2Scheme.Current]}; ощущение {Current + 1} — {Variants[Current].name})   F3 — следующая схема   F9 — запись ввода"; }
                GUI.Label(new Rect(12f, 8f, 1100f, 22f), hintText); return;
            }
            float k = Mathf.Max(1f, Screen.height / 1080f);
            var old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            GUILayout.BeginArea(new Rect(10f, 10f, 460f, Screen.height / k - 20f), GUI.skin.box);
            var wrap = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 12 };
            var head = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            var on = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            var off = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft };
            scrollAll = GUILayout.BeginScrollView(scrollAll);
            // ---------- СХЕМЫ УПРАВЛЕНИЯ (Arm2Scheme): разные способы отдавать команды; у выбранной — её настройки ----------
            GUILayout.Label("СХЕМА УПРАВЛЕНИЯ — как отдаёшь команды (F3 — следующая, F1 — скрыть)", head);
            for (int i = 0; i < Arm2Scheme.Names.Length; i++)
            {
                bool cur = i == Arm2Scheme.Current;
                if (GUILayout.Button((cur ? "● " : "   ") + (i + 1) + " — " + Arm2Scheme.Names[i], cur ? on : off, GUILayout.Height(28f))) Arm2Scheme.Select(i);
                GUILayout.Label(Arm2Scheme.About[i], wrap);
                if (cur) SchemeSettings(i);
                GUILayout.Space(4f);
            }
            GUILayout.Space(8f);
            GUILayout.Label("ОЩУЩЕНИЕ — те же команды, другие числа", head);
            for (int i = 0; i < Variants.Length; i++)
            {
                if (GUILayout.Button((i == Current ? "● " : "   ") + (i + 1) + " — " + Variants[i].name, i == Current ? on : off, GUILayout.Height(28f))) { Apply(i); note = ""; }
                GUILayout.Label(Variants[i].about, wrap);
                GUILayout.Space(4f);
            }
            GUILayout.Space(6f);
            allSliders = GUILayout.Toggle(allSliders, " все ползунки (для разработки)");
            if (!allSliders) { GUILayout.EndScrollView(); GUILayout.EndArea(); GUI.matrix = old; return; }
            MonoBehaviour last = null;
            foreach (var r in rows)
            {
                if (!r.owner) continue;
                if (r.owner != last) { GUILayout.Space(6f); GUILayout.Label("— " + r.owner.GetType().Name); last = r.owner; }
                float v = (float)r.field.GetValue(r.owner);
                GUILayout.BeginHorizontal();
                GUILayout.Label(r.at.label, GUILayout.Width(210f));
                float nv = GUILayout.HorizontalSlider(v, r.at.min, r.at.max, GUILayout.Width(130f));
                GUILayout.Label(nv.ToString(nv < 1f ? "F3" : "F2"), GUILayout.Width(60f));
                GUILayout.EndHorizontal();
                if (!Mathf.Approximately(nv, v))
                {
                    r.field.SetValue(r.owner, nv);
                    if (r.owner is IArm2Tunable t) t.ApplyTuning();
                }
            }
#if UNITY_EDITOR
            if (GUILayout.Button("Сохранить в префаб")) note = SaveToPrefab();
#endif
            if (note.Length > 0) GUILayout.Label(note);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.matrix = old;
        }

#if UNITY_EDITOR
        /// <summary>Числа ползунков — в префаб героя (по типу блока и имени поля). Ссылки и прочие поля не трогает.</summary>
        public string SaveToPrefab()
        {
            string path = prefabPath;
            if (string.IsNullOrEmpty(path)) path = UnityEditor.PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameObject);
            if (string.IsNullOrEmpty(path) || !UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path)) return "префаб героя не найден";
            var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
            int n = 0;
            try
            {
                foreach (var r in rows)
                {
                    if (!r.owner) continue;
                    // блок в префабе — по пути в иерархии (у руки будет несколько блоков одного типа)
                    string rel = UnityEditor.AnimationUtility.CalculateTransformPath(r.owner.transform, transform);
                    var node = rel.Length == 0 ? root.transform : root.transform.Find(rel);
                    var dst = node ? node.GetComponent(r.owner.GetType()) : null;
                    if (!dst) continue;
                    r.field.SetValue(dst, r.field.GetValue(r.owner)); n++;
                }
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
            return $"сохранено в префаб: {n} чисел ({System.DateTime.Now:HH:mm:ss})";
        }
#endif
    }
}
