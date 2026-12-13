using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>АЛЬПИНИСТ НА СПИНЕ — отдельный блок рядом с контроллером героя (Arm2 не трогает).
    /// Автор: «сделай, чтоб альпиниста можно было цеплять на спину»; раньше — «join с пределом на оторваться и улететь».
    ///
    /// · Альпинист — РЭГДОЛЛ (ClimberBuilder, 12.12): 11 тел на суставах; лежит, его можно толкнуть. Крюк держит таз (root),
    ///   руки, ноги и голова болтаются на своих суставах.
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
        [Tooltip("Доворот таза к положению на спине — пружина привода в сочленении крюка, Н·м/рад.")]
        public float turnSpring = 600f;
        [Tooltip("Доворот таза — демпфер привода, Н·м·с/рад.")]
        public float turnDamper = 40f;
        [Tooltip("Место на спине в осях тела героя: над телом.")]
        public Vector3 backSlot = new Vector3(0f, 0.25f, -0.03f);
        [Tooltip("Длинная ось альпиниста в его осях — вдоль X (иначе вдоль Z). Ставит сборщик по коробке.")]
        public bool longAlongX = true;
        [Tooltip("Поворот таза в осях модели (лежит ничком, голова к +Z): на спине оси модели совпадают с осями героя. Ставит сборщик.")]
        public Quaternion rootInModel = Quaternion.identity;

        public bool Hooked { get; private set; }
        public bool Seated { get; private set; }

        // ЖИВ / МЁРТВ (автор 12.12: «большое падение = поломка бота и смерть альпиниста — обязательно принести только живого»).
        // Удар читается снаружи — по скорости тела героя (контроллер Arm2 не меняется): скорость корпуса была не меньше deadlyImpact и за
        // ~0.1 с упала вдвое — это удар. Порог 5.5 м/с (замер по 27 записям автора: обычная игра ≤ 2.5 м/с, большое падение ≥ 8; design/mountain_01.md).
        // Смертелен только удар, пока альпинист на спине или в руке героя.
        public bool Alive { get; private set; } = true;
        [Tooltip("Скорость падения героя ВНИЗ, м/с, при ударе о которую альпинист (на спине или в руке) погибает")] public float deadlyImpact = 4.0f;
        [Tooltip("То же по полной скорости, м/с (падение/съезд по крутому склону)")] public float deadlyImpactTotal = 4.3f;
        [Tooltip("Удар СОРВАВШЕГОСЯ тела о землю, м/с вниз (в видео автора 13.12 пороги 4.0/4.3 убивали тело при обычном срыве на уступе — удар 4.3; смертельным считается только настоящее падение)")] public float tornImpact = 6.0f;
        [Tooltip("То же по полной скорости, м/с")] public float tornImpactTotal = 7.0f;
        public float LastImpactSpeed { get; private set; }
        readonly PfImpactReader impact = new PfImpactReader(), ownImpact = new PfImpactReader(); float carriedAt = -10f, tornUntil = -1f;
        [Tooltip("Сколько секунд после срыва со спины удар о склон считается смертельным (автор 13.12: сорвавшееся и упавшее по склону тело не выживает)")] public float tornWindow = 6f;

        bool HeldByHero()
        {
            var h = Arm2Hero.Live; var it = h ? h.state.heldItem : null;
            return it && it.GetComponentInParent<PfClimber>() == this;
        }

        void WatchImpact()
        {
            var hb = HeroBody(); if (!hb) return;
            float hit = impact.Read(hb, deadlyImpact, deadlyImpactTotal);
            if (!Alive) return;
            if (Seated || Hooked || HeldByHero()) carriedAt = Time.time;
            // сорвавшееся со спины тело летит/катится само: читаем удар по его собственному телу (скорость героя тут ни при чём)
            if (Time.time < tornUntil && !Hooked && rb)
            {
                float own = ownImpact.Read(rb, tornImpact, tornImpactTotal);
                if (own > 0f) { LastImpactSpeed = own; Die(); Debug.Log($"[Падение] альпинист погиб после срыва: удар {own:F1} м/с в {rb.position:F1}"); return; }
            }
            // «несли» — до 0.3 с назад: при самом ударе сочленение рвётся и тело уже не на спине в следующем шаге
            if (hit > 0f && Time.time - carriedAt <= 0.3f) { LastImpactSpeed = hit; Die(); Debug.Log($"[Падение] альпинист погиб: удар вниз {hit:F1} м/с, герой в {hb.position:F1}"); }
        }
        /// <summary>Гибель видна в мире, не баннером (автор 13.12): тело бледнеет и сереет — живой тёплый, мёртвый холодный и мутный.</summary>
        void Die()
        {
            if (Alive) PfRun.Say("Альпинист погиб");
            Alive = false; tornUntil = -1f;
            var mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is LineRenderer) continue;
                r.GetPropertyBlock(mpb); foreach (var m in r.sharedMaterials) { if (!m) continue; var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; mpb.SetColor("_BaseColor", Color.Lerp(c, new Color(0.45f, 0.5f, 0.6f), 0.6f) * 0.75f); break; }
                r.SetPropertyBlock(mpb);
            }
        }
        /// <summary>Только для проверок в сборке (аргумент командной строки): погубить альпиниста как при падении.</summary>
        public void Kill() { Die(); }

        /// <summary>Мёртвого принесли в приёмную: за него не платят, тело возвращается на свой уступ живым (выход из тупика).</summary>
        public void Revive()
        {
            PlaceRest(spawnPos, spawnRot);
            Alive = true; tornUntil = -1f; impact.Clear(); ownImpact.Clear(); carriedAt = -10f;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(null);
        }
        Vector3 spawnPos; Quaternion spawnRot;
        public int Breaks { get; private set; }
        /// <summary>Сила последнего срыва, Н, и сколько секунд он к тому моменту сидел на спине.</summary>
        public float LastBreakForce { get; private set; }
        public float LastBreakAfter { get; private set; }
        float seatedFor;
        /// <summary>Наибольшая сила в сочленении, пока сидит, Н — для подбора предела.</summary>
        public float PeakForce { get; private set; }
        public static PfClimber Live { get; private set; }

        Quaternion pullStart;
        Rigidbody rb, heroRb; ConfigurableJoint pull; FixedJoint seat; float limit, pullTime, collideAfter;
        Collider[] mine; readonly List<Collider> heroCols = new List<Collider>(); bool ignoring;

        void Awake()
        {
            rb = root ? root : GetComponent<Rigidbody>(); mine = GetComponentsInChildren<Collider>();
            SelfIgnored = IgnoreOverlaps(mine);
            bodies = GetComponentsInChildren<Rigidbody>(); restPos = new Vector3[bodies.Length]; restRot = new Quaternion[bodies.Length];
            for (int i = 0; i < bodies.Length; i++) { restPos[i] = transform.InverseTransformPoint(bodies[i].position); restRot[i] = Quaternion.Inverse(transform.rotation) * bodies[i].rotation; }
            home = transform.parent; spawnPos = transform.position; spawnRot = transform.rotation;
            // срыв сочленения приходит на объект с сочленением — таз; оттуда — сюда
            if (rb && rb.gameObject != gameObject) (rb.GetComponent<PfClimberJoint>() ?? rb.gameObject.AddComponent<PfClimberJoint>()).owner = this;
        }
        Rigidbody[] bodies; Vector3[] restPos; Quaternion[] restRot; Transform home;
        /// <summary>Все тела альпиниста (таз первым не обязательно).</summary>
        public Rigidbody[] Bodies => bodies;
        /// <summary>Где альпинист: центр масс таза.</summary>
        public Vector3 Center => rb ? rb.worldCenterOfMass : transform.position;

        /// <summary>ПОСТАНОВКА (замеры, сборка сцены; в игре не движение): уложить альпиниста целиком в позе покоя так, чтобы его корень
        /// встал в pos/rot. Скорости обнуляются.</summary>
        public void PlaceRest(Vector3 pos, Quaternion rot)
        {
            // сочленения — сразу (Unhook убирает их отложенным Destroy, а постановка зовётся из редактора: следующий шаг физики мог
            // успеть раньше, и сочленение рывком тянуло таз к герою через всю лабораторию)
            if (pull) DestroyImmediate(pull); if (seat) DestroyImmediate(seat);
            if (Hooked) Unhook(null);
            transform.SetPositionAndRotation(pos, rot);
            for (int i = 0; i < bodies.Length; i++)
            {
                var b = bodies[i]; b.position = pos + rot * restPos[i]; b.rotation = rot * restRot[i];
                b.transform.SetPositionAndRotation(b.position, b.rotation); b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero;
            }
            Physics.SyncTransforms();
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
        /// <summary>Пока крюк тянет: на сколько градусов таз ещё не довёрнут и сколько осталось предела расстояния, м (для замеров).</summary>
        public float PullAngle { get; private set; }
        public float PullLimit { get; private set; }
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
            if (Hooked) Unhook(null); else if (InRange) Hook();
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
                foreach (var c in mine) heroCols.Remove(c);
                ignored.Clear();
                foreach (var a in mine) foreach (var b in heroCols) if (a && b) { Physics.IgnoreCollision(a, b, true); ignored.Add((a, b)); }
                ignoring = true;
                return;
            }
            // СНОВА СТАЛКИВАТЬСЯ — только пары, которые уже не пересекаются. Раньше включались все разом через 0.6 с после срыва:
            // рэгдолл падает вокруг героя (руки и ноги обхватывают корпус), включённые внутри друг друга части расталкивало —
            // альпиниста выбрасывало на 30 м/с (замер 12.12, удар 200 Н·с). Пересекающиеся пары ждут, пока разойдутся.
            for (int i = ignored.Count - 1; i >= 0; i--)
            {
                var (a, b) = ignored[i];
                if (!a || !b) { ignored.RemoveAt(i); continue; }
                if (a.enabled && b.enabled && Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _)) continue;
                Physics.IgnoreCollision(a, b, false); ignored.RemoveAt(i);
            }
            ignoring = ignored.Count > 0;
        }
        readonly List<(Collider, Collider)> ignored = new List<(Collider, Collider)>();
        /// <summary>Сколько пар «альпинист — герой» ещё не сталкиваются (для замеров).</summary>
        public int HeroPairsIgnored => ignored.Count;

        /// <summary>НА СПИНЕ альпинист для героя — часть его тела. Курсор, кисть, касания тела и камера героя не видят только то, что
        /// лежит внутри героя в иерархии (Arm2: IsChildOf(hero.transform)); отдельное тело на спине заслоняло курсор — рука бралась за
        /// самого альпиниста, и герой тянул сам себя (замер: 6 жестов — 0.00 м). Раньше вместо альпиниста у тела героя висела
        /// коробка-копия; у рэгдолла частей одиннадцать и они болтаются — поэтому, пока он сидит, ВЕСЬ альпинист переносится внутрь
        /// корня героя (корень неподвижен: двигается его дочернее тело, тела рэгдолла считает физика). С миром части сталкиваются
        /// (за выступ можно зацепиться ногой), с телом и рукой героя — нет (IgnoreHero). Масса героя, центр масс и инерция не меняются.</summary>
        void Carry(bool on)
        {
            var h = Arm2Hero.Live;
            if (on) { if (h && transform.parent != h.transform) transform.SetParent(h.transform, true); }
            else if (transform.parent != home) transform.SetParent(home, true);
        }

        /// <summary>Перенос героя (возврат к отметке по R) вместе с альпинистом на спине. Без этого сочленение рвало альпиниста
        /// через всю карту или тащило его за героем рывком (автор 06.12: «на спине альпинист — нажал R и оказался далеко»).
        /// Альпинист переносится в то же место относительно героя; скорости обнуляются.</summary>
        public void TeleportWith(System.Action place)
        {
            impact.Clear(); PfRobotBreak.Ignore(0.6f);       // перенос героя — не удар (ни для альпиниста, ни для поломки робота)
            if (!Hooked || !Seated || !heroRb) { place(); return; }
            // переносится весь рэгдолл (каждое тело — в то же место относительно тела героя), не только таз
            var lp = new Vector3[bodies.Length]; var lr = new Quaternion[bodies.Length]; Quaternion hi = Quaternion.Inverse(heroRb.rotation);
            for (int i = 0; i < bodies.Length; i++) { lp[i] = hi * (bodies[i].position - heroRb.position); lr[i] = hi * bodies[i].rotation; }
            place();
            for (int i = 0; i < bodies.Length; i++)
            {
                var b = bodies[i]; b.position = heroRb.position + heroRb.rotation * lp[i]; b.rotation = heroRb.rotation * lr[i];
                b.transform.SetPositionAndRotation(b.position, b.rotation); b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero;
            }
            Physics.SyncTransforms();
        }

        public bool Hook()
        {
            heroRb = HeroBody(); if (!heroRb || Hooked) return false;
            IgnoreHero(true);
            pull = rb.gameObject.AddComponent<ConfigurableJoint>();
            pull.connectedBody = heroRb; pull.autoConfigureConnectedAnchor = false;
            pull.anchor = rb.transform.InverseTransformPoint(rb.worldCenterOfMass);
            pull.connectedAnchor = heroRb.transform.InverseTransformPoint(heroRb.position + heroRb.rotation * backSlot);
            limit = Vector3.Distance(rb.worldCenterOfMass, heroRb.position + heroRb.rotation * backSlot);
            pull.xMotion = pull.yMotion = pull.zMotion = ConfigurableJointMotion.Limited;
            pull.linearLimit = new SoftJointLimit { limit = limit };
            pull.angularXMotion = pull.angularYMotion = pull.angularZMotion = ConfigurableJointMotion.Free;
            pull.enableCollision = false; pull.breakForce = Mathf.Infinity;
            // ДОВОРОТ — приводом сочленения (пружина + демпфер к нужному повороту таза относительно героя). Раньше угловая скорость тела
            // задавалась напрямую; у рэгдолла к тазу подвешены грудь, ноги и руки, и прямое задание скорости таза их не пересиливало:
            // таз застревал в 12.7° от нужного (замер 12.12), крюк отпускал. Привод решается вместе с суставами, отдача — в героя.
            pull.rotationDriveMode = RotationDriveMode.Slerp;
            pull.slerpDrive = new JointDrive { positionSpring = turnSpring, positionDamper = turnDamper, maximumForce = 1e4f };
            pullStart = Quaternion.Inverse(heroRb.rotation) * rb.rotation;      // оси сочленения по умолчанию = оси таза
            Hooked = true; Seated = false; pullTime = 0f; PeakForce = 0f;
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

        void OnJointBreak(float force) { JointBroke(force); }
        /// <summary>Сочленение крюка порвалось (с таза — через PfClimberJoint).</summary>
        public void JointBroke(float force)
        {
            if (!Hooked) return;
            Breaks++; LastBreakForce = force; LastBreakAfter = seatedFor; tornUntil = Time.time + tornWindow; ownImpact.Clear(); Unhook("Альпинист сорвался");
        }

        void FixedUpdate() { WatchImpact(); if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            if (!Hooked)
            {
                if (ignoring && (collideAfter -= dt) <= 0f) IgnoreHero(false);
                return;
            }
            if (!heroRb) { Unhook(null); return; }
            Quaternion m = heroRb.rotation * (longAlongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity);
            Quaternion want = m * rootInModel, flip = m * Quaternion.Euler(0f, 180f, 0f) * rootInModel;
            if (Quaternion.Angle(rb.rotation, flip) < Quaternion.Angle(rb.rotation, want)) want = flip;   // головой куда ближе
            if (!Seated)
            {
                // крюк тянет: предел расстояния сжимается, поворот доводит привод сочленения
                pullTime += dt; limit = Mathf.MoveTowards(limit, 0f, pullSpeed * dt);
                pull.linearLimit = new SoftJointLimit { limit = Mathf.Max(limit, 0.001f) };
                Quaternion q = want * Quaternion.Inverse(rb.rotation); q.ToAngleAxis(out float ang, out Vector3 axis);
                if (ang > 180f) ang -= 360f;
                PullAngle = ang; PullLimit = limit;
                pull.targetRotation = Quaternion.Inverse(Quaternion.Inverse(heroRb.rotation) * want) * pullStart;
                // крепится, когда довёрнут до 3° (привод доводит); за 4 с не вышло — крепится до 8°, иначе отпускает (криво не крепим)
                bool lies = limit <= 0.0015f && (Mathf.Abs(ang) < 3f || (pullTime > 4f && Mathf.Abs(ang) < 8f));
                if (!lies && pullTime > 4f) { Unhook("Крюк не взял"); return; }
                if (lies)
                {
                    DestroyImmediate(pull); pull = null;      // сразу: два сочленения разом тянули бы друг против друга
                    seatedFor = 0f;
                    seat = rb.gameObject.AddComponent<FixedJoint>(); seat.connectedBody = heroRb;
                    seat.breakForce = breakForce; seat.breakTorque = breakForce * 0.5f; seat.enableCollision = false;
                    Seated = true; PeakForce = 0f;
                    Carry(true);
                }
            }
            else if (seat) { seatedFor += dt; PeakForce = Mathf.Max(PeakForce, seat.currentForce.magnitude); }
        }

        void OnGUI()
        {
            // значок F (макет 2026-12-12), стоит над радио подъёмника в слоте внизу; «крюк тянет…» — без клавиши. Текст держим, пока гаснет.
            bool want = !Arm2Hero.Manual && (Hooked || InRange);
            if (want) hookText = Hooked ? (Seated ? "отцепить" : "крюк тянет…") : "на спину";
            hookKey = !(Hooked && !Seated);
            float al = PfHints.Alpha(200, want);
            if (hookText == null) return;
            if (hookKey) PfHints.Row(0f, true, PfHints.SlotHookY, al, hookText, new PfHints.Item { key = "F" });
            else PfHints.Row(0f, true, PfHints.SlotHookY, al, hookText);
        }
        string hookText; bool hookKey;
    }
}
