using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПОЛОМКА РОБОТА (автор 12.12: «большое падение = поломка бота»; «сломался» = возврат к последнему флажку-сейву).
    /// Большое падение — тот же удар, что убивает альпиниста: скорость корпуса героя была не меньше порога (5.5 м/с) и за ~0.1 с упала вдвое.
    /// Удар читается снаружи (контроллер Arm2 и ввод не меняются). Через паузу «разглядеть» герой возвращается к последней отметке тем же
    /// путём, что клавиша R (PfRun.ReturnToCheckpoint: альпинист на спине едет с ним, строка «Назад к отметке» — прежняя). Без груза тоже.
    /// Растёт на приёмной (PfBodyShop.Awake), в сцену руками не кладётся.</summary>
    public class PfRobotBreak : MonoBehaviour
    {
        [Tooltip("Скорость корпуса при ударе, м/с (замер: обычная игра ≤ 2.5, большое падение ≥ 8)")] public float breakImpact = 5.5f;
        [Tooltip("Сколько секунд робот лежит после удара, прежде чем вернуться к отметке")] public float lieFor = 1.2f;
        public static int Breaks { get; private set; }
        public static float LastImpactSpeed { get; private set; }

        readonly float[] spd = new float[6]; int spdI; float returnAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Breaks = 0; LastImpactSpeed = 0f; }

        void FixedUpdate()
        {
            var h = Arm2Hero.Live; if (!h || !h.body) return;
            float v = h.body.Rb.linearVelocity.magnitude; spd[spdI++ % spd.Length] = v;
            if (returnAt >= 0f) return;
            float peak = 0f; foreach (var x in spd) peak = Mathf.Max(peak, x);
            if (peak >= breakImpact && v < peak * 0.5f) { LastImpactSpeed = peak; Breaks++; returnAt = Time.time + lieFor; }
        }

        void Update()
        {
            if (returnAt < 0f || Time.time < returnAt) return;
            returnAt = -1f; System.Array.Clear(spd, 0, spd.Length);
            PfRun.ReturnToCheckpoint();
            System.Array.Clear(spd, 0, spd.Length);
        }
    }
}
