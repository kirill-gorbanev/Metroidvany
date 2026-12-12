using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПРИЁМНАЯ ТЕЛ — домик с окном-витриной (автор 2026-12-12: «в него надо будет сгружать тело, живое или мёртвое»).
    /// Зона (коробка перед окном) — по центру тела альпиниста, не по герою: тело на спине или в руке героя, оказавшееся в зоне, снимается
    /// обычной физикой (крюк отпускается, хват кисти отпускается — тело падает и лежит), и счёт героя растёт на цену из PfBodyPrice.
    /// Платит один раз за приёмную. Пустая зона (герой без тела) ничего не делает. Телепортов и подсказок нет — только число денег на экране.</summary>
    public class PfBodyShop : MonoBehaviour
    {
        public PfBodyPrice price;
        [Tooltip("Зона сдачи: коробка (триггер) перед витриной; считается центр тела альпиниста")]
        public BoxCollider zone;

        /// <summary>Деньги героя за забег.</summary>
        public static int Money { get; private set; }
        public static int Deliveries { get; private set; }
        public bool Delivered { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Money = 0; Deliveries = 0; }

        public bool Inside(Vector3 world)
        {
            if (!zone) return false;
            Vector3 l = zone.transform.InverseTransformPoint(world) - zone.center, h = zone.size * 0.5f;
            return Mathf.Abs(l.x) <= h.x && Mathf.Abs(l.y) <= h.y && Mathf.Abs(l.z) <= h.z;
        }

        void FixedUpdate()
        {
            if (Delivered) return;
            var c = PfClimber.Live; if (!c || !Inside(c.Center)) return;
            Accept(c);
        }

        void Accept(PfClimber c)
        {
            var hero = Arm2Hero.Live;
            // в руке: отпустить хват (предмет остаётся где был и дальше падает по физике)
            if (hero && hero.grip && hero.state.heldItem && hero.state.heldItem.GetComponentInParent<PfClimber>() == c) hero.grip.ReleaseItem();
            // на спине: снять крюк (дальше сам — рэгдолл падает и ложится)
            if (c.Hooked) c.Unhook(null);
            Delivered = true; Deliveries++;
            Money += price ? price.amount : 0;
        }

        GUIStyle style;
        void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.3f) } };
            GUI.Label(new Rect(16, 12, 320, 34), "Деньги " + Money, style);
        }

        void OnDrawGizmosSelected()
        {
            if (!zone) return;
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f); Gizmos.matrix = zone.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(zone.center, zone.size);
        }
    }
}
