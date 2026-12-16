using Fortress.Hero.Arm2;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Fortress.Platformer
{
    /// <summary>ПАУЗА уровня «Платформер 01» (2026-11-28; задание: «меню паузы: вернуться на отметку, начать заново, выход»).
    /// Esc — пауза: время и физика стоят (timeScale 0), герой не читает мышь (Arm2Hero.Manual — тот же флаг, что у бота;
    /// контроллер не правлю). Выход из паузы — только когда ЛКМ отпущена: иначе клик по кнопке стал бы хватом.
    /// Пока на IMGUI, как строки в углу; настоящий HUD и меню — отдельным куском.</summary>
    public class PfPause : MonoBehaviour
    {
        public static bool Paused { get; private set; }
        enum After { None, Resume, Return }
        After pending;

        void Update()
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            if (!Paused)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame && !Arm2Hero.Manual && !PfFinish.Done) Pause();
                return;
            }
            if (kb != null && kb.escapeKey.wasPressedThisFrame) pending = After.Resume;
            // применить, когда кнопка мыши отпущена — тогда первый кадр героя не увидит нажатия
            if (pending != After.None && (ms == null || !ms.leftButton.isPressed))
            {
                var what = pending; pending = After.None;
                Resume();
                if (what == After.Return) PfRun.ReturnToCheckpoint();
            }
        }

        void Pause() { Paused = true; Time.timeScale = 0f; Arm2Hero.Manual = true; }
        void Resume() { Paused = false; Time.timeScale = 1f; Arm2Hero.Manual = false; }

        void Restart() { RestartRun(); }

        /// <summary>Начать забег заново: сцена грузится снова. Общая для паузы и финального экрана (автор 16.12: «на финальном экране кнопка рестарта»).
        /// Статика классов уровня при загрузке сцены сама не обнуляется — её сбрасывают их Awake.</summary>
        public static void RestartRun()
        {
            Paused = false; Time.timeScale = 1f; Arm2Hero.Manual = false; PfRun.ResetAll();
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        void Quit()
        {
            Resume();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDisable() { if (Paused) Resume(); }

        GUIStyle title, info, button, buttonOn, head, about, chip, chipOn, tabOff, tabOn;
        Arm2Tuning tuning; Vector2 scroll;
        void OnGUI()
        {
            if (!Paused) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
                info = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.3f) } };
                button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
                head = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                about = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, normal = { textColor = new Color(0.85f, 0.88f, 0.9f) } };
                chip = new GUIStyle(GUI.skin.button) { fontSize = 20, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 8, 2, 2) };
                chipOn = new GUIStyle(chip) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.3f) }, hover = { textColor = new Color(1f, 0.85f, 0.3f) }, active = { textColor = new Color(1f, 0.85f, 0.3f) } };
                tabOff = new GUIStyle(GUI.skin.button) { fontSize = 20 };
                tabOn = new GUIStyle(tabOff) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.3f) }, hover = { textColor = new Color(1f, 0.85f, 0.3f) }, active = { textColor = new Color(1f, 0.85f, 0.3f) } };
            }
            var old = GUI.color; GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.85f);   // плотно: надписи с пола не должны спорить с меню
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = old;

            // всё меню — в виртуальных 1080 по высоте (u = H/1080): на любом экране одни пропорции (макет 2026-12-12)
            float u = Screen.height / 1080f; var oldM = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1f));
            float W = Screen.width / u, colL = 380f, colR = 560f, gap = 48f, left = (W - (colL + gap + colR)) * 0.5f, top = 150f;
            GUI.Label(new Rect(0, top, W, 50), PfText.T("Пауза"), title);
            float y = top + 78f; bool busy = pending != After.None;
            GUI.Label(new Rect(left, y, colL, 30), PfText.T("Время ") + PfRun.Clock(PfRun.RunTime) + (PfRun.CoinsTotal > 0 ? $"   Монеты {PfRun.Coins} / {PfRun.CoinsTotal}" : ""), info); y += 50f;
            GUI.enabled = !busy;
            float w = colL, h = 52f;
            if (GUI.Button(new Rect(left, y, w, h), PfText.T("Продолжить"), button)) pending = After.Resume; y += h + 12f;
            string back = PfRun.Last ? PfText.T("Вернуться на отметку: ") + PfText.T(PfRun.Last.title) : PfText.T("Вернуться на старт");
            if (GUI.Button(new Rect(left, y, w, h), back, button)) pending = After.Return; y += h + 12f;
            if (GUI.Button(new Rect(left, y, w, h), PfText.T("Начать заново"), button)) Restart(); y += h + 12f;
            if (GUI.Button(new Rect(left, y, w, h), PfText.T("Выход"), button)) Quit();

            // НАСТРОЙКИ — вкладки (автор 16.12: «в настройки не только управление, но и графику и оптимизацию… музыки и звуков… локализации»).
            // Выбор сразу применяется и запоминается (PlayerPrefs).
            if (!tuning) { var hero = Arm2Hero.Live; if (hero) tuning = hero.GetComponentInChildren<Arm2Tuning>(true); }
            float x = left + colL + gap; y = top + 78f;
            float tw = (colR - 3f * 8f) / 4f;
            for (int i = 0; i < Tabs.Length; i++)
                if (GUI.Button(new Rect(x + i * (tw + 8f), y, tw, 40f), PfText.T(Tabs[i]), i == tab ? tabOn : tabOff)) tab = i;
            y += 58f;
            if (tab == 0) TabControls(x, y, colR);
            else if (tab == 1) TabGraphics(x, y, colR);
            else if (tab == 2) TabSound(x, y, colR);
            else TabLanguage(x, y, colR);
            GUI.enabled = true; GUI.matrix = oldM;
        }

        static readonly string[] Tabs = { "Управление", "Графика", "Звук", "Язык" };
        int tab; float volM = -1f, volA, volS;

        /// <summary>Ряд выбора: подпись и кнопки в строку; возвращает нажатую или −1.</summary>
        int Choice(float x, ref float y, float w, string label, string[] opts, int cur)
        {
            GUI.Label(new Rect(x, y, w, 26), PfText.T(label), about); y += 30f;
            float bw = (w - (opts.Length - 1) * 8f) / opts.Length; int hit = -1;
            for (int i = 0; i < opts.Length; i++)
                if (GUI.Button(new Rect(x + i * (bw + 8f), y, bw, 38f), opts[i], i == cur ? tabOn : tabOff) && i != cur) hit = i;
            y += 52f; return hit;
        }

        void TabControls(float x, float y, float colR)
        {
            GUI.Label(new Rect(x, y, colR, 26), PfText.T("Схема"), about); y += 28f;
            for (int i = 0; i < Arm2Scheme.Names.Length; i++, y += 38f)
            {
                bool cur = i == Arm2Scheme.Current;
                if (GUI.Button(new Rect(x, y, colR, 34), (cur ? "●  " : "    ") + PfText.T(Arm2Scheme.Names[i]), cur ? chipOn : chip) && !cur) Arm2Scheme.Select(i);
            }
            GUI.Label(new Rect(x, y, colR, 82), PfText.T(Arm2Scheme.About[Arm2Scheme.Current]), about); y += 90f;
            if (!tuning) return;
            GUI.Label(new Rect(x, y, colR, 26), PfText.T("Ощущение"), about); y += 28f;
            for (int i = 0; i < Arm2Tuning.Variants.Length; i++, y += 38f)
            {
                bool cur = i == tuning.Current;
                if (GUI.Button(new Rect(x, y, colR, 34), (cur ? "●  " : "    ") + PfText.T(Arm2Tuning.Variants[i].name), cur ? chipOn : chip) && !cur) tuning.Apply(i);
            }
        }

        void TabGraphics(float x, float y, float colR)
        {
            var dev = Fortress.Rendering.MountainDevicePreset.Live; bool was = GUI.enabled; GUI.enabled = was && !PfSettings.BenchRunning;
            if (dev)
            {
                int q = Choice(x, ref y, colR, "Качество", new[] { PfText.T("Низкое"), PfText.T("Обычное") }, dev.device == Fortress.Rendering.MountainDevicePreset.Device.Weak ? 0 : 1);
                if (q >= 0) dev.Select(q == 0 ? Fortress.Rendering.MountainDevicePreset.Device.Weak : Fortress.Rendering.MountainDevicePreset.Device.Normal);
            }
            int f = Choice(x, ref y, colR, "Ограничение кадров", new[] { "30", "60", "120", PfText.T("Нет") }, System.Array.IndexOf(PfSettings.FpsChoices, PfSettings.FpsCap));
            if (f >= 0) PfSettings.SetFps(PfSettings.FpsChoices[f]);
            string[] onOff = { PfText.T("Вкл"), PfText.T("Выкл") };
            int c = Choice(x, ref y, colR, "Облака и мгла", onOff, PfSettings.Clouds ? 0 : 1); if (c >= 0) PfSettings.SetClouds(c == 0);
            int p = Choice(x, ref y, colR, "Снег и позёмка", onOff, PfSettings.Particles ? 0 : 1); if (p >= 0) PfSettings.SetParticles(p == 0);
            y += 8f;
            if (GUI.Button(new Rect(x, y, colR, 44f), PfText.T("Подобрать автоматически"), button) && PfSettings.Live) PfSettings.Live.RunBench();
            y += 54f; GUI.enabled = was;
            GUI.Label(new Rect(x, y, colR, 60f), PfSettings.BenchText(), about);
        }

        void TabSound(float x, float y, float colR)
        {
            if (volM < 0f) { volM = Fortress.Sound.MountainSound.MusicLevel; volA = Fortress.Sound.MountainSound.AmbienceLevel; volS = Fortress.Sound.MountainSound.SfxLevel; }
            float m = Slider(x, ref y, colR, "Музыка", volM), a = Slider(x, ref y, colR, "Окружение", volA), e = Slider(x, ref y, colR, "Эффекты", volS);
            if (m != volM || a != volA || e != volS) { volM = m; volA = a; volS = e; PfSettings.SetVolumes(m, a, e); volDirty = true; }
            var ms = Mouse.current; if (volDirty && (ms == null || !ms.leftButton.isPressed)) { PfSettings.SaveVolumes(); volDirty = false; }
        }
        bool volDirty;

        float Slider(float x, ref float y, float w, string label, float v)
        {
            GUI.Label(new Rect(x, y, w - 80f, 26), PfText.T(label), about); GUI.Label(new Rect(x + w - 80f, y, 80f, 26), Mathf.RoundToInt(v * 100f) + " %", about); y += 32f;
            v = GUI.HorizontalSlider(new Rect(x, y, w, 24f), v, 0f, 1f); y += 44f; return Mathf.Round(v * 20f) / 20f;
        }

        void TabLanguage(float x, float y, float colR)
        {
            float bw = (colR - 8f) * 0.5f;
            for (int i = 0; i < PfText.Names.Length; i++)
            {
                bool cur = i == PfText.Lang; var r = new Rect(x + (i % 2) * (bw + 8f), y + (i / 2) * 46f, bw, 38f);
                if (GUI.Button(r, (cur ? "●  " : "    ") + PfText.Names[i], cur ? chipOn : chip) && !cur) PfText.Select(i);
            }
        }
    }
}
