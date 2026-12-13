using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПОЛОМКА РОБОТА (автор 12.12: «большое падение = поломка бота»; «сломался» = возврат к последнему флажку-сейву).
    /// Большое падение — тот же удар, что убивает альпиниста: скорость героя ВНИЗ была не меньше порога (5.0 м/с) и за ~0.1 с полная скорость упала вдвое (PfImpactReader).
    /// Удар читается снаружи (контроллер Arm2 и ввод не меняются). Через паузу «разглядеть» герой возвращается к последней отметке тем же
    /// путём, что клавиша R (PfRun.ReturnToCheckpoint: альпинист на спине едет с ним, строка «Назад к отметке» — прежняя). Без груза тоже.
    /// Растёт на приёмной (PfBodyShop.Awake), в сцену руками не кладётся.</summary>
    public class PfRobotBreak : MonoBehaviour
    {
        [Tooltip("Скорость падения ВНИЗ при ударе, м/с (замер: обычная игра ≤ 1.7 вниз; запись автора: падение с 1.3 м = 4.6 вниз)")] public float breakImpact = 4.0f;
        [Tooltip("То же по полной скорости, м/с (падение/съезд по крутому склону)")] public float breakImpactTotal = 4.3f;
        [Tooltip("Сколько секунд робот лежит после удара, прежде чем вернуться к отметке")] public float lieFor = 1.2f;
        public static int Breaks { get; private set; }
        public static float LastImpactSpeed { get; private set; }

        readonly PfImpactReader impact = new PfImpactReader(); float returnAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Breaks = 0; LastImpactSpeed = 0f; ignoreUntil = 0f; }

        static float ignoreUntil;
        /// <summary>Перенос героя (возврат, проверки) — не удар: пока не прошло seconds, удар не читается.</summary>
        public static void Ignore(float seconds) { ignoreUntil = Time.time + seconds; }

        void FixedUpdate()
        {
            var h = Arm2Hero.Live; if (!h || !h.body) return;
            if (Time.time < ignoreUntil) { impact.Clear(); return; }
            float hit = impact.Read(h.body.Rb, breakImpact, breakImpactTotal);
            if (hit <= 0f && impact.PeakTotal >= 3.0f && impact.NearMiss) Debug.Log($"[Падение] удар ниже порога: вниз {impact.PeakDown:F1}, полная {impact.PeakTotal:F1} м/с в {h.body.Rb.position:F1} (пороги {breakImpact:F1} / {breakImpactTotal:F1})");
            if (returnAt >= 0f || hit <= 0f) return;
            LastImpactSpeed = hit; Breaks++; returnAt = Time.time + lieFor; PfRun.Say("Робот сломан");
            Debug.Log($"[Падение] робот сломан: удар вниз {hit:F1} м/с в {h.body.Rb.position:F1}, возврат к сейву через {lieFor:F1} с");
        }

        void Update()
        {
            if (returnAt < 0f || Time.time < returnAt) return;
            returnAt = -1f; impact.Clear();
            PfRun.ReturnToCheckpoint();
            impact.Clear();
        }
    }
}
