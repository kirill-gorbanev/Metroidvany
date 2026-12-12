using System.Text;
using Fortress.Hero.Arm2;
using Fortress.Platformer;
using UnityEditor;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>БОТ И СТОРОЖА ЛАБОРАТОРИИ ПЛОЩАДОК (design/platform_lab.md, 2026-12-09). Сцена PlatformLab, в Play. Шагает сам: площадки
    /// (PfMover, порядок −100) → блоки героя (−50) → физика, шаг 0.005 с, кадр ввода — два шага. Каждая строка таблицы стыков — свой
    /// метод (короткий замер, свой вызов): RowA — тело лежит, рука свободна; RowB — свободная рука за курсором; RowC — держится
    /// за свою площадку; RowD — действие на площадке в сравнении с полом; RowE(i) — тело на одной опоре, кисть на другой.
    /// Сторожа меряются на каждом шаге физики В СИСТЕМЕ ОТСЧЁТА ОПОРЫ: уход, курс, наклон, скорость и вращение относительно неё,
    /// рука сверх своей длины, вход в твёрдое.</summary>
    public static class PlatformLabSim
    {
        const int ScreenW = 1920, ScreenH = 1080, StepsPerFrame = 2;
        static Arm2Hero H; static float Dt, simT; static SimulationMode savedMode; static float savedSleep; static bool savedAutoOff, lastLmb;
        static Watch W;
        /// <summary>Строка В: писать след первых 0.4 с после нажатия ЛКМ (для разбора).</summary>
        public static bool TraceC;

        static string Begin()
        {
            if (!EditorApplication.isPlaying) return "нужен Play (сцена PlatformLab)";
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "PlatformLab") return "замеры лаборатории идут только в сцене PlatformLab";
            H = Arm2Hero.Live;
            if (!H || !H.body || !H.body.Rb || !H.arm || !H.grip) return "героя Arm2 в сцене нет или он не запущен";
            Application.runInBackground = true;
            Dt = Time.fixedDeltaTime; savedMode = Physics.simulationMode; savedSleep = H.body.Rb.sleepThreshold;
            H.body.Rb.sleepThreshold = 0f;                              // сон прятал бы медленное сползание
            Arm2Hero.Manual = true; Physics.simulationMode = SimulationMode.Script; savedAutoOff = Arm2Auto.Off; Arm2Auto.Off = true;
            W = null; lastLmb = false; simT = 0f;
            return null;
        }
        static void End()
        {
            if (H) Load(false);
            foreach (var m in PfMover.All) m.ResetPhase();
            if (H) { H.body.Rb.sleepThreshold = savedSleep; H.PlaceAtStart(Vector3.up * (Arm2Body.Height * 0.5f + 0.01f), Quaternion.identity); if (H.cam) H.cam.ResetView(); }
            Physics.simulationMode = savedMode == SimulationMode.Script ? SimulationMode.FixedUpdate : savedMode;
            Arm2Hero.Manual = false; Arm2Auto.Off = savedAutoOff; W = null;
        }
        static void Step()
        {
            foreach (var m in PfMover.All) m.FixedStep(Dt);
            H.FixedStep(Dt);
            if (PfClimber.Live) PfClimber.Live.FixedStep(Dt);
            Physics.Simulate(Dt); simT += Dt;
            W?.Sample();
        }
        static void Frame(Vector3 cursorWorld, bool lmb, Vector2 delta)
        {
            Vector3 vp = H.intent.cam.WorldToViewportPoint(cursorWorld);
            var f = new Arm2InputFrame { dt = Dt * StepsPerFrame, pos = new Vector2(vp.x * ScreenW, vp.y * ScreenH), screenW = ScreenW, screenH = ScreenH,
                                         lmb = lmb, lmbDown = lmb && !lastLmb, delta = delta };
            lastLmb = lmb;
            H.FrameStep(f); H.LateStep(f.dt);
            for (int k = 0; k < StepsPerFrame; k++) Step();
        }
        /// <summary>Держать ввод sec секунд; курсор — функция (точка мира на каждый кадр).</summary>
        static void Hold(System.Func<Vector3> cursor, float sec, bool lmb, Vector2 delta)
        { int n = Mathf.RoundToInt(sec / (Dt * StepsPerFrame)); for (int i = 0; i < n; i++) Frame(cursor(), lmb, delta); }
        static void Reset() { foreach (var m in PfMover.All) m.ResetPhase(); simT = 0f; lastLmb = false; }

        static readonly Collider[] hits = new Collider[32];
        static float BodyPen()
        {
            var rb = H.body.Rb; float worst = 0f; Vector3 pos = rb.position; Quaternion rot = rb.rotation;
            int n = Physics.OverlapSphereNonAlloc(pos, 0.3f, hits, ~0, QueryTriggerInteraction.Ignore);
            foreach (var mine in H.body.GetComponents<Collider>())
                for (int i = 0; i < n; i++)
                {
                    var c = hits[i]; if (!c || c.transform.IsChildOf(H.transform) || c.GetComponentInParent<Fortress.Hero.Proto.ProtoHold>()) continue;
                    var crb = c.attachedRigidbody; Vector3 cp = crb ? crb.position : c.transform.position; Quaternion cr = crb ? crb.rotation : c.transform.rotation;
                    // коллайдер-ребёнок тела физики: его поза — через позу тела (Transform при ручном шаге отстаёт)
                    if (crb && c.transform != crb.transform) { cp = crb.position + crb.rotation * crb.transform.InverseTransformPoint(c.transform.position); cr = crb.rotation * (Quaternion.Inverse(crb.transform.rotation) * c.transform.rotation); }
                    if (Physics.ComputePenetration(mine, pos, rot, c, cp, cr, out _, out float d)) worst = Mathf.Max(worst, d);
                }
            return worst;
        }
        static float ArmPen()
        {
            float worst = 0f;
            foreach (var c in H.arm.colliders)
            {
                var rb = c.attachedRigidbody; Vector3 pos = rb.position; Quaternion rot = rb.rotation;
                int n = Physics.OverlapSphereNonAlloc(pos + rot * new Vector3(0f, 0f, 0.16f), 0.26f, hits, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var o = hits[i]; if (!o || o.attachedRigidbody == H.arm.upper || o.attachedRigidbody == H.arm.fore) continue;
                    var orb = o.attachedRigidbody; Vector3 op = orb ? orb.position : o.transform.position; Quaternion oq = orb ? orb.rotation : o.transform.rotation;
                    if (orb && o.transform != orb.transform) { op = orb.position + orb.rotation * orb.transform.InverseTransformPoint(o.transform.position); oq = orb.rotation * (Quaternion.Inverse(orb.transform.rotation) * o.transform.rotation); }
                    if (Physics.ComputePenetration(c, pos, rot, o, op, oq, out _, out float d) && d > worst) worst = d;
                }
            }
            return worst;
        }

        /// <summary>СТОРОЖА одного отрезка: всё — в системе отсчёта frame (null — мир), на каждом шаге физики.</summary>
        class Watch
        {
            public Rigidbody frame;
            public float drift, driftAt, yaw, tilt, relSpeed, relSpeedAt, relSpin, worldSpeed, worldSpin, stretch, pen, slip, path; public int steps, gripSteps, hangSteps;
            Vector3 start, prev, hand0; float yaw0, prevYaw; bool g0; float t0;
            public Watch(Rigidbody frame) { this.frame = frame; start = prev = Rel(); yaw0 = prevYaw = RelYaw(); t0 = simT; }
            public Vector3 Rel() { var rb = H.body.Rb; return frame ? Quaternion.Inverse(frame.rotation) * (rb.position - frame.position) : rb.position; }
            public float RelYaw() { float y = H.body.YawRb(0f); return frame ? Mathf.DeltaAngle(frame.rotation.eulerAngles.y, y) : y; }
            Vector3 RelPoint(Vector3 w) => frame ? Quaternion.Inverse(frame.rotation) * (w - frame.position) : w;
            public void Sample()
            {
                var rb = H.body.Rb; Vector3 p = Rel(); float y = RelYaw(); steps++;
                float d = (p - start).magnitude; if (d > drift) { drift = d; driftAt = simT - t0; }
                float v = (p - prev).magnitude / Dt; if (v > relSpeed) { relSpeed = v; relSpeedAt = simT - t0; }
                path += (p - prev).magnitude; prev = p;
                yaw = Mathf.Max(yaw, Mathf.Abs(Mathf.DeltaAngle(yaw0, y)));
                relSpin = Mathf.Max(relSpin, Mathf.Abs(Mathf.DeltaAngle(prevYaw, y)) / Dt); prevYaw = y;
                tilt = Mathf.Max(tilt, Vector3.Angle(rb.rotation * Vector3.up, Vector3.up));
                worldSpeed = Mathf.Max(worldSpeed, rb.linearVelocity.magnitude); worldSpin = Mathf.Max(worldSpin, rb.angularVelocity.magnitude * Mathf.Rad2Deg);
                stretch = Mathf.Max(stretch, (H.arm.HandPos - H.intent.ShoulderWorld()).magnitude - H.intent.L);
                pen = Mathf.Max(pen, Mathf.Max(BodyPen(), ArmPen()));
                if (H.state.gripped) { gripSteps++; if (H.state.hanging) hangSteps++; }
                if (H.state.gripped) { Vector3 hl = RelPoint(H.arm.HandPos); if (!g0) { g0 = true; hand0 = hl; } slip = Mathf.Max(slip, (hl - hand0).magnitude); } else g0 = false;
            }
            public float End => (Rel() - start).magnitude;
            public float EndYaw => Mathf.Abs(Mathf.DeltaAngle(yaw0, RelYaw()));
            public string Text => $"уход макс {drift * 1000f:F0} мм (на {driftAt:F1} с), в конце {End * 1000f:F0} мм | курс макс {yaw:F1}°, в конце {EndYaw:F1}° | наклон {tilt:F1}° | " +
                                  $"скорость относительно опоры макс {relSpeed:F2} м/с (на {relSpeedAt:F1} с), вращение {relSpin:F0} °/с | в мире до {worldSpeed:F1} м/с, {worldSpin:F0} °/с | " +
                                  $"рука сверх длины {stretch * 100f:+0.0;-0.0} см | в твёрдом {pen * 1000f:F1} мм";
        }

        static PfMover Mv(string name) { var g = GameObject.Find(name); return g ? g.GetComponent<PfMover>() : null; }
        static Vector3 World(Rigidbody f, Vector3 l) => f ? f.position + f.rotation * l : l;
        static Vector3 Local(Rigidbody f, Vector3 w) => f ? Quaternion.Inverse(f.rotation) * (w - f.position) : w;
        static void Place(Rigidbody f, Vector3 local, float yaw)
        {
            Vector3 p = World(f, local) + Vector3.up * (Arm2Body.Height * 0.5f + 0.01f); Quaternion r = (f ? f.rotation : Quaternion.identity) * Quaternion.Euler(0f, yaw, 0f);
            var cl = PfClimber.Live; if (cl) cl.TeleportWith(() => H.PlaceAtStart(p, r)); else H.PlaceAtStart(p, r);
            if (H.cam) H.cam.ResetView();
        }
        static string Save(string name, string text)
        {
            try { System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../tools/herosim/out/platform_lab_" + name + ".txt")), text); } catch { }
            return text;
        }
        const float Top = 0.02f;      // верх плиты над центром её тела
        // Места на площадках: герой лицом ВДОЛЬ длинной стороны, чтобы перед плечом было 0.5 м плиты (вертушка шириной 0.72 м:
        // поперёк неё кисть в 0.3 м перед плечом уже на кромке — это другой стык, «хват за край»).
        static (string name, string mover, Vector3 local, float yaw)[] Spots => new[] {
            ("А1 челнок, лицом по ходу", PlatformLabBuilder.S1Car, new Vector3(-0.2f, Top, -0.1f), 90f),
            ("А1 челнок, лицом поперёк хода", PlatformLabBuilder.S1Car, new Vector3(-0.1f, Top, -0.2f), 0f),
            ("А2 вертушка, 0.45 м от оси, лицом наружу", PlatformLabBuilder.S2Spin, new Vector3(0.45f, Top, 0.1f), 90f),
            ("А2 вертушка, 0.80 м от оси, лицом к оси", PlatformLabBuilder.S2Spin, new Vector3(0.80f, Top, -0.1f), -90f),
            ("А3 вверх-вниз", PlatformLabBuilder.S3Car, new Vector3(-0.2f, Top, -0.1f), 90f) };
        /// <summary>Точка на опоре (в её осях) перед плечом: ahead — вперёд по курсу тела, side — вправо.</summary>
        static Vector3 Ahead(Rigidbody f, float ahead, float side, float y)
        {
            var rot = H.body.Rb.rotation; Vector3 fw = rot * Vector3.forward; fw.y = 0f; fw.Normalize(); Vector3 rt = new Vector3(fw.z, 0f, -fw.x);
            Vector3 l = Local(f, H.intent.ShoulderWorld() + fw * ahead + rt * side); l.y = y; return l;
        }

        /// <summary>СТРОКА А: тело лежит на площадке, рука свободна, ввода нет — полный цикл площадки (стоянка, разгон, ход, торможение).</summary>
        public static string RowA()
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder("СТРОКА А — тело лежит на площадке, рука свободна, один цикл 10.2 с\n"); int bad = 0;
            try
            {
                foreach (var (name, mover, local, yaw) in Spots)
                {
                    var mv = Mv(mover); if (!mv) { sb.Append(name + ": нет площадки " + mover + "\n"); bad++; continue; }
                    Reset(); Place(mv.Rb, local, yaw);
                    Hold(() => H.arm.HandPos, 0.6f, false, Vector2.zero);
                    W = new Watch(mv.Rb);
                    Hold(() => H.arm.HandPos, 2f * (PlatformLabBuilder.MoveTime + PlatformLabBuilder.Dwell), false, Vector2.zero);
                    bool ok = W.drift < 0.02f && W.yaw < 2f && W.tilt < 3f && W.relSpeed < 0.05f && W.relSpin < 10f && W.pen < 0.005f;
                    if (!ok) bad++;
                    sb.Append($"{name}: {(ok ? "ок" : "ПЛОХО")} | {W.Text}\n"); W = null;
                }
                sb.Append(bad == 0 ? "ИТОГО: всё ок\n" : $"ИТОГО: плохо в {bad} строках\n");
                sb.Append("пороги: уход < 20 мм, курс < 2°, наклон < 3°, скорость относительно опоры < 0.05 м/с, вращение относительно неё < 10 °/с, в твёрдом < 5 мм\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e + "\n"); }
            finally { End(); }
            return Save("A", sb.ToString());
        }

        /// <summary>СТРОКА Б: свободная рука идёт за курсором. Курсор — точка НА ПЛОЩАДКЕ (в её осях), раз в секунду переходит между
        /// двумя местами перед плечом; меряется, где кисть относительно точки под курсором после 0.5 с стояния цели. На полу — то же.</summary>
        public static string RowB()
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder("СТРОКА Б — свободная рука за курсором на площадке (цель стоит на площадке), один цикл\n"); int bad = 0;
            try
            {
                float floorLag = 0f;
                var spots = new System.Collections.Generic.List<(string, string, Vector3, float)> { ("пол (для сравнения)", null, new Vector3(0f, 0f, -3f), 0f) };
                spots.AddRange(Spots);
                foreach (var (name, mover, local, yaw) in spots)
                {
                    var mv = mover != null ? Mv(mover) : null; var f = mv ? mv.Rb : null;
                    Reset(); Place(f, local, yaw);
                    Hold(() => H.arm.HandPos, 0.4f, false, Vector2.zero);
                    // две цели перед плечом, в осях опоры
                    Vector3 a = Ahead(f, 0.32f, -0.12f, local.y), b = Ahead(f, 0.22f, 0.10f, local.y);
                    W = new Watch(f); float lag = 0f, lagMove = 0f; int n = Mathf.RoundToInt(2f * (PlatformLabBuilder.MoveTime + PlatformLabBuilder.Dwell) / (Dt * StepsPerFrame));
                    for (int i = 0; i < n; i++)
                    {
                        float t = i * Dt * StepsPerFrame, u = t % 1f; Vector3 cl = ((int)t & 1) == 0 ? a : b;
                        Frame(World(f, cl), false, Vector2.zero);
                        Vector3 d = Local(f, H.arm.HandPos) - cl; d.y = 0f;
                        if (u > 0.5f) { lag = Mathf.Max(lag, d.magnitude); if (mv && (mv.Moving || Mathf.Abs(mv.Rb.angularVelocity.y) > 0.05f)) lagMove = Mathf.Max(lagMove, d.magnitude); }
                    }
                    if (f == null) floorLag = lag;
                    bool ok = lag < floorLag + 0.02f && W.pen < 0.005f && W.drift < 0.02f;
                    if (!ok) bad++;
                    sb.Append($"{name}: {(ok ? "ок" : "ПЛОХО")} | кисть от точки под курсором (цель стоит 0.5 с): макс {lag * 1000f:F0} мм{(f ? $", из них на ходу {lagMove * 1000f:F0} мм" : "")} | тело: {W.Text}\n"); W = null;
                }
                sb.Append(bad == 0 ? "ИТОГО: всё ок\n" : $"ИТОГО: плохо в {bad} строках\n");
                sb.Append("пороги: кисть от цели не дальше, чем на полу, + 20 мм; тело не сдвинуто > 20 мм; в твёрдом < 5 мм\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e + "\n"); }
            finally { End(); }
            return Save("B", sb.ToString());
        }

        /// <summary>СТРОКА В: тело на площадке, кисть держит её же перед собой — полный цикл с зажатой ЛКМ, жестов нет.</summary>
        public static string RowC()
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder("СТРОКА В — держится за свою площадку, один цикл с зажатой ЛКМ\n"); int bad = 0;
            try
            {
                foreach (var (name, mover, local, yaw) in Spots)
                {
                    var mv = Mv(mover); var f = mv.Rb;
                    Reset(); Place(f, local, yaw);
                    Hold(() => H.arm.HandPos, 0.3f, false, Vector2.zero);
                    Vector3 cl = Ahead(f, 0.3f, 0f, local.y);
                    Hold(() => World(f, cl), 0.3f, false, Vector2.zero);
                    if (TraceC)
                    {
                        Vector3 q0 = Local(f, H.body.Rb.position);
                        for (float t = 0f; t < 0.4f; t += 0.02f)
                        {
                            Hold(() => World(f, cl), 0.02f, true, Vector2.zero); var st = H.state; Vector3 q = Local(f, H.body.Rb.position) - q0;
                            sb.Append($"   {t:F2} тело {q.x * 100f:+0.0;-0.0} {q.y * 100f:+0.0;-0.0} {q.z * 100f:+0.0;-0.0} см хват {(st.gripped ? (st.gripBody ? st.gripBody.name : "мир") : "-")} [{Arm2Grip.Last}] длина {H.intent.TangentLength(H.arm.HandPos, st.pullNormal):F2} хочет {st.pullLength:F2} мин {st.pullMin:F2} тяга {st.pullVec.magnitude:F0} подъём {(H.arm.Climbing ? 1 : 0)} {st.liftForce:F0} вис {(st.hanging ? 1 : 0)} {st.carryForce:F0} стена {(st.gripWall ? 1 : 0)} кисть {Local(f, H.arm.HandPos)} плечо {Local(f, H.intent.ShoulderWorld())} нормаль тяги {st.pullNormal} сила {st.pullVec} курс {H.body.YawRb(0f):F0} цель {st.yawTarget:F0} наклон {Vector3.Angle(H.body.Rb.rotation * Vector3.up, Vector3.up):F0} v {H.body.Rb.linearVelocity}\n");
                        }
                    }
                    else Hold(() => World(f, cl), 0.4f, true, Vector2.zero);
                    bool got = H.state.gripped && H.state.gripBody == f;
                    W = new Watch(f);
                    Hold(() => World(f, cl), 2f * (PlatformLabBuilder.MoveTime + PlatformLabBuilder.Dwell) - 1f, true, Vector2.zero);
                    bool held = H.state.gripped;
                    bool ok = got && held && W.drift < 0.02f && W.yaw < 2f && W.tilt < 3f && W.relSpeed < 0.05f && W.slip < 0.005f && W.pen < 0.005f && W.stretch < 0.06f;
                    if (!ok) bad++;
                    sb.Append($"{name}: {(ok ? "ок" : "ПЛОХО")} | взялся за свою площадку: {(got ? "да" : "НЕТ")}, хват {(held ? "цел" : "ОТПУЩЕН")} | кисть съехала {W.slip * 1000f:F1} мм | {W.Text}\n"); W = null;
                }
                sb.Append(bad == 0 ? "ИТОГО: всё ок\n" : $"ИТОГО: плохо в {bad} строках\n");
                sb.Append("пороги: как у строки А; кисть по площадке съезжает < 5 мм; рука сверх длины < 6 см\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e + "\n"); }
            finally { End(); }
            return Save("C", sb.ToString());
        }

        /// <summary>СТРОКА Г: действие на площадке в сравнении с полом. Один и тот же сценарий: хват перед собой за 0.3 с до начала хода
        /// площадки, «на себя» 120 px на её разгоне, удержание, жест вбок 100 px, удержание, отпустил, 1 с лежит.</summary>
        public static string RowD()
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder("СТРОКА Г — действие на площадке в сравнении с полом (хват, «на себя» 120 px, вбок 100 px, отпустил)\n"); int bad = 0;
            try
            {
                float pull0 = 0f, yaw0 = 0f, after0 = 0f;
                var spots = new System.Collections.Generic.List<(string, string, Vector3, float)> { ("пол (для сравнения)", null, new Vector3(0f, 0f, -3f), 0f) };
                spots.AddRange(Spots);
                foreach (var (name, mover, local, yaw) in spots)
                {
                    var mv = mover != null ? Mv(mover) : null; var f = mv ? mv.Rb : null;
                    Reset(); Place(f, local, yaw);
                    Hold(() => H.arm.HandPos, 0.4f, false, Vector2.zero);
                    Vector3 cl = Ahead(f, 0.45f, 0f, local.y);
                    Hold(() => World(f, cl), PlatformLabBuilder.Dwell - 0.4f - 0.7f, false, Vector2.zero);
                    Hold(() => World(f, cl), 0.4f, true, Vector2.zero);
                    bool got = H.state.gripped && H.state.gripBody == f;
                    W = new Watch(f); Vector3 r0 = W.Rel(); float y0 = W.RelYaw();
                    Hold(() => World(f, cl), 0.6f, true, new Vector2(0f, -2f)); Hold(() => World(f, cl), 0.6f, true, Vector2.zero);
                    float pulled = (W.Rel() - r0).magnitude;
                    Hold(() => World(f, cl), 0.5f, true, new Vector2(2f, 0f)); Hold(() => World(f, cl), 0.6f, true, Vector2.zero);
                    float turned = Mathf.DeltaAngle(y0, W.RelYaw()); float slip = W.slip;
                    Hold(() => H.arm.HandPos, 0.3f, false, Vector2.zero); Vector3 r1 = W.Rel();
                    Hold(() => H.arm.HandPos, 1f, false, Vector2.zero);
                    float after = (W.Rel() - r1).magnitude;
                    if (f == null) { pull0 = pulled; yaw0 = turned; after0 = after; }
                    bool ok = got && Mathf.Abs(pulled - pull0) < 0.1f * Mathf.Max(pull0, 0.05f) && Mathf.Abs(Mathf.DeltaAngle(turned, yaw0)) < 5f && after < after0 + 0.02f && slip < 0.005f && W.pen < 0.005f && W.stretch < 0.06f;
                    if (!ok) bad++;
                    sb.Append($"{name}: {(ok ? "ок" : "ПЛОХО")} | хват: {(got ? "да" : "НЕТ")} | «на себя»: тело прошло по опоре {pulled * 100f:F1} см{(f ? $" (на полу {pull0 * 100f:F1})" : "")} | вбок: курс относительно опоры {turned:+0.0;-0.0}°{(f ? $" (на полу {yaw0:+0.0;-0.0})" : "")} | кисть съехала {slip * 1000f:F1} мм | после отпускания 1 с: уход {after * 1000f:F0} мм | наклон {W.tilt:F1}° | рука сверх длины {W.stretch * 100f:+0.0;-0.0} см | в твёрдом {W.pen * 1000f:F1} мм\n"); W = null;
                }
                sb.Append(bad == 0 ? "ИТОГО: всё ок\n" : $"ИТОГО: плохо в {bad} строках\n");
                sb.Append("пороги: путь тяги отличается от пола < 10 %, курс < 5°, после отпускания уход не больше, чем на полу, + 20 мм\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e + "\n"); }
            finally { End(); }
            return Save("D", sb.ToString());
        }

        /// <summary>СЛЕД (для разбора причины): герой на площадке, хват перед собой на ahead м, ЛКМ держится seconds секунд после
        /// idle секунд покоя; строка каждые 0.02 с — место и курс относительно опоры и что делает рука. prev — площадка, за которую
        /// подержаться перед этим (проверка, не тянется ли состояние с прошлого хвата).</summary>
        public static string Trace(string mover, Vector3 local, float yaw, float ahead, float idle, float seconds, string prev = null)
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder();
            try
            {
                Reset();
                if (prev != null)
                {
                    var pm = Mv(prev).Rb; Place(pm, new Vector3(-0.2f, Top, -0.1f), 90f); Hold(() => H.arm.HandPos, 0.3f, false, Vector2.zero);
                    Vector3 pc = Ahead(pm, 0.3f, 0f, Top); Hold(() => World(pm, pc), 0.3f, false, Vector2.zero); Hold(() => World(pm, pc), 1.5f, true, Vector2.zero);
                    sb.Append($"до этого: хват за {prev}: {H.state.gripped}\n");
                    Reset();
                }
                var f = Mv(mover).Rb; Place(f, local, yaw);
                Hold(() => H.arm.HandPos, 0.3f, false, Vector2.zero);
                Vector3 cl = Ahead(f, ahead, 0f, local.y);
                Hold(() => World(f, cl), idle, false, Vector2.zero);
                W = new Watch(f); Vector3 r0 = W.Rel(); float y0 = W.RelYaw();
                for (float t = 0f; t < seconds; t += 0.02f)
                {
                    Hold(() => World(f, cl), 0.02f, true, Vector2.zero);
                    var st = H.state; Vector3 r = W.Rel() - r0;
                    if (t < 0.8f || Mathf.RoundToInt(t / 0.02f) % 10 == 0)
                        sb.Append($"{simT:F2} тело {r.x * 100f:+0.0;-0.0} {r.y * 100f:+0.0;-0.0} {r.z * 100f:+0.0;-0.0} см курс {Mathf.DeltaAngle(y0, W.RelYaw()):+0.0;-0.0}° (цель {Mathf.DeltaAngle(H.body.YawRb(0f), st.yawTarget):+0.0;-0.0}) хват {(st.gripped ? (st.gripBody ? st.gripBody.name : "мир") : "-")} {Arm2Grip.Last} длина {H.intent.TangentLength(H.arm.HandPos, st.pullNormal):F2} хочет {st.pullLength:F2} тяга {st.pullVec.magnitude:F0} подъём {(H.arm.Climbing ? 1 : 0)} {st.liftForce:F0} вис {(st.hanging ? 1 : 0)} {st.carryForce:F0} опора {(H.arm.Supported ? 1 : 0)} v {H.body.Rb.linearVelocity.magnitude:F2} w {H.body.Rb.angularVelocity.magnitude * Mathf.Rad2Deg:F0}\n");
                }
                sb.Append(W.Text + "\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e + "\n"); }
            finally { End(); }
            return Save("trace", sb.ToString());
        }

        static readonly Vector3 ClimberHome = new Vector3(0.75f, 0.15f, 0.1f);
        /// <summary>ГРУЗ: посадить альпиниста на спину (тем же крюком, что по F: PfClimber.Hook, ждём, пока сядет) или снять и вернуть
        /// на его место на полу. Постановка для замера, не движение в игре.</summary>
        static bool Load(bool on)
        {
            var cl = PfClimber.Live; if (!cl) return false;
            var crb = cl.GetComponent<Rigidbody>();
            if (!on)
            {
                if (cl.Hooked) cl.Unhook(null);
                crb.position = ClimberHome; crb.rotation = Quaternion.identity; cl.transform.SetPositionAndRotation(ClimberHome, Quaternion.identity);
                crb.linearVelocity = Vector3.zero; crb.angularVelocity = Vector3.zero; Physics.SyncTransforms();
                return true;
            }
            if (cl.Seated) return true;
            if (cl.Hooked) cl.Unhook(null);
            H.PlaceAtStart(new Vector3(0f, Arm2Body.Height * 0.5f + 0.01f, 0f), Quaternion.identity);
            crb.position = ClimberHome; crb.rotation = Quaternion.identity; cl.transform.SetPositionAndRotation(ClimberHome, Quaternion.identity);
            crb.linearVelocity = Vector3.zero; crb.angularVelocity = Vector3.zero; Physics.SyncTransforms();
            Hold(() => H.arm.HandPos, 0.4f, false, Vector2.zero);
            if (!cl.Hook()) return false;
            for (float t = 0f; t < 5f && cl.Hooked && !cl.Seated; t += 0.1f) Hold(() => H.arm.HandPos, 0.1f, false, Vector2.zero);
            Hold(() => H.arm.HandPos, 0.3f, false, Vector2.zero);
            return cl.Seated;
        }

        /// <summary>Что касается тела героя прямо сейчас (для разбора): число касаний, сколько из них «опора» (нормаль вверх), чьи.</summary>
        static string Contacts()
        {
            var bc = H.arm.bodyContact; if (!bc) return "нет"; int up = 0; var names = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < bc.count; i++) { if (bc.normals[i].y > 0.3f) up++; names.Add(bc.bodies[i] ? bc.bodies[i].name : "мир"); }
            return $"{bc.count} (опорных {up}, развёрнуто нормалей {bc.flipped}; {string.Join(", ", names)})";
        }

        /// <summary>СТРОКА И: С АЛЬПИНИСТОМ НА СПИНЕ. Тот же сценарий, что строка Г (хват перед собой, «на себя» 120 px на разгоне площадки,
        /// удержание, жест вбок 100 px, отпустил) — на полу и на каждой площадке, без груза и с грузом. Автор 10.12: «с человеком на
        /// спине на движущейся платформе не смог нормально двигаться… какое-то торможение, трение бесконечное».</summary>
        public static string RowI()
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder("СТРОКА И — с альпинистом на спине: действие как в строке Г, без груза и с грузом\n"); int bad = 0;
            try
            {
                var spots = new System.Collections.Generic.List<(string, string, Vector3, float)> { ("пол", null, new Vector3(0f, 0f, -3f), 0f) };
                spots.AddRange(Spots);
                var cl = PfClimber.Live; if (!cl) return "в сцене нет альпиниста (пересобрать лабораторию)";
                foreach (bool load in new[] { false, true })
                {
                    float pull0 = 0f, yaw0 = 0f;
                    foreach (var (name, mover, local, yaw) in spots)
                    {
                        var mv = mover != null ? Mv(mover) : null; var f = mv ? mv.Rb : null;
                        Reset(); bool seated = Load(load); int breaks0 = cl.Breaks;
                        Reset(); Place(f, local, yaw);
                        Hold(() => H.arm.HandPos, 0.4f, false, Vector2.zero);
                        Vector3 cur = Ahead(f, 0.45f, 0f, local.y);
                        Hold(() => World(f, cur), PlatformLabBuilder.Dwell - 0.4f - 0.7f, false, Vector2.zero);
                        Hold(() => World(f, cur), 0.4f, true, Vector2.zero);
                        bool got = H.state.gripped && H.state.gripBody == f; string touch = Contacts();
                        W = new Watch(f); Vector3 r0 = W.Rel(); float y0 = W.RelYaw();
                        Hold(() => World(f, cur), 0.6f, true, new Vector2(0f, -2f)); Hold(() => World(f, cur), 0.6f, true, Vector2.zero);
                        float pulled = (W.Rel() - r0).magnitude;
                        Hold(() => World(f, cur), 0.5f, true, new Vector2(2f, 0f)); Hold(() => World(f, cur), 0.6f, true, Vector2.zero);
                        float turned = Mathf.DeltaAngle(y0, W.RelYaw()); float hangShare = W.gripSteps > 0 ? (float)W.hangSteps / W.gripSteps : 0f;
                        Hold(() => H.arm.HandPos, 0.3f, false, Vector2.zero); Vector3 r1 = W.Rel();
                        Hold(() => H.arm.HandPos, 1f, false, Vector2.zero);
                        float after = (W.Rel() - r1).magnitude;
                        if (f == null) { pull0 = pulled; yaw0 = turned; }
                        bool ok = got && (!load || seated) && cl.Breaks == breaks0 && Mathf.Abs(pulled - pull0) < 0.1f * Mathf.Max(pull0, 0.05f) && Mathf.Abs(Mathf.DeltaAngle(turned, yaw0)) < 5f && hangShare < 0.02f && after < 0.02f && W.pen < 0.005f && W.tilt < 5f;
                        if (!ok) bad++;
                        sb.Append($"{(load ? "С ГРУЗОМ" : "без груза")} | {name}: {(ok ? "ок" : "ПЛОХО")} | {(load ? (seated ? "альпинист на спине" : "альпинист НЕ СЕЛ") + (cl.Breaks > breaks0 ? $", СОРВАЛСЯ ({cl.LastBreakForce:F0} Н)" : $", сила в сочленении до {cl.PeakForce:F0} Н") + " | " : "")}хват: {(got ? "да" : "НЕТ")} | «на себя»: {pulled * 100f:F1} см (на полу {pull0 * 100f:F1}) | вбок: курс {turned:+0.0;-0.0}° (на полу {yaw0:+0.0;-0.0}) | «вис» при хвате: {hangShare * 100f:F0} % шагов | касания тела при хвате: {touch} | после отпускания: уход {after * 1000f:F0} мм | наклон {W.tilt:F1}° | в твёрдом {W.pen * 1000f:F1} мм\n"); W = null;
                    }
                }
                sb.Append(bad == 0 ? "ИТОГО: всё ок\n" : $"ИТОГО: плохо в {bad} строках\n");
                sb.Append("пороги: путь тяги отличается от пола (с тем же грузом) < 10 %, курс < 5°, «вис» при хвате < 2 % шагов, альпинист не срывается, наклон < 5°, в твёрдом < 5 мм\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e + "\n"); }
            finally { End(); }
            return Save("I", sb.ToString());
        }

        // ================= ЖИВОЙ БОТ =================
        // Ручной шаг (всё выше) не повторил жалобу автора 10.12 («с человеком на спине на движущейся платформе — торможение»): значит,
        // дело в том, чем живая игра отличается от ручного шага. Этот бот ничего не шагает сам: игра идёт своим ходом (Update,
        // FixedUpdate, сон тел, схема управления), бот только кладёт кадры ввода в очередь повтора (Arm2Input.StartPlayback) и
        // смотрит состояние раз в кадр редактора. Сценарий — как строка Г: хват перед собой за 0.3 с до хода площадки, «на себя»
        // 120 px, удержание, отпустил. Результат — LiveResult (и файл platform_lab_live.txt).
        public static string LiveResult = "";
        public static bool LiveBusy;
        static int lvPhase; static float lvT0; static bool lvLoad; static Rigidbody lvF; static Vector3 lvLocal, lvR0; static float lvYaw; static string lvName;
        static int lvFrames, lvGrip, lvHang, lvNoSupport, lvMinTouch; static float lvTilt, lvPulled, lvLift; static bool lvGot; static string lvTouch;

        /// <summary>Сколько раз перед замером альпинист срывается со спины (рывок сверх предела сочленения) и цепляется заново.</summary>
        public static int LiveBreaks;
        /// <summary>Альпиниста не переносить: героя поставить рядом с ним там, где он лежит в сцене (как подходит игрок).</summary>
        public static bool LiveHookInPlace;
        /// <summary>Перед замером добиться ПЕРЕВЁРНУТЫХ нормалей касаний тела с опорой: коллайдеры тела и плиты по очереди выключаются
        /// и включаются (заново вставляются в сцену физики), пока порядок пары не перевернётся. Так в лаборатории повторяется
        /// состояние из записей автора («опоры нет» у лежащего тела).</summary>
        public static bool LiveFlip;
        static int lvFlipTries; static bool lvFlipped;
        static bool FlippedNow() { var bc = H.arm.bodyContact; int up = 0; for (int i = 0; i < bc.count; i++) if (bc.normals[i].y > 0.3f) up++; return bc.count > 0 && (bc.flipped > 0 || up == 0); }
        static int lvBreaksLeft; static float lvBreakT;
        static int LoadBoxes() { int n = 0; foreach (var c in H.body.GetComponentsInChildren<Collider>()) if (c.name.StartsWith("груз")) n++; return n; }
        public static string LiveStart(string mover, Vector3 local, float yaw, bool load)
        {
            if (!EditorApplication.isPlaying) return "нужен Play (сцена PlatformLab)";
            if (LiveBusy) return "живой замер уже идёт";
            H = Arm2Hero.Live; if (!H || !H.body || !H.body.Rb) return "героя нет";
            var cl = PfClimber.Live; if (load && !cl) return "нет альпиниста";
            Application.runInBackground = true;
            lvF = mover != null ? Mv(mover).Rb : null; lvLocal = local; lvYaw = yaw; lvLoad = load; lvName = (mover ?? "пол") + (load ? " С ГРУЗОМ" : " без груза");
            if (cl && cl.Hooked) cl.Unhook(null);
            if (LiveHookInPlace && cl) { var cp = cl.GetComponent<Rigidbody>().worldCenterOfMass; H.PlaceAtStart(new Vector3(cp.x - 0.55f, cp.y + 0.05f, cp.z), Quaternion.identity); }
            else
            {
                H.PlaceAtStart(new Vector3(0f, Arm2Body.Height * 0.5f + 0.01f, 0f), Quaternion.identity);
                if (cl) { var crb = cl.GetComponent<Rigidbody>(); crb.position = ClimberHome; crb.rotation = Quaternion.identity; crb.linearVelocity = Vector3.zero; crb.angularVelocity = Vector3.zero; }
            }
            lvPhase = 0; lvT0 = Time.time; LiveBusy = true; LiveResult = ""; lvBreaksLeft = load ? LiveBreaks : 0;
            lvFrames = lvGrip = lvHang = lvNoSupport = 0; lvMinTouch = 99; lvTilt = lvPulled = lvLift = 0f; lvGot = false; lvTouch = "";
            EditorApplication.update -= LiveTick; EditorApplication.update += LiveTick;
            return "живой замер начат: " + lvName;
        }

        static void LiveDone(string text)
        {
            EditorApplication.update -= LiveTick; LiveBusy = false; LiveResult = text; Save("live", text);
            var cl = PfClimber.Live; if (cl && cl.Hooked) cl.Unhook(null);
        }

        static void LiveTick()
        {
            if (!EditorApplication.isPlaying || !H) { EditorApplication.update -= LiveTick; LiveBusy = false; return; }
            float t = Time.time - lvT0; var cl = PfClimber.Live; var st = H.state;
            Vector3 Rel() => Local(lvF, H.body.Rb.position);
            switch (lvPhase)
            {
                case 0:     // лёг на пол; с грузом — зацепить крюком, как по F
                    if (t < 0.5f) return;
                    if (lvLoad) { if (!cl.Hook()) { LiveDone(lvName + ": крюк не зацепил\n"); return; } }
                    lvPhase = 1; lvT0 = Time.time; return;
                case 1:     // ждём, пока альпинист сядет
                    if (lvLoad && !cl.Seated) { if (t > 6f || !cl.Hooked) LiveDone(lvName + ": альпинист не сел на спину\n"); return; }
                    if (t < 0.5f) return;
                    if (lvBreaksLeft > 0)
                    {   // СРЫВ: рывок альпиниста вверх сверх предела сочленения (как удар или рывок площадки), потом зацепить заново
                        lvBreaksLeft--; cl.GetComponent<Rigidbody>().AddForce(Vector3.up * 120f, ForceMode.Impulse);
                        lvPhase = 10; lvT0 = Time.time; return;
                    }
                    foreach (var m in PfMover.All) m.ResetPhase();
                    PfLab.Place(H, lvF ? lvF.transform : null, lvF ? lvLocal : new Vector3(0f, 0f, -3f), lvYaw);
                    lvPhase = LiveFlip && lvF ? 20 : 2; lvT0 = Time.time; lvFlipTries = 0; lvFlipped = false; return;
                case 20:    // перевставка коллайдеров, пока нормали касаний с плитой не придут перевёрнутыми
                    if (t < 0.4f) return;
                    if (FlippedNow()) { lvFlipped = true; foreach (var m in PfMover.All) m.ResetPhase(); lvPhase = 2; lvT0 = Time.time; return; }
                    if (lvFlipTries >= 12) { LiveDone(lvName + ": перевернуть порядок пары не вышло за 12 попыток\n"); return; }
                    if ((lvFlipTries++ & 1) == 0) foreach (var c in H.body.GetComponents<Collider>()) { c.enabled = false; c.enabled = true; }
                    else { var pc = lvF.GetComponent<Collider>(); pc.enabled = false; pc.enabled = true; }
                    lvT0 = Time.time; return;
                case 10:    // сорвался? подождать, положить рядом, зацепить снова
                    if (t < 1.5f) return;
                    if (cl.Hooked) { LiveDone(lvName + $": рывок не сорвал альпиниста (сила до {cl.PeakForce:F0} Н)\n"); return; }
                    {
                        var crb = cl.GetComponent<Rigidbody>(); crb.position = H.body.Rb.position + new Vector3(0.75f, 0.1f, 0.1f); crb.rotation = Quaternion.identity; crb.linearVelocity = Vector3.zero; crb.angularVelocity = Vector3.zero;
                    }
                    lvPhase = 11; lvT0 = Time.time; return;
                case 11:
                    if (t < 0.8f) return;
                    if (!cl.Hook()) { LiveDone(lvName + ": после срыва крюк не зацепил\n"); return; }
                    lvPhase = 1; lvT0 = Time.time; return;
                case 2:     // стоянка площадки 3 с: за 0.7 с до хода — нажать ЛКМ перед собой (кадры ввода — в очередь повтора)
                    if (t < PlatformLabBuilder.Dwell - 1.1f) return;
                    {
                        Vector3 fw = H.body.Rb.rotation * Vector3.forward; fw.y = 0f; fw.Normalize();
                        Vector3 p = H.intent.ShoulderWorld() + fw * 0.45f; p.y = H.body.Rb.position.y - Arm2Body.Height * 0.5f;
                        Vector3 vp = H.intent.cam.WorldToViewportPoint(p); int w = H.intent.cam.pixelWidth, hh = H.intent.cam.pixelHeight;   // Screen.* здесь — окно редактора, а не игры
                        var fr = new System.Collections.Generic.List<Arm2InputFrame>();
                        for (int i = 0; i < 300; i++)      // 0.4 с — кисть идёт к точке (до этого рукой водила настоящая мышь); 0.4 с — хват; 0.6 с — «на себя» 120 px; 1.2 с — держит; 0.4 с — отпустил
                            fr.Add(new Arm2InputFrame { dt = 0.01f, pos = new Vector2(vp.x * w, vp.y * hh), screenW = w, screenH = hh, lmb = i >= 40 && i < 260, lmbDown = i == 40,
                                                        delta = i >= 80 && i < 140 ? new Vector2(0f, -2f) : Vector2.zero });
                        H.input.StartPlayback(fr);
                        lvR0 = Rel(); lvLift = H.body.Rb.position.y - (lvF ? lvF.position.y + Top : 0f) - Arm2Body.Height * 0.5f;
                    }
                    lvPhase = 3; lvT0 = Time.time; return;
                case 3:     // смотрим раз в кадр
                    if (t < 2.6f)
                    {
                        lvFrames++; var bc = H.arm.bodyContact; int up = 0; for (int i = 0; i < bc.count; i++) if (bc.normals[i].y > 0.3f) up++;
                        if (st.gripped)
                        {
                            lvGrip++; if (st.hanging) lvHang++; if (!H.arm.Supported) lvNoSupport++; lvMinTouch = Mathf.Min(lvMinTouch, up);
                            if (!lvGot) { lvGot = true; lvTouch = Contacts() + "; кисть держит: " + (st.gripBody ? st.gripBody.name : "мир") + (st.gripWall ? " (упор)" : ""); }
                        }
                        lvTilt = Mathf.Max(lvTilt, Vector3.Angle(H.body.Rb.rotation * Vector3.up, Vector3.up));
                        lvPulled = (Rel() - lvR0).magnitude; return;
                    }
                    if (t < 3.2f) return;
                    LiveDone($"{lvName}: {(lvLoad ? $"сила в сочленении до {cl.PeakForce:F0} Н, срывов {cl.Breaks} | " : "")}хват: {(lvGot ? "да" : "НЕТ")} | «на себя» 120 px: тело прошло по опоре {lvPulled * 100f:F1} см | «вис» при хвате: {lvHang} кадров из {lvGrip} | без опоры: {lvNoSupport} | опорных касаний тела при хвате мин {(lvMinTouch == 99 ? 0 : lvMinTouch)}; в момент хвата: {lvTouch} | низ тела над опорой перед хватом {lvLift * 1000f:F0} мм | наклон до {lvTilt:F1}° | нормали перевёрнуты: {(lvFlipped ? "да" : "нет")}, правило «нормаль к своему»: {(Arm2BodyContact.Orient ? "вкл" : "ВЫКЛ")} | срывов до замера {(lvLoad ? LiveBreaks : 0)}, коробок груза на теле героя {LoadBoxes()} | схема {Arm2Scheme.Current} | тело спит: {H.body.Rb.IsSleeping()}\n");
                    return;
            }
        }

        // ---- живой повтор записи автора на площадке: тот же ввод, то же место на площадке, та же фаза её хода ----
        static Arm2Recording rpRec; static float rpAt, rpDur; static StringBuilder rpLog; static bool rpWasGrip, rpWasHang; static int rpGrip, rpHang;
        /// <summary>ПОВТОР ЗАПИСИ ВВОДА ВЖИВУЮ с альпинистом на спине (или без). Герой ставится на площадку mover в точку local (в её осях),
        /// курс yaw — в её осях; фазы площадок сбрасываются; через startAt секунд после сброса (нужная фаза хода) запускается ввод
        /// записи. Пишет, что касается тела в начале каждого хвата и в момент, когда включился «вис».</summary>
        public static string LiveReplay(string file, string mover, Vector3 local, float yaw, float startAt, bool load)
        {
            if (!EditorApplication.isPlaying) return "нужен Play";
            if (LiveBusy) return "живой замер уже идёт";
            H = Arm2Hero.Live; if (!H || !H.body || !H.body.Rb) return "героя нет";
            var cl = PfClimber.Live; if (load && !cl) return "нет альпиниста";
            rpRec = Arm2Recording.Load(System.IO.Path.Combine(Arm2Recording.Dir, file)); rpAt = startAt; rpDur = rpRec.Duration;
            Application.runInBackground = true;
            lvF = Mv(mover).Rb; lvLocal = local; lvYaw = yaw; lvLoad = load; lvName = $"повтор {file} на «{mover}»" + (load ? " С ГРУЗОМ" : " без груза");
            if (cl && cl.Hooked) cl.Unhook(null);
            H.PlaceAtStart(new Vector3(0f, Arm2Body.Height * 0.5f + 0.01f, 0f), Quaternion.identity);
            if (cl) { var crb = cl.GetComponent<Rigidbody>(); crb.position = ClimberHome; crb.rotation = Quaternion.identity; crb.linearVelocity = Vector3.zero; crb.angularVelocity = Vector3.zero; }
            lvPhase = 0; lvT0 = Time.time; LiveBusy = true; LiveResult = ""; rpLog = new StringBuilder(lvName + "\n"); rpWasGrip = rpWasHang = false; rpGrip = rpHang = 0;
            EditorApplication.update -= ReplayTick; EditorApplication.update += ReplayTick;
            return "живой повтор начат: " + lvName;
        }
        static string ContactsFull()
        {
            var bc = H.arm.bodyContact; var sb = new StringBuilder($"{bc.count}:");
            for (int i = 0; i < bc.count; i++) sb.Append($" [{(bc.bodies[i] ? bc.bodies[i].name : "мир")} n=({bc.normals[i].x:F2},{bc.normals[i].y:F2},{bc.normals[i].z:F2}) y{(bc.points[i].y - H.body.Rb.position.y) * 100f:+0;-0}см]");
            return sb.ToString();
        }
        static void ReplayTick()
        {
            if (!EditorApplication.isPlaying || !H) { EditorApplication.update -= ReplayTick; LiveBusy = false; return; }
            float t = Time.time - lvT0; var cl = PfClimber.Live; var st = H.state;
            void Done() { EditorApplication.update -= ReplayTick; LiveBusy = false; LiveResult = rpLog.ToString(); Save("replay", LiveResult); if (cl && cl.Hooked) cl.Unhook(null); }
            switch (lvPhase)
            {
                case 0:
                    if (t < 0.5f) return;
                    if (lvLoad && !cl.Hook()) { rpLog.Append("крюк не зацепил\n"); Done(); return; }
                    lvPhase = 1; lvT0 = Time.time; return;
                case 1:
                    if (lvLoad && !cl.Seated) { if (t > 6f || !cl.Hooked) { rpLog.Append("альпинист не сел\n"); Done(); } return; }
                    if (t < 0.5f) return;
                    foreach (var m in PfMover.All) m.ResetPhase();
                    PfLab.Place(H, lvF.transform, lvLocal, lvYaw);
                    lvPhase = 2; lvT0 = Time.time; return;
                case 2:
                    if (t < rpAt) return;
                    if (rpRec.hasCam && H.cam) H.cam.SetView(rpRec.camYaw, rpRec.camPitch, rpRec.camDist);
                    rpLog.Append($"старт ввода: тело на площадке {Local(lvF, H.body.Rb.position)} (в записи — в мире {rpRec.bodyPos}, сейчас {H.body.Rb.position}), курс {H.body.YawRb(0f):F1}°, наклон {Vector3.Angle(H.body.Rb.rotation * Vector3.up, Vector3.up):F1}°, касания {ContactsFull()}\n");
                    H.input.StartPlayback(rpRec.frames);
                    lvPhase = 3; lvT0 = Time.time; return;
                case 3:
                    if (st.gripped) { rpGrip++; if (st.hanging) rpHang++; }
                    if (st.gripped && !rpWasGrip) rpLog.Append($"  {t:F2} ХВАТ за {(st.gripBody ? st.gripBody.name : "мир")}{(st.gripWall ? " (упор)" : "")}: кисть на площадке {Local(lvF, H.arm.HandPos)}, тело {Local(lvF, H.body.Rb.position)}, касания {ContactsFull()}\n");
                    if (st.hanging && !rpWasHang) rpLog.Append($"  {t:F2} ВИС включился: опора {H.arm.Supported}, касания {ContactsFull()}, несёт {st.carryForce:F0} Н\n");
                    rpWasGrip = st.gripped; rpWasHang = st.hanging;
                    if (t < rpDur + 0.3f) return;
                    rpLog.Append($"ИТОГО: «вис» при хвате {rpHang} кадров из {rpGrip}; тело на площадке в конце {Local(lvF, H.body.Rb.position)}{(lvLoad ? $"; срывов {cl.Breaks}, сила до {cl.PeakForce:F0} Н" : "")}\n");
                    Done(); return;
            }
        }

        static readonly (string name, string body, string grip)[] Cross = {
            ("Д1 тело на настиле, хват за челнок (стенд 5)", PlatformLabBuilder.S5Deck, PlatformLabBuilder.S5Car),
            ("Д2 тело на челноке, хват за настил (стенд 5)", PlatformLabBuilder.S5Car, PlatformLabBuilder.S5Deck),
            ("Д1 тело на настиле начала, хват за челнок (стенд 4)", PlatformLabBuilder.S4Deck, PlatformLabBuilder.S4Car),
            ("Д2 тело на челноке, хват за настил начала (стенд 4)", PlatformLabBuilder.S4Car, PlatformLabBuilder.S4Deck),
            ("Е1 тело на челноке, хват за вертушку", PlatformLabBuilder.S4Car, PlatformLabBuilder.S4Spin),
            ("Е2 тело на вертушке, хват за челнок", PlatformLabBuilder.S4Spin, PlatformLabBuilder.S4Car),
            ("Е3 тело на вагонетке вверх-вниз, хват за вертушку", PlatformLabBuilder.S4Up, PlatformLabBuilder.S4Spin),
            ("Е2 тело на вертушке, хват за вагонетку вверх-вниз", PlatformLabBuilder.S4Spin, PlatformLabBuilder.S4Up),
            ("Е3 тело на вагонетке вверх-вниз, хват за конечный настил", PlatformLabBuilder.S4Up, PlatformLabBuilder.S4End),
            ("Д1 тело на конечном настиле, хват за вагонетку вверх-вниз", PlatformLabBuilder.S4End, PlatformLabBuilder.S4Up) };
        public static int CrossCount => Cross.Length;

        /// <summary>СТРОКИ Д, Е, Ж: тело на одной опоре, кисть держит соседнюю — 8 с с зажатой ЛКМ (сценарий move_grip.cs с горы).
        /// Один случай за вызов (i — номер случая, 0…CrossCount−1).</summary>
        public static string RowE(int i)
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder();
            try
            {
                var cs = Cross[i]; var bt = GameObject.Find(cs.body).transform; var gt = GameObject.Find(cs.grip).transform;
                Collider Col(Transform t) => t.GetComponent<Collider>();
                Rigidbody Rb(Transform t) => t.GetComponent<Rigidbody>();
                float GapOf() { var ca = Col(bt); var cb = Col(gt); Vector3 pa = ca.ClosestPoint(cb.bounds.center), pb = cb.ClosestPoint(pa); pa = ca.ClosestPoint(pb); Vector3 d = pb - pa; d.y = 0f; return d.magnitude; }
                Vector3 Edge(Transform x, Transform y, float inset)
                {
                    var cx = Col(x); var cy = Col(y); Vector3 e = cx.ClosestPoint(cy.ClosestPoint(cx.bounds.center)); Vector3 inw = cx.bounds.center - e; inw.y = 0f;
                    Vector3 p = e + inw.normalized * inset; p.y = cx.bounds.max.y; return p;
                }
                bool Meet() => GapOf() < 0.12f && Mathf.Abs(Col(bt).bounds.max.y - Col(gt).bounds.max.y) < 0.2f;
                Reset(); H.PlaceAtStart(new Vector3(0f, Arm2Body.Height * 0.5f + 0.01f, 0f), Quaternion.identity);
                // ждать, пока опоры сойдутся и это только началось (всегда рядом — ждать секунду)
                bool was = true, met = false; float waited = 0f;
                for (; waited < 25f; waited += 0.05f) { Hold(() => H.arm.HandPos, 0.05f, false, Vector2.zero); Physics.SyncTransforms(); bool now = Meet(); if (now && !was) { met = true; break; } if (now && waited >= 1f && was && waited < 1.06f) { met = true; break; } was = now; }
                if (!met) return Save("E" + i, cs.name + ": опоры не сошлись за 25 с\n");
                Vector3 bp = Edge(bt, gt, 0.3f), gp = Edge(gt, bt, 0.12f); Vector3 face = gp - bp; face.y = 0f;
                H.PlaceAtStart(bp + Vector3.up * (Arm2Body.Height * 0.5f + 0.01f), Quaternion.LookRotation(face)); if (H.cam) H.cam.ResetView();
                var bf = Rb(bt); Vector3 gl = Local(Rb(gt), gp);
                Vector3 Cursor() => H.state.gripped ? H.state.gripPoint : World(Rb(gt), gl);
                Hold(Cursor, 0.3f, false, Vector2.zero); Hold(Cursor, 0.35f, true, Vector2.zero);
                bool got = H.state.gripped; float lostAt = -1f, t = 0f; Vector3 p0 = H.body.Rb.position;
                W = new Watch(null);
                for (; t < 8f; t += 0.02f) { Hold(Cursor, 0.02f, true, Vector2.zero); if (!H.state.gripped && lostAt < 0f) lostAt = t; }
                string under = "ничего"; if (Physics.Raycast(H.body.Rb.position, Vector3.down, out var hit, 0.6f, ~(1 << LayerMask.NameToLayer("HeroArm")), QueryTriggerInteraction.Ignore)) under = hit.collider.transform.name;
                bool ok = got && W.worldSpeed < 5f && W.worldSpin < 400f && W.stretch < 0.06f && W.pen < 0.005f && W.tilt < 45f;
                sb.Append($"{cs.name}: {(ok ? "ок" : "ПЛОХО")} | ждал встречи {waited:F1} с | хват взят: {(got ? "да" : "НЕТ")}, {(lostAt < 0f ? "цел до конца" : $"отпущен на {lostAt:F1} с")} | за 8 с в мире: скорость до {W.worldSpeed:F1} м/с, вращение до {W.worldSpin:F0} °/с, наклон до {W.tilt:F0}° | рука сверх длины {W.stretch * 100f:+0.0;-0.0} см | в твёрдом {W.pen * 1000f:F1} мм | тело ушло на {(H.body.Rb.position - p0).magnitude:F2} м (по высоте {H.body.Rb.position.y - p0.y:+0.00;-0.00}), под телом: {under}\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e + "\n"); }
            finally { End(); }
            return Save("E" + i, sb.ToString());
        }
    }
}
