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

        GUIStyle title, info, button;
        void OnGUI()
        {
            if (!Paused) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
                info = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.3f) } };
                button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            }
            var old = GUI.color; GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.85f);   // плотно: надписи с пола не должны спорить с меню
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = old;

            float w = 360f, h = 52f, x = (Screen.width - w) * 0.5f, y = Screen.height * 0.26f;
            GUI.Label(new Rect(0, y, Screen.width, 50), "Пауза", title); y += 58f;
            GUI.Label(new Rect(0, y, Screen.width, 30), $"Время {PfRun.Clock(PfRun.RunTime)}   Монеты {PfRun.Coins} / {PfRun.CoinsTotal}", info); y += 50f;
            bool busy = pending != After.None;
            GUI.enabled = !busy;
            if (GUI.Button(new Rect(x, y, w, h), "Продолжить", button)) pending = After.Resume; y += h + 12f;
            string back = PfRun.Last ? "Вернуться на отметку: " + PfRun.Last.title : "Вернуться на старт";
            if (GUI.Button(new Rect(x, y, w, h), back, button)) pending = After.Return; y += h + 12f;
            if (GUI.Button(new Rect(x, y, w, h), "Начать заново", button)) Restart(); y += h + 12f;
            if (GUI.Button(new Rect(x, y, w, h), "Выход", button)) Quit();
            GUI.enabled = true;
        }
    }
}
