using System.Collections.Generic;
using UnityEngine;

namespace Fortress.Hero.Arm2
{
    /// <summary>БЛОК «КАМЕРА» нового героя. Поведение — как у ProtoOrbitCamera (проверено автором): орбита за спиной;
    /// вправо-влево — только вместе с телом; ПКМ + мышь вверх / вниз — наклон; колесо — дальше / ближе.
    /// Читает интерполированную позу тела после кадра (LateUpdate) — ничего в физику не пишет.
    /// Отличие от старой: рыскание берётся по проекции «вперёд» тела на пол — при кувырке тела камера не дёргается.
    ///
    /// ОБХОД ТВЁРДОГО (автор 2026-12-09: «камера, как в замке, от стен отталкивается… становится поверх, либо наклоняется,
    /// но не дёргано, а плавно»). Наклон и дальность игрока (pitch, distance) не трогаются — поверх них два сглаженных
    /// поправочных числа: «подъём наклона» и «действующая дальность».
    /// · Между точкой взгляда и камерой твёрдое (сфер-каст) — камера сначала поднимает наклон (встаёт поверх склона),
    ///   на сколько нужно; если и сверху тесно — подъезжает ближе.
    /// · Подъём держится, пока ниже не станет свободно с запасом (releaseMargin) дольше releaseDelay, — без мигания на гребне.
    /// · Всё меняется сглаженно (SmoothDamp); дальность к преграде — по «мягкому» широкому касту заранее,
    ///   жёсткий предел (тонкий каст) — только чтобы не войти внутрь.
    /// · Не преграда: сам герой и рука, всё подвижное на физике (альпинист, предметы), триггеры, мелочь (зацепы).</summary>
    public class Arm2Camera : MonoBehaviour
    {
        public Arm2Body target;
        public float yaw = 0f, pitch = 50f, distance = 2.6f;
        public float pitchSpeed = 0.2f;
        [Arm2Tune("камера: плавность наклона, с", 0f, 0.4f)]
        [Tooltip("За сколько секунд камера догоняет наклон, заданный мышью (ПКМ). 0 — без сглаживания, как было.")]
        public float pitchSmooth = 0.1f;
        public float minPitch = 10f, maxPitch = 85f, minDistance = 0.8f, maxDistance = 8f;
        [Tooltip("Точка взгляда — над телом (м).")]
        public float lookHeight = 0.15f;
        [Arm2Tune("камера: скорость догона", 1f, 30f)]
        public float follow = 6f;

        [Header("Обход твёрдого")]
        public bool avoidSolids = true;
        [Tooltip("Запас камеры от поверхности (м): радиус жёсткого каста.")]
        public float clearance = 0.18f;
        [Tooltip("Радиус мягкого каста (м): преграду видно заранее, камера подъезжает плавно.")]
        public float softRadius = 0.35f;
        [Tooltip("Твёрдое меньше этого (наибольший размер, м) — не преграда (зацепы, мелкие детали).")]
        public float minSolidSize = 0.22f;
        [Tooltip("Если при подъёме свободно хотя бы на эту долю дальности — дальше не поднимать, а подъехать.")]
        [Range(0.3f, 1f)] public float enoughFree = 0.7f;
        [Tooltip("Подъём наклона опускается, только если ниже свободно с запасом столько градусов…")]
        public float releaseMargin = 6f;
        [Tooltip("…дольше стольких секунд.")]
        public float releaseDelay = 0.4f;
        [Arm2Tune("камера: плавность обхода, с", 0.05f, 1f)]
        public float avoidSmooth = 0.3f;
        [Tooltip("Наибольшая скорость подъёма наклона, °/с.")]
        public float raiseMaxSpeed = 60f;
        [Tooltip("Наибольшая скорость подъезда к преграде, м/с.")]
        public float pullMaxSpeed = 2.5f;
        [Tooltip("Толстая линия упреждения: радиус (м) и с какого расстояния от героя (м).")]
        public float fatRadius = 0.25f, fatStart = 0.5f;
        [Tooltip("Упреждение (с): преграду ищут и там, куда камера повернётся вместе с телом за это время.")]
        public float lookAhead = 0.4f;

