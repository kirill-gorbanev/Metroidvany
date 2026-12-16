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

        void Awake()
        {
            Money = 0; Deliveries = 0;          // статика: после «начать заново» сцена новая
            PfBase.SolidProps(transform);       // предметы приёмной твёрдые
            if (!GetComponent<PfRobotBreak>()) gameObject.AddComponent<PfRobotBreak>();      // поломка робота при большом падении живёт рядом (в сцену руками не кладётся)
            if (!GetComponent<PfDemoEnd>()) gameObject.AddComponent<PfDemoEnd>();             // финальный экран не должен теряться при пересохранении сцены (ссылки — только из сцены)
            if (!GetComponent<PfOpening>()) gameObject.AddComponent<PfOpening>();             // начало игры, билд 2: закрытый вход, старт у камней, показ, метка цели (раньше обшивки: заглушка входа должна попасть в её список)
            if (!GetComponent<PfShopShell>()) gameObject.AddComponent<PfShopShell>();         // стены и крыша не заслоняют героя камере внутри и в дверях
            if (!GetComponent<PfRunLog>()) gameObject.AddComponent<PfRunLog>();               // журнал забега: где игрок был и на чём закрыл игру (совет с DTF 16.12)
            if (!GetComponent<PfSettings>()) gameObject.AddComponent<PfSettings>();           // настройки игрока: ограничение кадров, замер и автовыбор качества, облака, снег, громкости
            if (!GetComponent<PfDebugArgs>()) gameObject.AddComponent<PfDebugArgs>();         // отладочные аргументы командной строки сборки (без аргумента ничего не делает)
        }

        /// <summary>САМОПРОВЕРКА при старте сцены (автор 13.12: «пропал триггер победы — ничего не случилось»): всё, без чего сдачи не будет, — в Player.log ошибкой.</summary>
        void Start()
        {
            int bad = 0; void Err(string m) { bad++; Debug.LogError("[Приёмная] САМОПРОВЕРКА: " + m); }
            if (dropoffs == null || dropoffs.Length == 0) Err("нет мест сдачи (dropoffs пуст)");
            else foreach (var d in dropoffs)
            {
                if (d == null) { Err("пустая запись места сдачи"); continue; }
                if (!d.zone) Err($"у места «{d.name}» нет зоны (BoxCollider)"); else if (!d.zone.isTrigger) Err($"зона «{d.name}» не триггер");
                if (!d.price) Err($"у места «{d.name}» нет цены (PfBodyPrice)"); else if (d.price.amount <= 0) Err($"цена места «{d.name}» не больше нуля");
            }
            if (!FindAnyObjectByType<PfClimber>()) Err("в сцене нет альпиниста (PfClimber)");
            var end = GetComponent<PfDemoEnd>();
            if (!end) Err("нет PfDemoEnd (финальный экран)");
            else { if (string.IsNullOrWhiteSpace(end.YoutubeUrl)) Err("PfDemoEnd: пустая ссылка YouTube (кнопка скрыта)"); if (string.IsNullOrWhiteSpace(end.DtfUrl)) Err("PfDemoEnd: пустая ссылка DTF (кнопка скрыта)"); }
            Debug.Log(bad == 0 ? $"[Приёмная] самопроверка пройдена: мест сдачи {dropoffs.Length}, финальный экран и ссылки на месте" : $"[Приёмная] самопроверка: проблем {bad}");
        }

        float nextDeadMsg;
        void FixedUpdate()
        {
            if (Delivered) return;
            var c = PfClimber.Live; if (!c) return;
            var hero = Arm2Hero.Live; bool onBack = c.Hooked && hero && hero.body;
            Dropoff hit = null;
            foreach (var d in dropoffs) if (d != null && (Inside(d.zone, c.Center) || (onBack && Inside(d.zone, hero.body.Rb.position)))) { hit = d; break; }   // тело на спине — зона считает и робота: вошёл с телом — сдал
            if (hit == null) return;
            if (!c.Alive)
            {
                // мёртвого не принимают, но и не тупик: сообщение, тело снимается и возвращается на свой уступ живым
                if (Time.time < nextDeadMsg) return;
                nextDeadMsg = Time.time + 4f; ReleaseGrip(c); PfRun.Say("За погибшего не платят — альпинист вернулся на уступ"); Debug.Log("[Приёмная] принесён мёртвый: не оплачен, тело возвращено на уступ"); c.Revive(); return;
            }
            Accept(c, hit);
        }

        static void ReleaseGrip(PfClimber c)
        {
            var hero = Arm2Hero.Live;
            // в руке: отпустить хват (предмет остаётся где был и дальше падает по физике)
            if (hero && hero.grip && hero.state.heldItem && hero.state.heldItem.GetComponentInParent<PfClimber>() == c) hero.grip.ReleaseItem();
        }

        static void ReleaseFromHero(PfClimber c)
        {
            ReleaseGrip(c);
            // на спине: снять крюк (дальше сам — рэгдолл падает и ложится)
            if (c.Hooked) c.Unhook(null);
        }

        void Accept(PfClimber c, Dropoff d)
        {
            ReleaseFromHero(c);
            DeliveredTo = string.IsNullOrEmpty(d.name) ? "место" : d.name; Deliveries++;
            Money += d.price ? d.price.amount : 0;
            Debug.Log($"[Приёмная] сдано: {DeliveredTo}, +{(d.price ? d.price.amount : 0)}, всего {Money}");
        }

        void OnGUI()
        {
            // подсказка у приёмной (автор 13.12: «на билде финал не наступил» — игрок не понимал, что делать): пока груз жив и на спине и робот рядом — куда нести
            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
            var c = PfClimber.Live; var hero = Arm2Hero.Live;
            bool want = !Delivered && c && c.Alive && c.Hooked && hero && hero.body && !Arm2Hero.Manual && (hero.body.Rb.position - transform.position).sqrMagnitude < 12f * 12f;
            float a = PfHints.Alpha(201, want);
            if (a > 0.003f) PfHints.Row(0f, true, PfHints.SlotHookY + 52f * PfHints.U, a, "на стол — лечение, к витрине — труп");
        }

        // «Деньги» рисует PfGauges (шильдик сверху слева, макет 2026-12-13)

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
