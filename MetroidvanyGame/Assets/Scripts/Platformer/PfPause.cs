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

        void Restart()
        {
            Resume(); PfRun.ResetAll();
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

        static readonly string[] DeviceNames = { "Слабое устройство", "Обычное" };
        static readonly int[] DeviceValues = { (int)Fortress.Rendering.MountainDevicePreset.Device.Weak, (int)Fortress.Rendering.MountainDevicePreset.Device.Normal };
        GUIStyle title, info, button, buttonOn, head, about, chip, chipOn;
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
            }
            var old = GUI.color; GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.85f);   // плотно: надписи с пола не должны спорить с меню
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = old;

            // всё меню — в виртуальных 1080 по высоте (u = H/1080): на любом экране одни пропорции (макет 2026-12-12)
            float u = Screen.height / 1080f; var oldM = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1f));
            float W = Screen.width / u, colL = 380f, colR = 560f, gap = 48f, left = (W - (colL + gap + colR)) * 0.5f, top = 150f;
            GUI.Label(new Rect(0, top, W, 50), "Пауза", title);
            float y = top + 78f; bool busy = pending != After.None;
            GUI.Label(new Rect(left, y, colL, 30), "Время " + PfRun.Clock(PfRun.RunTime) + (PfRun.CoinsTotal > 0 ? $"   Монеты {PfRun.Coins} / {PfRun.CoinsTotal}" : ""), info); y += 50f;
            GUI.enabled = !busy;
            float w = colL, h = 52f;
            if (GUI.Button(new Rect(left, y, w, h), "Продолжить", button)) pending = After.Resume; y += h + 12f;
            string back = PfRun.Last ? "Вернуться на отметку: " + PfRun.Last.title : "Вернуться на старт";
            if (GUI.Button(new Rect(left, y, w, h), back, button)) pending = After.Return; y += h + 12f;
            if (GUI.Button(new Rect(left, y, w, h), "Начать заново", button)) Restart(); y += h + 12f;
            if (GUI.Button(new Rect(left, y, w, h), "Выход", button)) Quit();

            // УПРАВЛЕНИЕ (вместо F1 / F3 на экране): схема и ощущение — выбор сразу применяется и запоминается (PlayerPrefs, как и раньше)
            if (!tuning) { var hero = Arm2Hero.Live; if (hero) tuning = hero.GetComponentInChildren<Arm2Tuning>(true); }
            float x = left + colL + gap; y = top + 78f;
            GUI.Label(new Rect(x, y, colR, 32), "Управление", head); y += 38f;
            GUI.Label(new Rect(x, y, colR, 26), "Схема", about); y += 28f;
            for (int i = 0; i < Arm2Scheme.Names.Length; i++, y += 38f)
            {
                bool cur = i == Arm2Scheme.Current;
                if (GUI.Button(new Rect(x, y, colR, 34), (cur ? "●  " : "    ") + Arm2Scheme.Names[i], cur ? chipOn : chip) && !cur) Arm2Scheme.Select(i);
            }
            GUI.Label(new Rect(x, y, colR, 82), Arm2Scheme.About[Arm2Scheme.Current], about); y += 90f;
            if (tuning)
            {
                GUI.Label(new Rect(x, y, colR, 26), "Ощущение", about); y += 28f;
                for (int i = 0; i < Arm2Tuning.Variants.Length; i++, y += 38f)
                {
                    bool cur = i == tuning.Current;
                    if (GUI.Button(new Rect(x, y, colR, 34), (cur ? "●  " : "    ") + Arm2Tuning.Variants[i].name, cur ? chipOn : chip) && !cur) tuning.Apply(i);
                }
            }
            // ГРАФИКА (Гора 01): пресет устройства — сразу применяется и запоминается
            var dev = Fortress.Rendering.MountainDevicePreset.Live;
            if (dev)
            {
                y += 8f; GUI.Label(new Rect(x, y, colR, 26), "Графика", about); y += 28f;
                for (int i = 0; i < DeviceNames.Length; i++, y += 38f)
                {
                    var d = (Fortress.Rendering.MountainDevicePreset.Device)DeviceValues[i]; bool cur = dev.device == d;
                    if (GUI.Button(new Rect(x, y, colR, 34), (cur ? "●  " : "    ") + DeviceNames[i], cur ? chipOn : chip) && !cur) dev.Select(d);
                }
            }
            GUI.enabled = true; GUI.matrix = oldM;
        }
    }
}