        Vector3 focus; float lastBodyYaw; bool started;
        float pitch0, distance0;
        float pitchWant, pitchVel, pitchApplied = float.NaN;
        float raiseTarget, raise, raiseVel, releaseTimer;
        float distNow = -1f, distVel;
        float yawRate, yawPrev;
        Vector3 focusVel, focusPrev, origin;          // origin — откуда считается линия (точка взгляда сейчас или с упреждением)

        /// <summary>Сейчас (для замеров): наклон и дальность, с которыми камера стоит.</summary>
        public float PitchNow => Mathf.Clamp(pitch + raise, minPitch, maxPitch);
        public float DistanceNow => distNow < 0f ? distance : distNow;
        public Vector3 Focus => focus;

        void Start() { ResetView(); }

        /// <summary>Вид из записи ввода: луч курсора идёт из камеры — тот же ввод должен попадать в те же точки.</summary>
        public void SetView(float yaw, float pitch, float distance)
        {
            if (!started) { pitch0 = this.pitch; distance0 = this.distance; started = true; }
            this.yaw = yaw; this.pitch = pitch; this.distance = distance;
            if (target) { focus = target.transform.position + Vector3.up * lookHeight; lastBodyYaw = target.Yaw(yaw); }
            ResetAvoid();
            Apply();
        }

        /// <summary>Камера за спину телу, наклон и дальность — как на старте.</summary>
        public void ResetView()
        {
            if (!started) { pitch0 = pitch; distance0 = distance; started = true; }
            pitch = pitch0; distance = distance0;
            if (target) { focus = target.transform.position + Vector3.up * lookHeight; lastBodyYaw = yaw = target.Yaw(yaw); }
            ResetAvoid();
            Apply();
        }

        /// <summary>Постановка (не движение в игре): обход считается сразу, без сглаживания.</summary>
        void ResetAvoid()
        {
            raise = raiseTarget = raiseVel = releaseTimer = distVel = 0f; distNow = -1f; origin = focus;
            if (!avoidSolids || !target) return;
            yawRate = 0f; yawPrev = yaw; focusVel = Vector3.zero; focusPrev = origin = focus;
            raise = raiseTarget = NeededRaise(yaw);
            distNow = Mathf.Min(distance, Free(PitchNow, softRadius, yaw, true));
        }

        public void Step(float dt, Arm2InputFrame f)
        {
            if (!target) return;
            // НАКЛОН СГЛАЖЕН (автор 2026-12-16: «не двигаюсь, просто мышкой кручу — и камера подёргивается»; замер: наклон шёл прямо за сырым
            // сдвигом мыши, а он приходит в кадры неровно — 917 скачков угловой скорости > 15 °/с за 8 с, пик 475 °/с при неподвижном теле).
            // Мышь двигает желаемый наклон, камера идёт к нему за pitchSmooth. Наклон, который поставили снаружи (pitch = …), принимается сразу.
            if (pitch != pitchApplied) { pitchWant = pitch; pitchVel = 0f; }
            float was = PitchNow;
            if (f.rmb) pitchWant = Mathf.Clamp(pitchWant - f.delta.y * (1080f / Mathf.Max(1, f.screenH)) * pitchSpeed, minPitch, maxPitch);   // градусы на px при высоте экрана 1080
            pitch = pitchSmooth > 0.001f && dt > 0f ? Mathf.SmoothDamp(pitch, pitchWant, ref pitchVel, pitchSmooth, Mathf.Infinity, dt) : pitchWant;
            if (Mathf.Abs(pitch - pitchWant) < 0.001f) pitch = pitchWant;
            pitchApplied = pitch;
            // ПКМ опускает наклон прямо в склон — камера не ныряет: подъём берёт разницу на себя и дальше отпускается плавно
            if (avoidSolids && PitchNow < was && Free(PitchNow, clearance) < DistanceNow - 0.05f)
                raise = raiseTarget = Mathf.Min(was, maxPitch) - pitch;
            if (Mathf.Abs(f.scroll) > 0.01f) distance = Mathf.Clamp(distance * (1f - Mathf.Sign(f.scroll) * 0.1f), minDistance, maxDistance);
            float by = target.Yaw(lastBodyYaw);
            yaw += Mathf.DeltaAngle(lastBodyYaw, by); lastBodyYaw = by;
            Vector3 want = target.transform.position + Vector3.up * lookHeight;
            focus = Vector3.Lerp(focus, want, 1f - Mathf.Exp(-follow * dt));
            Avoid(dt);
            Apply();
        }

