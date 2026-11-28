using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЛЁД уровня «Платформер 01» (2026-11-28; автор: «лёд — скользкий только для тела, рукой можно тормозить и рулить»).
    /// Материалом пола лёд не сделать: у тела героя трение складывается «по максимуму» (Arm2Body: frictionCombine Maximum —
    /// порог склона задаёт тело), скользкий пол его не снижает, а контроллер не трогаю. Поэтому лёд — сила снаружи, как всё,
    /// что действует на героя в этом уровне: тело стоит на льду (луч вниз попал в коллайдер с PfIce) — к нему приложена сила,
    /// которая гасит трение тела до iceFriction: по ходу скольжения, а стоит — вниз по склону (на ровном стоящее не трогает).
    /// Кисть держит как всегда (сустав хвата) — ею тормозят и рулят.</summary>
    [DefaultExecutionOrder(-70)]
    public class PfIce : MonoBehaviour
    {
        [Tooltip("Трение тела на льду. Чуть больше уклона спуска (8° → 0.141): само не съезжает, но после тяги скользит (замер: на 11° и 0.06 тело уносило с верха до низа за два жеста).")]
        public float iceFriction = 0.16f;
        public static readonly List<PfIce> All = new List<PfIce>();
        static readonly RaycastHit[] hits = new RaycastHit[8];
        /// <summary>Тело сейчас на льду (для бота и подсказок).</summary>
        public static bool HeroOnIce { get; private set; }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void FixedUpdate()
        {
            if (Arm2Hero.Manual || All.Count == 0 || All[0] != this) return;   // один шаг на всех
            Step(Time.fixedDeltaTime);
        }

        public static void Step(float dt)
        {
            HeroOnIce = false;
            var h = Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return;
            var rb = h.body.Rb;
            int n = Physics.RaycastNonAlloc(rb.position, Vector3.down, hits, Arm2Body.Height * 0.5f + 0.08f, ~0, QueryTriggerInteraction.Ignore);
            PfIce ice = null; Vector3 normal = Vector3.up; float bd = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (PfRun.IsHero(hits[i].collider) || hits[i].distance >= bd) continue;
                bd = hits[i].distance; ice = hits[i].collider.GetComponent<PfIce>(); normal = hits[i].normal;
            }
            if (!ice) return;
            HeroOnIce = true;
            float mu = h.body.friction - ice.iceFriction; if (mu <= 0f) return;
            float N = rb.mass * Physics.gravity.magnitude * Mathf.Max(0f, normal.y);
            Vector3 vT = Vector3.ProjectOnPlane(rb.linearVelocity, normal), dir;
            if (vT.magnitude > 0.03f) dir = vT.normalized;                                   // скользит — трение почти не держит
            else
            {
                Vector3 down = Vector3.ProjectOnPlane(Vector3.down, normal);
                if (down.magnitude < 0.03f) return;                                          // ровный лёд, стоит — стоит
                dir = down.normalized;
            }
            rb.AddForce(dir * mu * N, ForceMode.Force);
        }
    }
}
