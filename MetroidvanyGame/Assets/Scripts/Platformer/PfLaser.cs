using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЛАЗЕР уровня «Платформер 01» (2026-11-28; эпизод 6: «рука подвижная, поэтому лазер можно закрыть рукой и пройти»;
    /// план: «низкий луч ≈ 5 см над полом поперёк хода; режется любой частью руки; луч, коснувшийся тела, отталкивает назад импульсом»).
    /// Каждый шаг физики — луч из излучателя по его оси z до первого твёрдого: тело героя — толчок назад (вдоль back, не чаще
    /// раза в cooldown с), рука — луч кончается на ней (закрыла), мир — кончается там. Рисунок луча — тонкий цилиндр до точки конца.
    /// Мигающий (onTime/offTime &gt; 0): горит onTime с, гаснет offTime с; перед включением 0.5 с излучатель мигает — видно, что сейчас загорится.
    ///
    /// ЗАСЛОНКА (2026-11-28, замер): тонкий низкий луч одной рукой на всё время, пока тело (0.3) его пересекает, не закрыть —
    /// рука режет луч, только когда кисть лежит на самой линии луча, а подтянуться можно лишь к кисти, то есть до линии, не за неё
    /// (12 положений кисти: тело ни разу не перешло луч). Поэтому за лучом — плита-заслонка: кисть держится за неё — луч гаснет;
    /// тянешь себя к ней — переползаешь луч, отпустил — горит снова. «Закрыть рукой» в том виде, который даёт одна рука.</summary>
    [DefaultExecutionOrder(-90)]
    public class PfLaser : MonoBehaviour
    {
        public float range = 8f;
        public Vector3 back = Vector3.forward;                 // куда отталкивает тело (назад по ходу зоны)
        [Tooltip("Скорость толчка назад (м/с) и вверх.")] public float push = 1.6f, lift = 0.4f;
        public float cooldown = 0.6f;
        [Tooltip("Мигающий: сколько горит и сколько не горит (0 — горит всегда).")] public float onTime = 0f, offTime = 0f, phase = 0f;
        public Transform beam;                                 // цилиндр-рисунок (высота 2 по своей оси y)
        public Renderer lens; public Material lensOn, lensOff, lensWarn;
        [Tooltip("Плита за лучом: кисть держится за неё — луч не горит.")] public Collider shutter;
        public Renderer shutterR; public Material shutterIdle, shutterHeld;
        /// <summary>Кисть держится за заслонку — луч погашен.</summary>
        public bool Shut { get; private set; }

        public static readonly List<PfLaser> All = new List<PfLaser>();
        public bool On { get; private set; } = true;
        /// <summary>Сколько до смены (горит → погаснет, не горит → загорится); у постоянного — бесконечность.</summary>
        public float ToSwitch { get; private set; } = float.MaxValue;
        /// <summary>Где кончился луч в прошлый шаг и что его остановило (для бота и проверок).</summary>
        public Vector3 End { get; private set; }
        public bool BlockedByArm { get; private set; }
        public Vector3 From => transform.position;
        public Vector3 Dir => transform.forward;

        float t, cool;
        static readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake() { ResetLaser(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void ResetLaser() { t = phase; cool = 0f; Step(0f); }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt) { t += dt; cool -= dt; Step(dt); }

        void Step(float dt)
        {
            bool pulse = onTime > 0f && offTime > 0f;
            if (pulse)
            {
                float u = Mathf.Repeat(t, onTime + offTime);
                On = u < onTime; ToSwitch = On ? onTime - u : onTime + offTime - u;
            }
            else { On = true; ToSwitch = float.MaxValue; }
            Shut = false;
            if (shutter)
            {
                var h = Arm2Hero.Live;
                if (h && h.state != null && h.state.gripped && shutter.bounds.SqrDistance(h.state.gripPoint) < 0.05f * 0.05f) Shut = true;
                if (shutterR && shutterIdle && shutterHeld) shutterR.sharedMaterial = Shut ? shutterHeld : shutterIdle;
            }
            if (Shut) On = false;

            float len = range; BlockedByArm = false;
            if (On)
            {
                int n = Physics.RaycastNonAlloc(From, Dir, hits, range, ~0, QueryTriggerInteraction.Ignore);
                int bi = -1; float bd = range;
                for (int i = 0; i < n; i++) if (hits[i].distance < bd) { bd = hits[i].distance; bi = i; }
                if (bi >= 0)
                {
                    len = bd; var c = hits[bi].collider; var hero = Arm2Hero.Live;
                    if (hero && hero.body && c.attachedRigidbody == hero.body.Rb)
                    {
                        if (cool <= 0f && dt > 0f)
                        {
                            var rb = hero.body.Rb;
                            Vector3 b = new Vector3(back.x, 0f, back.z).normalized;
                            rb.AddForce((b * push + Vector3.up * lift) * rb.mass, ForceMode.Impulse);
                            cool = cooldown; PfRun.Burn();
                        }
                    }
                    else if (PfRun.IsHero(c)) BlockedByArm = true;      // рука закрыла
                }
            }
            End = From + Dir * len;
            if (beam)
            {
                beam.gameObject.SetActive(On);
                beam.position = From + Dir * (len * 0.5f);
                beam.rotation = Quaternion.LookRotation(Dir) * Quaternion.Euler(90f, 0f, 0f);
                var s = beam.localScale; beam.localScale = new Vector3(s.x, len * 0.5f, s.z);
            }
            if (lens && lensOn && lensOff)
            {
                bool warn = pulse && !On && ToSwitch < 0.5f && lensWarn;
                lens.sharedMaterial = On ? lensOn : warn && Mathf.Repeat(t * 8f, 1f) < 0.5f ? lensWarn : lensOff;
            }
        }
    }
}
