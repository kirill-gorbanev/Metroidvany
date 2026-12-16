using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>НАСТРОЙКИ ОЩУЩЕНИЯ «Горы 01» — числа, которые автор крутит сам в Inspector (файл Assets/Resources/PfTuning.asset), вместо слов.
    /// Сюда идёт всё, что нельзя проверить «да/нет»: расстояния, времена, плавность. Код читает только отсюда, копий чисел в коде нет.
    /// Файла нет — берутся значения по умолчанию из этого класса.</summary>
    [CreateAssetMenu(menuName = "Fortress/Pf Tuning", fileName = "PfTuning")]
    public class PfTuning : ScriptableObject
    {
        [Header("Старт")]
        [Tooltip("Сколько метров склона (по горизонтали) остаётся от старта до флажка «Начало тропы». 0 — старт внизу, у первых камней, как в билде 2.")]
        [Range(0f, 14f)] public float startSlopeLeft = 0f;
        [Tooltip("Старт внизу: сколько метров от тела робота до первого камня по ходу (первый камень дорожки). Отметка «Старт» (возврат по R) стоит там же.")]
        [Range(0.3f, 3.3f)] public float startGap = 0.5f;
        [Tooltip("Старт внизу: наибольший уклон, на котором робот стоит сам, градусы. Старт — последняя такая точка по ходу к камням.")]
        [Range(5f, 30f)] public float startMaxSlope = 15f;
        [Tooltip("Дорожка камней-зацепов от старта до поля камней (копии соседних камней). Выключить — между стартом и полем голая земля.")]
        public bool startRockTrail = true;
        [Tooltip("Префабы камня-зацепа для дорожки (Assets/Location/Mountain/Prefabs/GrabRock_Stone*).")]
        public GameObject[] grabRockPrefabs;
        [Tooltip("Шаг камней в дорожке, м.")]
        [Range(0.3f, 0.8f)] public float startRockStep = 0.45f;

        [Header("Лента: дверь приёмной → старт → камни")]
        [Tooltip("Лента от двери приёмной через старт до первых камней. Без альпиниста везёт к камням, с ним — к двери. Снять — ленты нет, к полю ведёт дорожка камней.")]
        public bool startBelt = true;
        [Tooltip("Сколько секунд лента стоит после показа, прежде чем поехать.")]
        [Range(0f, 10f)] public float beltStartDelay = 3f;
        [Tooltip("Скорость ленты к камням, м/с.")]
        [Range(0.1f, 2f)] public float beltSpeed = 0.6f;
        [Tooltip("Скорость ленты обратно к двери, когда альпинист на спине, м/с.")]
        [Range(0.1f, 3f)] public float beltSpeedBack = 1.2f;
        [Tooltip("Ширина ленты, м.")]
        [Range(0.8f, 2.4f)] public float beltWidth = 1.4f;

        [Header("Музыка")]
        [Tooltip("Играет одна дорожка: внизу одна, наверху другая, без слоёв поверх. Снять — слои движения и напряжения звучат вместе с ней, как в билде 2.")]
        public bool musicOneTrack = true;
        [Tooltip("Срез басов музыки, Гц: всё ниже этой частоты не играет. Было 160.")]
        [Range(60f, 600f)] public float musicBassCut = 350f;

        [Header("Метка цели («альпинист N м»)")]
        [Tooltip("За сколько секунд метка догоняет своё место на экране. 0 — без сглаживания, прибита к цели. Больше — плавнее и ленивее.")]
        [Range(0f, 2f)] public float markFollowTime = 0.35f;
        [Tooltip("Пока место метки сдвинулось меньше чем на столько пикселей, метка стоит.")]
        [Range(0f, 40f)] public float markDeadZone = 8f;

        [Header("Приёмная")]
        [Tooltip("Обшивка приёмной перестаёт рисоваться между камерой и роботом, только когда робот внутри дома. Это запас наружу от пола, м: 0 — по краю пола, меньше нуля — центр робота должен зайти внутрь на столько.")]
        [Range(-1f, 2f)] public float shellHideMargin = -0.25f;

        static PfTuning live;
        public static PfTuning Live => live ? live : (live = Resources.Load<PfTuning>("PfTuning") ?? CreateInstance<PfTuning>());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { live = null; }
    }
}
