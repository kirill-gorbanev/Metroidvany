using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЖУРНАЛ ЗАБЕГА, билд 2 (совет из комментариев DTF 16.12: вместо «напишите, докуда дошли» — узнать у каждого, на чём он закрыл игру).
    /// Ничего никуда не отправляет: считает по публичному состоянию и пишет итог в Player.log и в файл runs.txt в папке сохранений.
    /// На паузе и на финальном экране показывает короткий «код забега» — игрок может вставить его в комментарий, а автор прочитать, докуда тот дошёл:
    ///   B2-мм:сс-В(наибольшая высота, м)-К(секунд до первого хвата за камень)-Ф(флажков)-Р(возвратов)-П(поломок)-А(альпинист был на спине)-С(сдал)
    /// Ещё одно: после срыва больше чем на 4 м напоминает про возврат к отметке (игрок с DTF: «упал со второго чекпоинта на первый и вышел»).</summary>
    public class PfRunLog : MonoBehaviour
    {
        public const string Build = "B2";
        public static float ControlAt { get; private set; } = -1f;      // когда игроку отдали управление (после показа)
        public static float FirstGripAt { get; private set; } = -1f;    // первый хват за что угодно, с от ControlAt
        public static float FirstRockAt { get; private set; } = -1f;    // первый хват за камень-зацеп
        public static float MaxHeight { get; private set; }
        public static bool Carried { get; private set; }
        static readonly List<string> flags = new List<string>();
        static float startY, peakY; static int returnsSeen; static bool haveStart; static PfCheckpoint lastFlag; static Transform rocks; static bool written;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ControlAt = FirstGripAt = FirstRockAt = -1f; MaxHeight = 0f; Carried = false; flags.Clear(); haveStart = false; returnsSeen = 0; lastFlag = null; rocks = null; written = false; }

        public static string Code()
        {
            float t = PfRun.RunTime; var shop = FindAnyObjectByType<PfBodyShop>();
            return $"{Build}-{(int)(t / 60f):00}:{(int)(t % 60f):00}-В{Mathf.RoundToInt(MaxHeight)}-К{(FirstRockAt < 0f ? "нет" : Mathf.RoundToInt(FirstRockAt).ToString())}-Ф{flags.Count}-Р{PfRun.Returns}-П{PfRobotBreak.Breaks}-А{(Carried ? 1 : 0)}-С{(shop && shop.Delivered ? 1 : 0)}";
        }

        void Update()
        {
            var h = Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return;
            if (!PfOpening.Ready) return;
            float y = h.body.Rb.position.y;
            if (ControlAt < 0f) { if (Arm2Hero.Manual) return; ControlAt = Time.time; startY = peakY = y; haveStart = true; var r = GameObject.Find("Гора: камни-зацепы"); rocks = r ? r.transform : null; }
            if (!haveStart) return;
            MaxHeight = Mathf.Max(MaxHeight, y - startY);
            if (h.state.gripped)
            {
                if (FirstGripAt < 0f) FirstGripAt = Time.time - ControlAt;
                var gc = h.grip ? h.grip.GripCollider : null;
                if (FirstRockAt < 0f && gc && rocks && gc.transform.IsChildOf(rocks)) { FirstRockAt = Time.time - ControlAt; Debug.Log($"[Забег] первый хват за камень на {FirstRockAt:F1} с"); }
            }
            if (PfRun.Last && PfRun.Last != lastFlag) { lastFlag = PfRun.Last; if (!flags.Contains(lastFlag.name)) flags.Add(lastFlag.name); Debug.Log($"[Забег] флажок «{lastFlag.name}» на {PfRun.Clock(PfRun.RunTime)}"); }
            var c = PfClimber.Live; if (c && c.Hooked && !Carried) { Carried = true; Debug.Log($"[Забег] альпинист на спине на {PfRun.Clock(PfRun.RunTime)}"); }
            // срыв: потерял больше 4 м от недавней высшей точки — напомнить про возврат
            if (PfRun.Returns != returnsSeen) { returnsSeen = PfRun.Returns; peakY = y; }      // возврат к отметке — не срыв
            if (y > peakY) peakY = y;
            else if (peakY - y > 4f)
            {
                Debug.Log($"[Забег] срыв на {peakY - y:F1} м, высота {y - startY:F1} м, время {PfRun.Clock(PfRun.RunTime)}");
                peakY = y;
                if (!Arm2Hero.Manual) PfRun.Say(PfRun.Last ? "R: вернуться к отметке" : "R: вернуться к старту");
            }
        }

        static void Write(string why)
        {
            if (written || ControlAt < 0f) return; written = true;
            string line = $"{System.DateTime.Now:yyyy-MM-dd HH:mm} {Code()} закрыто: {why}; первый хват {(FirstGripAt < 0f ? "нет" : FirstGripAt.ToString("F1") + " с")}; флажки: {(flags.Count > 0 ? string.Join(", ", flags) : "нет")}";
            Debug.Log("[Забег] ИТОГ " + line);
            try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.persistentDataPath, "runs.txt"), line + "\n"); } catch (System.Exception e) { Debug.Log("[Забег] файл не записан: " + e.Message); }
        }

        void OnApplicationQuit() { Write(PfDemoEnd.Ended ? "после финала" : PfPause.Paused ? "из паузы" : "в игре"); }
        void OnDestroy() { Write("сцена закрыта"); }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || ControlAt < 0f) return;
            bool show = PfPause.Paused || PfDemoEnd.Ended;
            float a = PfHints.Alpha(221, show);
            if (a <= 0.003f) return;
            GUI.depth = -200;
            PfHints.Row(0f, true, Screen.height - 96f * PfHints.U, a, PfText.T("код забега ") + Code() + PfText.T("  напиши его в комментарии"));
        }
    }
}
