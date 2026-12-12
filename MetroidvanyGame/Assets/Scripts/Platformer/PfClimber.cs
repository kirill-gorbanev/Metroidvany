using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>АЛЬПИНИСТ НА СПИНЕ — отдельный блок рядом с контроллером героя (Arm2 не трогает).
    /// Автор: «сделай, чтоб альпиниста можно было цеплять на спину»; раньше — «join с пределом на оторваться и улететь».
    ///
    /// · Альпинист — настоящее тело (Rigidbody): лежит, его можно толкнуть.
    /// · ЗАЦЕПИТЬ: герой рядом (hookRange), клавиша F. Крюк подтягивает альпиниста на спину ПЛАВНО (без телепорта): сочленение
    ///   с пределом расстояния, предел сжимается со скоростью pullSpeed; поворот доводится моментом. Сел — жёсткое сочленение.
    /// · На спине он едет с героем; с телом и рукой героя не сталкивается (иначе рука била бы по нему), с миром — сталкивается:
    ///   можно зацепиться им за выступ.
    /// · ОТОРВАТЬСЯ: сила в сочленении выше breakForce (удар, рывок) — сочленение рвётся, альпинист улетает.
    /// · ОТЦЕПИТЬ: F ещё раз.</summary>
    public class PfClimber : MonoBehaviour
    {
        [Tooltip("Тело, которое крюк сажает на спину: таз рэгдолла (ClimberBuilder). Пусто — тело на этом же объекте (одна коробка).")]
        public Rigidbody root;
        [Tooltip("Насколько близко (по горизонтали, от центра тела героя до альпиниста) надо быть, чтобы зацепить, м.")]
        public float hookRange = 0.75f;
        [Tooltip("Предел сочленения, Н: выше — альпинист отрывается.")]
        public float breakForce = 3500f;
        [Tooltip("Скорость, с которой крюк подтягивает альпиниста на спину, м/с.")]
        public float pullSpeed = 0.7f;
        [Tooltip("Скорость доворота альпиниста к положению на спине, 1/с.")]
        public float turnRate = 6f;
        [Tooltip("Место на спине в осях тела героя: над телом.")]
        public Vector3 backSlot = new Vector3(0f, 0.25f, -0.03f);
        [Tooltip("Длинная ось альпиниста в его осях — вдоль X (иначе вдоль Z). Ставит сборщик по коробке.")]
        public bool longAlongX = true;

        public bool Hooked { get; private set; }
        public bool Seated { get; private set; }
        public int Breaks { get; private set; }
        /// <summary>Сила последнего срыва, Н, и сколько секунд он к тому моменту сидел на спине.</summary>
        public float LastBreakForce { get; private set; }
        public float LastBreakAfter { get; private set; }
        float seatedFor;
        /// <summary>Наибольшая сила в сочленении, пока сидит, Н — для подбора предела.</summary>
        public float PeakForce { get; private set; }
        public static PfClimber Live { get; private set; }

        Rigidbody rb, heroRb; ConfigurableJoint pull; FixedJoint seat; float limit, pullTime, collideAfter;
        Collider[] mine; readonly List<Collider> heroCols = new List<Collider>(); bool ignoring;

        void Awake()
        {
            rb = root ? root : GetComponent<Rigidbody>(); mine = GetComponentsInChildren<Collider>();
            SelfIgnored = IgnoreOverlaps(mine);
        }
        /// <summary>РЭГДОЛЛ: части, которые в позе покоя заходят друг в друга (голова и плечи в пуховике, бёдра между собой, грудь и бёдра),
        /// друг с другом не сталкиваются — иначе в первый же шаг их расталкивало бы и поза ломалась. Соседи по суставу и так не
        /// сталкиваются (enableCollision выкл.). Остальные пары — сталкиваются: рука не проходит сквозь ногу. Зовёт и сборщик (укладка).</summary>
        public static int IgnoreOverlaps(Collider[] cols)
        {
            int n = 0;
            for (int i = 0; i < cols.Length; i++)
                for (int k = i + 1; k < cols.Length; k++)
                {
                    var a = cols[i]; var b = cols[k]; if (!a || !b || a.attachedRigidbody == b.attachedRigidbody) continue;
                    if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _)) { Physics.IgnoreCollision(a, b, true); n++; }
                }
            return n;
        }
        /// <summary>Сколько пар частей рэгдолла друг с другом не сталкиваются (для замеров).</summary>
        public int SelfIgnored { get; private set; }
        void OnEnable() { Live = this; }
        void OnDisable() { if (Live == this) Live = null; }

        Rigidbody HeroBody() { var h = Arm2Hero.Live; return h && h.body ? h.body.Rb : null; }

        public bool InRange
        {
            get { var b = HeroBody(); if (!b) return false; Vector3 d = rb.worldCenterOfMass - b.position; d.y = 0f; return d.magnitude < hookRange && Mathf.Abs(rb.worldCenterOfMass.y - b.position.y) < 0.6f; }
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || Arm2Hero.Manual || Time.timeScale <= 0f || !kb.fKey.wasPressedThisFrame) return;
            if (Hooked) Unhook("Альпинист отцеплен"); else if (InRange) Hook();
        }

        void IgnoreHero(bool on)
        {
            if (on)
            {
                heroCols.Clear(); var h = Arm2Hero.Live; if (!h) return;
                heroCols.AddRange(h.GetComponentsInChildren<Collider>());
                int armLayer = LayerMask.NameToLayer("HeroArm");
                foreach (var c in FindObjectsByType<Collider>(FindObjectsInactive.Exclude))      // звенья руки — не дети героя
                    if ((armLayer >= 0 && c.gameObject.layer == armLayer) || c.attachedRigidbody == heroRb) if (!heroCols.Contains(c)) heroCols.Add(c);
            }
            foreach (var a in mine) foreach (var b in heroCols) if (a && b) Physics.IgnoreCollision(a, b, on);
            ignoring = on;
        }

        /// <summary>НА СПИНЕ альпинист для героя — часть его тела. Курсор и кисть героя не видят только то, что лежит внутри героя
        /// в иерархии; отдельное тело на спине заслоняло курсор — рука бралась за самого альпиниста, и герой тянул сам себя
        /// (замер: 6 жестов — 0.00 м). Поэтому, пока альпинист сидит, его коробка выключена, а вместо неё у тела героя висит
        /// такая же коробка-«груз»: с миром она сталкивается (за выступ зацепиться можно), рука и курсор проходят сквозь неё.
        /// Масса и сочленение с пределом — по-прежнему у настоящего тела альпиниста. Момент инерции и центр масс героя не меняются.</summary>
        GameObject load;
        void Carry(bool on)
        {
            if (on == (load != null)) return;
            if (on)
            {
                Vector3 it = heroRb.inertiaTensor, com = heroRb.centerOfMass; Quaternion ir = heroRb.inertiaTensorRotation;
                load = new GameObject("груз: альпинист"); load.transform.SetParent(heroRb.transform, false);
                load.transform.SetPositionAndRotation(transform.position, transform.rotation);
                foreach (var c in mine)
                {
                    if (c is BoxCollider b) { var nb = load.AddComponent<BoxCollider>(); nb.center = b.center; nb.size = b.size; nb.sharedMaterial = b.sharedMaterial; }
                    c.enabled = false;
                }
                foreach (var a in load.GetComponents<Collider>()) foreach (var hc in heroCols) if (hc) Physics.IgnoreCollision(a, hc, true);
                heroRb.centerOfMass = com; heroRb.inertiaTensor = it; heroRb.inertiaTensorRotation = ir;
            }
            else
            {
                Vector3 it = heroRb ? heroRb.inertiaTensor : Vector3.one, com = heroRb ? heroRb.centerOfMass : Vector3.zero; Quaternion ir = heroRb ? heroRb.inertiaTensorRotation : Quaternion.identity;
                // Срыв приходит из события физики (OnJointBreak), а там DestroyImmediate запрещён: коробка-«груз» оставалась на герое
                // НАВСЕГДА (замер лаборатории 12.12: после трёх срывов на теле героя четыре коробки 0.34 × 0.27 × 0.74 м) и в тот же
                // шаг сталкивалась с настоящим альпинистом, которого только что включили на том же месте, — его выбрасывало.
                // Поэтому: коллайдеры груза выключаются сразу, сам объект убирается обычным Destroy.
                foreach (var lc in load.GetComponents<Collider>()) lc.enabled = false;
                load.transform.SetParent(null, true); Destroy(load); load = null;
                foreach (var c in mine) if (c) c.enabled = true;
                if (heroRb) { heroRb.centerOfMass = com; heroRb.inertiaTensor = it; heroRb.inertiaTensorRotation = ir; }
            }
        }

        /// <summary>Перенос героя (возврат к отметке по R) вместе с альпинистом на спине. Без этого сочленение рвало альпиниста
        /// через всю карту или тащило его за героем рывком (автор 06.12: «на спине альпинист — нажал R и оказался далеко»).
        /// Альпинист переносится в то же место относительно героя; скорости обнуляются.</summary>
        public void TeleportWith(System.Action place)
        {
            if (!Hooked || !Seated || !heroRb) { place(); return; }
            Vector3 lp = Quaternion.Inverse(heroRb.rotation) * (rb.position - heroRb.position); Quaternion lr = Quaternion.Inverse(heroRb.rotation) * rb.rotation;
            place();
            rb.position = heroRb.position + heroRb.rotation * lp; rb.rotation = heroRb.rotation * lr;
            transform.SetPositionAndRotation(rb.position, rb.rotation);
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        public bool Hook()
        {
            heroRb = HeroBody(); if (!heroRb || Hooked) return false;
            IgnoreHero(true);
            pull = gameObject.AddComponent<ConfigurableJoint>();
            pull.connectedBody = heroRb; pull.autoConfigureConnectedAnchor = false;
            pull.anchor = transform.InverseTransformPoint(rb.worldCenterOfMass);
            pull.connectedAnchor = heroRb.transform.InverseTransformPoint(heroRb.position + heroRb.rotation * backSlot);
            limit = Vector3.Distance(rb.worldCenterOfMass, heroRb.position + heroRb.rotation * backSlot);
            pull.xMotion = pull.yMotion = pull.zMotion = ConfigurableJointMotion.Limited;
            pull.linearLimit = new SoftJointLimit { limit = limit };
            pull.angularXMotion = pull.angularYMotion = pull.angularZMotion = ConfigurableJointMotion.Free;
            pull.enableCollision = false; pull.breakForce = Mathf.Infinity;
            Hooked = true; Seated = false; pullTime = 0f; PeakForce = 0f;
            PfRun.Say("Крюк: альпинист на спину");
            return true;
        }

        public void Unhook(string say)
        {
            Carry(false);
            if (pull) Destroy(pull); if (seat) Destroy(seat);
            pull = null; seat = null; Hooked = false; Seated = false;
            collideAfter = 0.6f;                              // с героем снова сталкивается чуть погодя: успевает съехать со спины
            if (!string.IsNullOrEmpty(say)) PfRun.Say(say);
        }

        void OnJointBreak(float force)
        {
            if (!Hooked) return;
            Breaks++; LastBreakForce = force; LastBreakAfter = seatedFor; Unhook($"Альпинист сорвался! ({force:F0} Н)");
        }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            if (!Hooked)
            {
                if (ignoring && (collideAfter -= dt) <= 0f) IgnoreHero(false);
                return;
            }
            if (!heroRb) { Unhook(null); return; }
            Quaternion want = heroRb.rotation * (longAlongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity);
            if (Quaternion.Angle(rb.rotation, want * Quaternion.Euler(0f, 180f, 0f)) < Quaternion.Angle(rb.rotation, want)) want *= Quaternion.Euler(0f, 180f, 0f);   // головой куда ближе
            if (!Seated)
            {
                // крюк тянет: предел расстояния сжимается, поворот доводится моментом
                pullTime += dt; limit = Mathf.MoveTowards(limit, 0f, pullSpeed * dt);
                pull.linearLimit = new SoftJointLimit { limit = Mathf.Max(limit, 0.001f) };
                Quaternion q = want * Quaternion.Inverse(rb.rotation); q.ToAngleAxis(out float ang, out Vector3 axis);
                if (ang > 180f) ang -= 360f;
                // доворот — заданием угловой скорости к нужной позе (плавно, не скачком). Моментом не вышло: он действует один шаг
                // физики, и при нескольких шагах на кадр тело не успевало выровняться — сочленение закреплялось криво и рвалось.
                if (!float.IsNaN(axis.x)) rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, heroRb.angularVelocity + axis * (ang * Mathf.Deg2Rad * turnRate), 0.5f);
                if (pullTime > 4f && (limit > 0.0015f || Mathf.Abs(ang) >= 8f)) { Unhook("Крюк не взял — альпинист не лёг на спину"); return; }   // криво не крепим
                if (limit <= 0.0015f && Mathf.Abs(ang) < 8f)
                {
                    DestroyImmediate(pull); pull = null;      // сразу: два сочленения разом тянули бы друг против друга
                    seatedFor = 0f;
                    seat = gameObject.AddComponent<FixedJoint>(); seat.connectedBody = heroRb;
                    seat.breakForce = breakForce; seat.breakTorque = breakForce * 0.5f; seat.enableCollision = false;
                    Seated = true; PeakForce = 0f;
                    Carry(true);
                }
            }
            else if (seat) { seatedFor += dt; PeakForce = Mathf.Max(PeakForce, seat.currentForce.magnitude); }
        }

        void OnGUI()
        {
            if (Arm2Hero.Manual) return;
            string text = Hooked ? (Seated ? "F — отцепить альпиниста" : "крюк тянет…") : InRange ? "F — зацепить альпиниста на спину" : null;
            if (text == null) return;
            var st = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.LowerCenter };
            st.normal.textColor = new Color(1f, 0.82f, 0.45f);
            GUI.Label(new Rect(0, Screen.height - 96, Screen.width, 34), text, st);
        }
    }
}
