using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПРИЁМНАЯ ТЕЛ — домик с окном-витриной (автор 2026-12-12: «в него надо будет сгружать тело, живое или мёртвое»).
    /// Зона (коробка перед окном) — по центру тела альпиниста, не по герою: тело на спине или в руке героя, оказавшееся в зоне, снимается
    /// обычной физикой (крюк отпускается, хват кисти отпускается — тело падает и лежит), и счёт героя растёт на цену из PfBodyPrice.
    /// Принимает только ЖИВОГО альпиниста (автор 12.12): погибший при большом падении тело сдать нельзя. Мест сдачи несколько (автор 12.12: «стол — на лечение или сдать труп»): куда тело принесли, ту цену и платят; платит один раз за приёмную. Пустая зона (герой без тела) ничего не делает. Телепортов и подсказок нет — только число денег на экране.</summary>
    public class PfBodyShop : MonoBehaviour
    {
        /// <summary>Место сдачи: зона (триггер-коробка), название для настройки и цена из PfBodyPrice.</summary>
        [System.Serializable]
        public class Dropoff
        {
            public string name;
            [Tooltip("Зона сдачи: коробка (триггер); считается центр тела альпиниста")]
            public BoxCollider zone;
            public PfBodyPrice price;
        }
        public Dropoff[] dropoffs = new Dropoff[0];

        /// <summary>Деньги героя за забег.</summary>
        public static int Money { get; private set; }
        public static int Deliveries { get; private set; }
        /// <summary>Куда сдали (название места) — для проверки и следующих кусков; пусто, пока не сдали.</summary>
        public string DeliveredTo { get; private set; } = "";
        public bool Delivered => DeliveredTo != "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Money = 0; Deliveries = 0; }

        public static bool Inside(BoxCollider zone, Vector3 world)
        {
            if (!zone) return false;
            Vector3 l = zone.transform.InverseTransformPoint(world) - zone.center, h = zone.size * 0.5f;
            return Mathf.Abs(l.x) <= h.x && Mathf.Abs(l.y) <= h.y && Mathf.Abs(l.z) <= h.z;
        }

        void Awake() { if (!GetComponent<PfRobotBreak>()) gameObject.AddComponent<PfRobotBreak>(); }      // поломка робота при большом падении живёт рядом (в сцену руками не кладётся)

        void FixedUpdate()
        {
            if (Delivered) return;
            var c = PfClimber.Live; if (!c || !c.Alive) return;       // мёртвого медпункт не принимает: денег нет, экран не запускается
            foreach (var d in dropoffs) if (d != null && Inside(d.zone, c.Center)) { Accept(c, d); return; }
        }

        void Accept(PfClimber c, Dropoff d)
        {
            var hero = Arm2Hero.Live;
            // в руке: отпустить хват (предмет остаётся где был и дальше падает по физике)
            if (hero && hero.grip && hero.state.heldItem && hero.state.heldItem.GetComponentInParent<PfClimber>() == c) hero.grip.ReleaseItem();
            // на спине: снять крюк (дальше сам — рэгдолл падает и ложится)
            if (c.Hooked) c.Unhook(null);
            DeliveredTo = string.IsNullOrEmpty(d.name) ? "место" : d.name; Deliveries++;
            Money += d.price ? d.price.amount : 0;
        }

        GUIStyle style;
        int moneyShown = -1; string moneyText;
        void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.3f) } };
            if (Money != moneyShown || moneyText == null) { moneyShown = Money; moneyText = "Деньги " + Money; }   // строка — только при смене суммы
            GUI.Label(new Rect(16, 12, 320, 34), moneyText, style);
        }

        void OnDrawGizmosSelected()
        {
            foreach (var d in dropoffs)
            {
                if (d == null || !d.zone) continue;
                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f); Gizmos.matrix = d.zone.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(d.zone.center, d.zone.size);
            }
        }
    }
}
