using Fortress.Hero.Arm2;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fortress.Platformer
{
    /// <summary>ФИНИШ уровня «Платформер 01» (2026-11-28; автор: «„автоплита“ — просто триггер финиша»). Центр тела над плитой —
    /// забег окончен: время стоит, на экране итоги (время, монеты, стрелы, лазеры, страж, возвраты к отметке) и «Ещё раз» / «Выход».
    /// Своего коллайдера-триггера нет — проверка по центру тела, как у плит и досок. Пока на IMGUI, как пауза и строки в углу.</summary>
    [DefaultExecutionOrder(-60)]
    public class PfFinish : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.6f, 1.6f);
        public static bool Done { get; private set; }
        public static PfFinish Live { get; private set; }
        void Awake() { Live = this; }
        public static float FinalTime { get; private set; }
        static bool tookManual;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Done = false; FinalTime = 0f; }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public bool Over(Vector3 p) { Vector3 l = transform.InverseTransformPoint(p); return Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.z) < size.y * 0.5f && l.y > -0.05f && l.y < 0.4f; }

        public void FixedStep(float dt)
        {
            if (Done) return;
            var h = Arm2Hero.Live; if (!h || !h.body) return;
            if (!Over(h.body.Rb.position)) return;
            Done = true; FinalTime = PfRun.RunTime;
            if (!Arm2Hero.Manual) { Arm2Hero.Manual = true; tookManual = true; }   // герой замер: клик по кнопкам — не хват
        }

        public static void ResetFinish() { Done = false; FinalTime = 0f; if (tookManual) { Arm2Hero.Manual = false; tookManual = false; } }

        GUIStyle title, line, button;
        void OnGUI()
        {
            if (!Done) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.3f) } };
                line = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
                button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            }
            var old = GUI.color; GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.8f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = old;
            float y = Screen.height * 0.2f, w = 360f, x = (Screen.width - w) * 0.5f;
            GUI.Label(new Rect(0, y, Screen.width, 56), "Финиш!", title); y += 70f;
            string[] rows =
            {
                $"Время  {PfRun.Clock(FinalTime)}",
                $"Монеты  {PfRun.Coins} / {PfRun.CoinsTotal}",
                $"Стрелы попали  {PfRun.Hits}    Лазер отбросил  {PfRun.Burns}",
                $"Страж поймал  {PfRun.Catches}    Батуты  {PfRun.Bounces}",
                $"Назад к отметке  {PfRun.Returns}",
            };
            foreach (var r in rows) { GUI.Label(new Rect(0, y, Screen.width, 32), r, line); y += 34f; }
            y += 24f;
            // кнопки — по отпусканию ЛКМ (как в паузе): нажатие не уходит в хват
            if (GUI.Button(new Rect(x, y, w, 52), "Ещё раз", button)) Restart(); y += 64f;
            if (GUI.Button(new Rect(x, y, w, 52), "Выход", button))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        static void Restart()
        {
            PfRun.ResetAll(); ResetFinish();
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