        /// <summary>Замер без игры: один кадр камеры от заданной точки взгляда и курса (тело не читается).</summary>
        public void ProbeStep(Vector3 focusPoint, float yawDeg, float dt, bool reset)
        {
            focus = focusPoint; yaw = yawDeg;
            if (reset) ResetAvoid(); else Avoid(dt);
            Apply();
        }

        void Avoid(float dt)
        {
            origin = focus;
            if (!avoidSolids) { raise = 0f; distNow = -1f; return; }
            if (dt <= 0f) return;
            if (distNow < 0f) distNow = distance;
            // курс через lookAhead секунд — камера поворачивается вместе с телом, преграду надо увидеть заранее
            yawRate = Mathf.Lerp(yawRate, Mathf.DeltaAngle(yawPrev, yaw) / dt, 1f - Mathf.Exp(-10f * dt)); yawPrev = yaw;
            float yawAhead = yaw + Mathf.Clamp(yawRate * lookAhead, -90f, 90f);
            // и где будет точка взгляда (герой падает, едет на площадке): линия оттуда тоже должна быть свободна
            focusVel = Vector3.Lerp(focusVel, (focus - focusPrev) / dt, 1f - Mathf.Exp(-10f * dt)); focusPrev = focus;
            Vector3 focusAhead = focus + Vector3.ClampMagnitude(focusVel * lookAhead, 1.5f);
            bool moveAhead = (focusAhead - focus).sqrMagnitude > 0.01f;
            // 1) подъём наклона: мгновенно вверх цель, вниз — только с запасом и выдержкой (гистерезис)
            float need = NeededRaise(yaw);
            if (Mathf.Abs(yawAhead - yaw) > 2f) need = Mathf.Max(need, Mathf.Max(NeededRaise(yawAhead), NeededRaise((yaw + yawAhead) * 0.5f)));
            if (moveAhead) { origin = focusAhead; need = Mathf.Max(need, NeededRaise(yawAhead)); origin = focus; }
            if (need >= raiseTarget) { raiseTarget = need; releaseTimer = 0f; }
            else if (need <= raiseTarget - releaseMargin) { releaseTimer += dt; if (releaseTimer >= releaseDelay) { raiseTarget = need; releaseTimer = 0f; } }
            else releaseTimer = 0f;
            raise = Mathf.SmoothDamp(raise, raiseTarget, ref raiseVel, avoidSmooth, raiseMaxSpeed, dt);
            // 2) дальность: мягкий широкий каст — плавно; жёсткий тонкий — предел, внутрь не входить
            float p = PitchNow;
            float soft = Mathf.Min(distance, Free(p, softRadius, yaw, true));
            if (Mathf.Abs(yawAhead - yaw) > 2f) soft = Mathf.Min(soft, Free(p, clearance, yawAhead, true));
            if (moveAhead) { origin = focusAhead; soft = Mathf.Min(soft, Free(p, clearance, yawAhead, true)); origin = focus; }
            float hard = Mathf.Min(distance, Free(p, clearance, yaw, false));
            float tgt = Mathf.Min(soft, hard);
            float time = tgt < distNow ? avoidSmooth * 0.35f : avoidSmooth;            // к преграде — быстрее, назад — мягче
            distNow = Mathf.SmoothDamp(distNow, tgt, ref distVel, time, tgt < distNow ? pullMaxSpeed : pullMaxSpeed * 0.7f, dt);
            if (distNow > hard) { distNow = hard; distVel = Mathf.Min(distVel, 0f); }
        }

