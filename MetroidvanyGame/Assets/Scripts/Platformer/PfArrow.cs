using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>СТРЕЛА уровня «Платформер 01» (2026-11-28; эпизод 6: «стрела толкает и переворачивает тело, при попадании сбрасывает
    /// в дыру… ничего летального»; план: «стрела после попадания лежит и тает»).
    /// Своего коллайдера у стрелы нет — она не участвует в физике героя. Летит прямо (её двигает пускатель в шаге физики), путь за шаг
    /// проверяется лучом-сферой: тело героя — толчок импульсом в точке попадания (сдвиг вбок и переворот, как от удара), рука —
    /// стрела отскакивает и падает (рукой можно закрыться), мир — втыкается. После — лежит и плавно тает (сжимается), не пропадает скачком.</summary>
    public class PfArrow : MonoBehaviour
    {
        public enum State { Idle, Fly, Stuck, Fall }
        public State Now { get; private set; } = State.Idle;
        public Vector3 Dir { get; private set; }
        public Vector3 Pos => transform.position;

        PfArrowLauncher owner; float speed, t; Vector3 fallVel; Vector3 scale0;
        const float Radius = 0.03f, Life = 1.2f, Fade = 0.8f;
        static readonly RaycastHit[] hits = new RaycastHit[8];

        public void Init(PfArrowLauncher o) { owner = o; scale0 = transform.localScale; Hide(); }

        public void Launch(Vector3 from, Vector3 dir, float v)
        {
            Dir = dir.normalized; speed = v; t = 0f; Now = State.Fly;
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(Dir));
            transform.localScale = scale0; gameObject.SetActive(true);
        }

        public void Hide() { Now = State.Idle; gameObject.SetActive(false); }

        public void FixedStep(float dt)
        {
            t += dt;
            switch (Now)
            {
                case State.Fly:
                {
                    Vector3 p = transform.position, step = Dir * speed * dt;
                    int n = Physics.SphereCastNonAlloc(p, Radius, Dir, hits, step.magnitude + 0.2f, ~0, QueryTriggerInteraction.Ignore);
                    // ближайшее попадание (луч начинается у острия: 0.2 — длина стрелы впереди центра)
                    int bi = -1; float bd = float.MaxValue;
                    for (int i = 0; i < n; i++) if (hits[i].distance > 0f && hits[i].distance < bd) { bd = hits[i].distance; bi = i; }
                    if (bi < 0) { transform.position = p + step; if (t > 8f) Hide(); break; }
                    var h = hits[bi];
                    transform.position = p + Dir * Mathf.Max(0f, h.distance - 0.18f);
                    var hero = Arm2Hero.Live;
                    if (hero && hero.body && h.collider.attachedRigidbody == hero.body.Rb)
                    {
                        owner.Push(hero.body.Rb, h.point, Dir);
                        Drop(-Dir * 0.6f + Vector3.up * 0.8f);                         // отскочила от тела
                    }
                    else if (PfRun.IsHero(h.collider)) Drop(-Dir * 0.4f + Vector3.up * 0.5f);   // рука закрыла — отскок, тело не толкает
                    else { Now = State.Stuck; t = 0f; }                                // воткнулась в мир
                    break;
                }
                case State.Fall:
                {
                    fallVel += Physics.gravity * dt;
                    Vector3 p = transform.position, step = fallVel * dt;
                    if (Physics.SphereCast(p, Radius, step.normalized, out RaycastHit h, step.magnitude + 0.02f, ~0, QueryTriggerInteraction.Ignore))
                    { transform.position = p + step.normalized * Mathf.Max(0f, h.distance - 0.01f); Now = State.Stuck; t = 0f; }
                    else { transform.position = p + step; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Dir) * Quaternion.Euler(0f, 0f, 90f), dt * 4f); }
                    if (t > 4f) Hide();
                    break;
                }
                case State.Stuck:
                    if (t > Life) transform.localScale = scale0 * Mathf.Clamp01(1f - (t - Life) / Fade);   // тает
                    if (t > Life + Fade) Hide();
                    break;
            }
        }

        void Drop(Vector3 v) { Now = State.Fall; t = 0f; fallVel = v; }
    }
}
