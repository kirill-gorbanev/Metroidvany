using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;
using UnityEngine.AI;

namespace Fortress.Platformer
{
    /// <summary>СТРАЖ уровня «Платформер 01» (2026-11-28; эпизод 6: «выходит и идёт за тобой. Человек большой, герой маленький:
    /// у героя нижний проход… можно сократить путь, обойти или активировать ловушку для стража»; автор: «поймал — относит в клетку
    /// (несёт сам, плавно); из клетки игрок вылезает сразу (низкий выход)»).
    /// Кинематическое тело (капсула 1.8), ходит по навмешу своей комнаты: путь считается NavMesh.CalculatePath, шаг — MovePosition
    /// в шаге физики (без NavMeshAgent: тот ходит в Update, а бот шагает физику сам). Обходит между двумя точками дозора.
    /// Видит героя, если тот ближе sight, между глазами и телом пусто и над телом нет крыши (в тоннеле не видно и не достать).
    /// Догнал (ближе catchDist, тело не под крышей) — отпускает хват героя, берёт тело суставом «рука ↔ тело», поднимает, несёт
    /// к клетке, опускает внутрь сверху и отпускает. Потом cooldown с не замечает героя — тот успевает вылезти.
    /// Пока несёт, герой не читает ввод (Arm2Hero.Manual, если его не держит бот или пауза) — хват за мир не тянет против руки стража.</summary>
    [DefaultExecutionOrder(-80)]
    [RequireComponent(typeof(Rigidbody))]
    public class PfGuard : MonoBehaviour
    {
        public Vector3 postA, postB;                 // точки дозора
        public float patrolWait = 6f, walk = 0.4f, run = 0.6f, sight = 3.2f, catchDist = 0.75f, cooldown = 6f;
        public Vector3 cageStand, cageAbove, cageInside;   // где встать у клетки, над ней (с телом), внутри (куда опустить)
        public Rigidbody hand;                       // кинематическая «рука» без коллайдера — за неё цепляется тело
        public Renderer[] eyes; public Material eyesCalm, eyesAlert;

        public enum State { Patrol, Chase, Search, Lift, Carry, Drop, Trapped }
        public State Now { get; private set; }
        public static PfGuard Live { get; private set; }
        /// <summary>Несёт героя (поймал — до отпускания в клетке).</summary>
        public static bool Carrying => Live && (Live.Now == State.Lift || Live.Now == State.Carry || Live.Now == State.Drop);
        public static int Catches { get; private set; }
        public Vector3 Pos => rb.position;
        public float CalmLeft => calm;

        Rigidbody rb; Vector3 start; Quaternion startRot;
        readonly List<Vector3> path = new List<Vector3>(); int pi; float repath, t, calm, trapped; bool toA = true;
        Vector3 lastSeen, liftFrom; ConfigurableJoint carry; bool tookManual;
        NavMeshPath nav;

        void Awake()
        {
            rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            start = rb.position; startRot = rb.rotation; nav = new NavMeshPath();
            if (hand) { hand.isKinematic = true; hand.interpolation = RigidbodyInterpolation.Interpolate; }
            Live = this; ResetGuard();
        }
        void OnDestroy() { if (Live == this) Live = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Catches = 0; }

        public void ResetGuard()
        {
            ReleaseHero();
            rb.position = start; rb.rotation = startRot; transform.SetPositionAndRotation(start, startRot);
            Now = State.Patrol; path.Clear(); t = 0f; calm = 0f; trapped = 0f; toA = true;
            if (hand) hand.position = HandRest();
            Eyes(false);
        }

        void FixedUpdate() { if (!Arm2Hero.Manual || tookManual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            t += dt; calm -= dt; repath -= dt;
            var hero = Arm2Hero.Live;
            switch (Now)
            {
                case State.Patrol:
                {
                    if (CanSee(hero)) { Go(State.Chase); break; }
                    Vector3 tgt = toA ? postA : postB;
                    if (Near(tgt)) { if (t > patrolWait) { toA = !toA; path.Clear(); t = 0f; } }     // постоял на точке — к другой
                    else { Walk(tgt, walk, dt); t = 0f; }
                    break;
                }
                case State.Chase:
                    if (CanSee(hero)) { lastSeen = hero.body.Rb.position; t = 0f; }
                    else if (t > 1.5f) { Go(State.Search); break; }
                    if (CanCatch(hero)) { Catch(hero); break; }
                    if (repath <= 0f) { Plan(lastSeen); repath = 0.4f; }
                    Follow(run, dt);
                    break;
                case State.Search:
                    if (CanSee(hero)) { Go(State.Chase); break; }
                    if (Near(lastSeen) || (path.Count > 0 && pi >= path.Count)) { if (t > 2.5f) { Go(State.Patrol); path.Clear(); } }   // дошёл (или ближе не пройти) — постоял и назад к дозору
                    else { Walk(lastSeen, walk, dt); t = 0f; }
                    break;
                case State.Lift:
                    hand.MovePosition(Vector3.Lerp(liftFrom, rb.position + transform.forward * 0.4f + Vector3.up * 1.4f, Smooth(t / 0.8f)));
                    if (t >= 0.8f) { Go(State.Carry); path.Clear(); }
                    break;
                case State.Carry:
                    hand.MovePosition(rb.position + transform.forward * 0.4f + Vector3.up * 1.4f);
                    if (Walk(cageStand, walk, dt)) { liftFrom = hand.position; Go(State.Drop); }
                    break;
                case State.Drop:
                    Face(cageAbove - rb.position, dt);
                    if (t < 0.8f) hand.MovePosition(Vector3.Lerp(liftFrom, cageAbove, Smooth(t / 0.8f)));
                    else if (t < 1.8f) hand.MovePosition(Vector3.Lerp(cageAbove, cageInside, Smooth((t - 0.8f) / 1.0f)));
                    else { ReleaseHero(); calm = cooldown; Go(State.Patrol); path.Clear(); }
                    break;
                case State.Trapped:
                    trapped -= dt;
                    if (trapped <= 0f) { calm = 2f; Go(State.Patrol); path.Clear(); }
                    break;
            }
            if (Now != State.Lift && Now != State.Carry && Now != State.Drop && hand) hand.MovePosition(HandRest());
            Eyes(Now == State.Chase || Now == State.Search);
        }

        /// <summary>Ловушка накрыла: стоит trapFor с (ловушку снимают — идёт дальше).</summary>
        public void Trap(float trapFor)
        {
            if (Carrying) return;
            Now = State.Trapped; trapped = trapFor; path.Clear(); t = 0f;
        }
        public bool IsTrapped => Now == State.Trapped;

        void Go(State s) { Now = s; t = 0f; }
        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
        Vector3 HandRest() => rb.position + transform.forward * 0.3f + transform.right * 0.25f + Vector3.up * 0.85f;
        bool Near(Vector3 p) { Vector3 d = p - rb.position; d.y = 0f; return d.magnitude < 0.15f; }

        bool Walk(Vector3 target, float speed, float dt)
        {
            if (Near(target)) { path.Clear(); return true; }
            if (path.Count == 0 || repath <= 0f) { Plan(target); repath = 1.0f; }
            Follow(speed, dt);
            return Near(target);
        }

        void Plan(Vector3 target)
        {
            path.Clear(); pi = 0;
            if (!NavMesh.SamplePosition(rb.position, out var a, 1.0f, NavMesh.AllAreas)) return;
            if (!NavMesh.SamplePosition(target, out var b, 2.0f, NavMesh.AllAreas)) return;
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, nav)) return;
            foreach (var c in nav.corners) path.Add(c);
            if (path.Count > 0) pi = 1;
        }