        /// <summary>Сколько градусов поднять наклон от наклона игрока, чтобы за героем было свободно.
        /// Ищет снизу вверх шагом 4°; держание — гистерезисом в Avoid.</summary>
        float NeededRaise(float yawDeg)
        {
            float enough = Mathf.Max(minDistance, distance * enoughFree);
            float bestRaise = 0f, bestFree = -1f;
            float top = Mathf.Max(0f, maxPitch - pitch);
            for (float r = 0f; ; r += 4f)
            {
                float rr = Mathf.Min(r, top);
                float free = Free(pitch + rr, softRadius, yawDeg, true);
                if (free >= enough) return rr;
                if (free > bestFree + 0.05f) { bestFree = free; bestRaise = rr; }
                if (rr >= top) break;
            }
            return bestRaise;
        }

        static readonly RaycastHit[] hits = new RaycastHit[48];
        readonly Dictionary<Collider, bool> sizeOk = new Dictionary<Collider, bool>();

        /// <summary>Твёрдое для камеры: не триггер, не подвижное на физике (герой, рука, альпинист, предметы), не мелочь.</summary>
        public bool Solid(Collider c)
        {
            if (!c || c.isTrigger) return false;
            var rb = c.attachedRigidbody;
            if (rb && !rb.isKinematic) return false;
            if (target && c.transform.IsChildOf(target.transform.root)) return false;
            if (!sizeOk.TryGetValue(c, out bool ok))
            {
                var s = c.bounds.size;
                ok = c is TerrainCollider || Mathf.Max(s.x, Mathf.Max(s.y, s.z)) >= minSolidSize;
                sizeOk[c] = ok;
            }
            return ok;
        }

        /// <summary>Свободная дальность за героем при наклоне pitchDeg: центр камеры не ближе radius к твёрдому.
        /// Сначала тонкий луч от точки взгляда — до первой преграды (линия на героя чистая); потом от того места к герою
        /// шагами по 5 см — первое, где шар radius не касается твёрдого. Сфер-каст из точки взгляда не годится:
        /// герой лежит вплотную к перилам / склону, и шар «чиркает» по ним с нулевой дистанции.
        /// «Толстая» (fat) — для упреждения: линия ещё и шаром fatRadius, начиная с fatStart от героя (у самого героя — тонкий луч),
        /// чтобы гребень или балку, к которым линия подходит вплотную, увидеть до того, как они её перекроют.</summary>
        public float Free(float pitchDeg, float radius) => Free(pitchDeg, radius, yaw, false);
        public float Free(float pitchDeg, float radius, float yawDeg, bool fat)
        {
            Vector3 focus = origin;
            Vector3 back = -(Quaternion.Euler(pitchDeg, yawDeg, 0f) * Vector3.forward);
            float d = distance;
            int n = Physics.RaycastNonAlloc(focus, back, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (hits[i].distance < d && Solid(hits[i].collider)) d = hits[i].distance - 0.02f;
            if (fat && d > fatStart)
            {
                n = Physics.SphereCastNonAlloc(focus + back * fatStart, fatRadius, back, hits, d - fatStart, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                    if (hits[i].distance > 1e-4f && fatStart + hits[i].distance < d && Solid(hits[i].collider)) d = fatStart + hits[i].distance;
            }
            for (; d > 0.05f; d -= 0.05f)
                if (!Touches(focus + back * d, radius)) break;
            return Mathf.Max(0.05f, d);
        }

        static readonly Collider[] over = new Collider[32];
        bool Touches(Vector3 p, float radius)
        {
            int n = Physics.OverlapSphereNonAlloc(p, radius, over, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Solid(over[i])) return true;
            return false;
        }

        void Apply()
        {
            var rot = Quaternion.Euler(avoidSolids ? PitchNow : pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * (avoidSolids ? DistanceNow : distance), rot);
        }
    }
}