        void Follow(float speed, float dt)
        {
            if (pi >= path.Count) return;
            Vector3 p = rb.position, c = path[pi]; c.y = p.y;
            Vector3 next = Vector3.MoveTowards(p, c, speed * dt);
            rb.MovePosition(next);
            Face(c - p, dt);
            if ((next - c).sqrMagnitude < 0.0004f) pi++;
        }

        void Face(Vector3 d, float dt)
        {
            d.y = 0f; if (d.sqrMagnitude < 1e-4f) return;
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(d), 240f * dt));
        }

        /// <summary>Над телом крыша (тоннель, навес) ближе 1.2 м — не видно и не достать.</summary>
        public static bool Covered(Vector3 body)
        {
            // крыши укрытий — триггеры (чтобы курсор героя их не ловил): считаются они и любое твёрдое над телом
            var hits = Physics.RaycastAll(body, Vector3.up, 1.2f, ~0, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
                if ((!h.collider.isTrigger || h.collider.name.Contains("крыша")) && !PfRun.IsHero(h.collider) && !h.collider.GetComponentInParent<PfGuard>()) return true;
            return false;
        }

        bool CanSee(Arm2Hero hero)
        {
            if (calm > 0f || !hero || !hero.body) return false;
            Vector3 b = hero.body.Rb.position, eye = rb.position + Vector3.up * 1.6f, d = b - rb.position; d.y = 0f;
            if (d.magnitude > sight || Covered(b)) return false;
            var hits = Physics.RaycastAll(eye, (b - eye).normalized, Vector3.Distance(eye, b) + 0.05f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; Collider first = null;
            foreach (var h in hits) if (!h.collider.GetComponentInParent<PfGuard>() && h.distance < best) { best = h.distance; first = h.collider; }
            return first && PfRun.IsHero(first);
        }

        bool CanCatch(Arm2Hero hero)
        {
            if (!hero || !hero.body) return false;
            Vector3 d = hero.body.Rb.position - rb.position; d.y = 0f;
            return d.magnitude < catchDist && !Covered(hero.body.Rb.position);
        }

        void Catch(Arm2Hero hero)
        {
            if (hero.grip) hero.grip.Release();
            var body = hero.body.Rb;
            liftFrom = body.position + Vector3.up * 0.12f;
            hand.position = liftFrom; hand.rotation = Quaternion.identity;
            carry = hand.gameObject.AddComponent<ConfigurableJoint>();
            carry.connectedBody = body; carry.autoConfigureConnectedAnchor = false;
            carry.anchor = Vector3.zero; carry.connectedAnchor = new Vector3(0f, Arm2Body.Height * 0.5f, 0f);
            carry.xMotion = carry.yMotion = carry.zMotion = ConfigurableJointMotion.Locked;
            carry.angularXMotion = carry.angularYMotion = carry.angularZMotion = ConfigurableJointMotion.Free;
            carry.projectionMode = JointProjectionMode.PositionAndRotation; carry.projectionDistance = 0.02f;
            if (!Arm2Hero.Manual) { Arm2Hero.Manual = true; tookManual = true; }
            Catches++; PfRun.Caught();
            Go(State.Lift);
        }

        void ReleaseHero()
        {
            if (carry) { carry.xMotion = carry.yMotion = carry.zMotion = ConfigurableJointMotion.Free; Destroy(carry); carry = null; }
            if (tookManual) { Arm2Hero.Manual = false; tookManual = false; }
        }

        void Eyes(bool alert)
        {
            if (eyes == null || !eyesCalm || !eyesAlert) return;
            foreach (var e in eyes) if (e) e.sharedMaterial = alert ? eyesAlert : eyesCalm;
        }
    }
}
