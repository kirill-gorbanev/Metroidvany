using System.IO;
using System.Text;
using Fortress.Hero.Arm2;
using Fortress.Platformer;
using UnityEditor;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>БОТ-ПОЛЗУН уровня «Платформер 01»: ведёт героя по точкам маршрута зоны (Pf01Layout.route) настоящим вводом —
    /// курсор на мировую точку, ЛКМ, жест мышью «на себя» и вбок, как замеры срезов героя (HeroArm2Sim). Сам героя не двигает.
    /// Физика шагается вручную (Arm2Hero.Manual), повторяемо. Зона пройдена — тело дошло до последней точки маршрута.
    /// Отчёт: tools/herosim/out/pf01_bot.txt. Только в Play и только со сценой Platformer01.</summary>
    public static class Platformer01Sim
    {
        const int ScreenW = 1920, ScreenH = 1080, StepsPerFrame = 2;
        static Arm2Hero H; static float Dt; static SimulationMode savedMode;
        public static bool Verbose;
        static float simTime; static int turnSign = -1;          // знак хода мыши для поворота вправо (уточняется по ходу)

        public static string Begin()
        {
            if (!EditorApplication.isPlaying) return "нужен Play (сцена Platformer01)";
            H = Arm2Hero.Live;
            if (!H || !H.body || !H.body.Rb || !H.arm || !H.grip) return "героя Arm2 в сцене нет или он не запущен";
            Application.runInBackground = true;
            Dt = Time.fixedDeltaTime; savedMode = Physics.simulationMode;
            Arm2Hero.Manual = true; Physics.simulationMode = SimulationMode.Script;
            return null;
        }
        public static void End()
        {
            Physics.simulationMode = savedMode == SimulationMode.Script ? SimulationMode.FixedUpdate : savedMode;
            Arm2Hero.Manual = false;
        }
        static void Step() { foreach (var m in Arm2Mover.All) m.FixedStep(Dt); foreach (var m in PfMover.All) m.FixedStep(Dt); foreach (var fz in PfFallZone.All.ToArray()) fz.FixedStep(Dt); foreach (var p in PfBreakPlank.All) p.FixedStep(Dt); foreach (var l in PfArrowLauncher.All) l.FixedStep(Dt); foreach (var pl in PfPlate.All) pl.FixedStep(Dt); foreach (var tr in PfGuardTrap.All) tr.FixedStep(Dt); if (PfGuard.Live) PfGuard.Live.FixedStep(Dt); foreach (var bo in PfBounce.All) bo.FixedStep(Dt); PfIce.Step(Dt); foreach (var lv in PfLever.All) lv.FixedStep(Dt); foreach (var dr in PfDoor.All) dr.FixedStep(Dt); if (PfFinish.Live) PfFinish.Live.FixedStep(Dt); H.FixedStep(Dt); Physics.SyncTransforms(); foreach (var z in PfLaser.All) z.FixedStep(Dt); Physics.Simulate(Dt); simTime += Dt; }

        static bool lastLmb;
        static void Frame(Vector3 cursorWorld, bool lmb, Vector2 delta)
        {
            Vector3 vp = H.intent.cam.WorldToViewportPoint(cursorWorld);
            var f = new Arm2InputFrame { dt = Dt * StepsPerFrame, pos = new Vector2(vp.x * ScreenW, vp.y * ScreenH), screenW = ScreenW, screenH = ScreenH,
                                         lmb = lmb, lmbDown = lmb && !lastLmb, delta = delta };
            lastLmb = lmb;
            H.FrameStep(f); H.LateStep(f.dt);
            for (int k = 0; k < StepsPerFrame; k++) Step();
        }
        public static void Hold(Vector3 c, float sec, bool lmb, Vector2 d) { int n = Mathf.RoundToInt(sec / (Dt * StepsPerFrame)); for (int i = 0; i < n; i++) Frame(c, lmb, d); }

        static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Точка поверхности под (x, z), не выше тела на limitUp (выше — то, что ниже: под навесом не ищем).</summary>
        static bool Surface(Vector3 p, float fromY, out Vector3 hit)
        {
            hit = p;
            var hits = Physics.RaycastAll(new Vector3(p.x, fromY, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool ok = false;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(H.transform) || h.collider.gameObject.layer == LayerMask.NameToLayer("HeroArm")
                    || h.collider.attachedRigidbody == H.body.Rb) continue;                        // своё тело и рука (звенья руки — не дети героя)
                if (h.distance < best) { best = h.distance; hit = h.point; ok = true; }
            }
            return ok;
        }

        /// <summary>Один жест к точке w: кисть — на поверхность в сторону w, хват, «на себя»; если w сильно в стороне — ещё и поворот.</summary>
        static void Gesture(Vector3 w, StringBuilder log)
        {
            var rb = H.body.Rb; Vector3 c = rb.position;
            Vector3 fwd = Flat(rb.rotation * Vector3.forward).normalized, to = Flat(w - c);
            float ang = Vector3.SignedAngle(fwd, to.normalized, Vector3.up);        // + — цель справа
            // на карусели тело и точка хвата поворачиваются вместе с ней: брать с упреждением против вращения
            // (кисть пришла + половина тяги ≈ 1.5 с), как сделал бы игрок
            var spinner = MoverUnder(); if (spinner && spinner.travel <= 0f) ang -= spinner.spin * 1.5f;
            float dist = to.magnitude;
            // кисть — в сторону цели, но не дальше 45° от лица (сектор руки), на 0.45 м от центра тела
            float aim = Mathf.Clamp(ang, -40f, 50f);
            float feet = c.y - Arm2Body.Height * 0.5f;
            Vector3 s = c + fwd * 0.3f;
            // кисть — только туда, где хват возможен: поверхность не выше 0.42 над опорой (стена, валун — мимо) и в досягаемости
            // от плеча (дно ямы под кромкой — ближе), как можно ближе к цели
            Vector3 sh = H.intent.ShoulderWorld(); float reach = H.intent.Reach - 0.04f;
            // спуск (цель ниже опоры — мелкая яма, ступень вниз): сперва кисть только на нижний уровень, иначе бот берётся
            // за кромку и подтягивает себя к ней, а не вниз; не дотянулся — обычный поиск (подползти к краю)
            bool down = w.y < feet - 0.15f;
            for (int pass = down ? 0 : 1; pass < 2; pass++)
            {
                bool found = false;
                foreach (float da in new[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f })
                {
                    foreach (float r in new[] { Mathf.Min(0.46f, Mathf.Max(0.3f, dist)), 0.38f, 0.32f, 0.26f, 0.2f })
                    {
                        Vector3 p = c + (Quaternion.AngleAxis(Mathf.Clamp(aim + da, -45f, 60f), Vector3.up) * fwd) * r;
                        if (Surface(p, c.y + 0.6f, out Vector3 h) && h.y - feet < 0.42f && (pass == 1 || h.y < w.y + 0.1f)
                            && Vector3.Distance(h + Vector3.up * H.intent.handRadius, sh) < (pass == 0 ? H.intent.Reach : reach))
                        { s = h; found = true; break; }
                    }
                    if (found) break;
                }
                if (found) break;
            }
            // камни-зацепы (ProtoNub) впереди и выше опоры — кисть на камень, а не на склон (на 45° склон без камня кисть не держит)
            {
                Collider[] near = Physics.OverlapSphere(sh, H.intent.Reach, ~0, QueryTriggerInteraction.Ignore);
                float bestS = float.MinValue;
                foreach (var col in near)
                {
                    var nub = col.GetComponent<Fortress.Hero.Proto.ProtoNub>(); if (!nub) continue;
                    Vector3 np = (nub.A + nub.B) * 0.5f;
                    if (np.y < feet + 0.03f || np.y - feet > 0.42f || Vector3.Distance(np, sh) > H.intent.Reach - 0.05f) continue;
                    float score = Vector3.Dot(Flat(np - c), Flat(w - c).normalized) - Mathf.Abs(Vector3.Cross(Flat(np - c), Flat(w - c).normalized).y) * 0.5f;
                    if (score > bestS && Vector3.Dot(Flat(np - c), fwd) > 0.05f) { bestS = score; s = np; }
                }
            }
            bool turn = Mathf.Abs(ang) > 6f && !(spinner && spinner.travel <= 0f);    // 6°, не 20: одна рука тянет вбок — иначе за 2 м уводит на 0.6 м (с челнока — в ров)   // на карусели не крутиться — она повернёт сама
            // срез 4: 60 px ≈ 9° — ход мыши на весь жест пропорционален углу (не больше 60° за жест); при большом угле — только поворот
            int pullFrames = Mathf.RoundToInt(1.4f / (Dt * StepsPerFrame));
            float turnPx = turn ? Mathf.Min(Mathf.Abs(ang), 60f) * 6.7f / pullFrames : 0f;
            Vector2 d = new Vector2(turnSign * Mathf.Sign(ang) * turnPx, Mathf.Abs(ang) > 60f ? 0f : -3f);
            string mode = "";
            // тупик: прошлый жест ничего не сдвинул — как сделал бы игрок: сначала развернуться к цели, потом отползти назад
            if (spinner && spinner.travel > 0f) stall = 0;          // на челноке не дёргаться: тупик там — просто едет
            if (stall == 1) { s = FloorAhead(c, fwd, 0.36f, s); d = new Vector2(turnSign * Mathf.Sign(ang == 0f ? 1f : ang) * 45f * 6.7f / pullFrames, 0f); mode = " [тупик: поворот]"; }
            else if (stall >= 2) { s = FloorAhead(c, fwd, 0.3f, s); d = new Vector2(0f, 3f); mode = " [тупик: назад]"; }
            // цель за спиной (упал в яму лицом к стене; только при выходе из ямы): разворот на месте одной рукой почти не выходит — как игрок, отползти задом:
            // кисть впереди, жест «от себя»
            else if ((rescuing ? Mathf.Abs(ang) > 110f : Mathf.Abs(ang) > 125f)
                     && Surface(c + fwd * 0.3f, c.y + 0.3f, out Vector3 fa) && Mathf.Abs(fa.y - feet) < 0.15f)
            { s = fa; d = new Vector2(0f, 3f); mode = " [задом к цели]"; }
            // прижат к стене и надо развернуться: у стены углы тела не дают повернуться (бот качался ± на месте у края ямы) —
            // как игрок, сначала отползти от стены прямо, без поворота, если «от стены» в секторе руки
            else if (Mathf.Abs(ang) > 20f && NearWall(c, out Vector3 away))
            {
                // кисть — вперёд и от стены (не прямо вбок: плечо справа, кисть вбок справа — у самого плеча, тянуть некуда)
                Vector3 awayF = (away + fwd).normalized;
                float aa = Vector3.SignedAngle(fwd, awayF, Vector3.up);
                if (aa > -45f && aa < 60f && Surface(c + awayF * 0.42f, c.y + 0.3f, out Vector3 fl) && Mathf.Abs(fl.y - feet) < 0.15f)
                { s = fl; d = new Vector2(0f, -3f); mode = " [от стены]"; }
            }
            // на ломком мосту — как игрок, который знает, что доска трещит: жест короче, без пауз (тот же ход мыши за меньшее время)
            bool hurry = PlankNear(c, fwd) || LaneDist(c, out _) < 0.6f || LaserAcross(c, fwd, out _, out _);
            float k = hurry ? 1.4f / 1.0f : 1f;
            Hold(s, hurry ? 0.3f : 0.5f, false, Vector2.zero);      // кисть пришла
            Hold(s, hurry ? 0.15f : 0.3f, true, Vector2.zero);      // хват
            bool gripped = H.state.gripped; string why = Arm2Grip.Last; Vector3 c0 = H.body.Rb.position; float y0 = Heading(rb.rotation * Vector3.forward);
            Hold(s, hurry ? 1.0f : 1.4f, true, d * k);              // «на себя» (+ поворот)
            if (Verbose && log != null)
                log.Append($"    жест{mode}{(hurry ? " [быстро]" : "")}: тело {c0:F2} → {H.body.Rb.position:F2}, кисть-цель {s:F2}, кисть {H.arm.HandPos:F2}, хват {gripped} ({why}), угол к цели {ang:F0}°\n");
            Hold(s, hurry ? 0.1f : 0.3f, true, Vector2.zero);
            Hold(s, hurry ? 0.1f : 0.3f, false, Vector2.zero);      // отпустить
            bool moved = Flat(H.body.Rb.position - c0).magnitude > 0.03f || Mathf.Abs(Mathf.DeltaAngle(y0, Heading(rb.rotation * Vector3.forward))) > 8f;
            stall = moved ? 0 : stall >= 2 ? 0 : stall + 1;
            lastAng = mode.Length > 0 ? 0f : ang;
        }
        static int stall; static float lastAng; static bool rescuing;

        /// <summary>Стена (или край ступени выше тела) ближе 0.22 м от центра тела по горизонтали; away — от неё.</summary>
        static bool NearWall(Vector3 c, out Vector3 away)
        {
            away = Vector3.zero; float best = 0.22f; int arm = LayerMask.NameToLayer("HeroArm");
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = Quaternion.AngleAxis(i * 45f, Vector3.up) * Vector3.forward;
                if (Physics.Raycast(c, dir, out RaycastHit h, best, ~(1 << arm), QueryTriggerInteraction.Ignore)
                    && h.collider.attachedRigidbody != H.body.Rb && Mathf.Abs(h.normal.y) < 0.5f)
                { best = h.distance; away = Flat(h.normal).normalized; }
            }
            return away != Vector3.zero;
        }

        const float LaneBand = 0.22f;   // полоса стрелы для тела: полдлины тела 0.15 + стрела + запас

        /// <summary>Расстояние (по горизонтали) от точки до ближайшей полосы стрел, если тело там открыто (не ниже стрелы — траншея).</summary>
        static float LaneDist(Vector3 c, out PfArrowLauncher best)
        {
            best = null; float bd = float.MaxValue;
            foreach (var l in PfArrowLauncher.All)
            {
                if (c.y + Arm2Body.Height * 0.5f < l.Mouth.y - 0.04f) continue;            // тело ниже полёта стрелы
                Vector3 d = Flat(l.Dir).normalized, rel = Flat(c - l.Mouth);
                if (Vector3.Dot(rel, d) < 0f || Vector3.Dot(rel, d) > 8f) continue;      // стрела летит через свою комнату, не дальше
                float dist = (rel - d * Vector3.Dot(rel, d)).magnitude;
                if (dist < bd) { bd = dist; best = l; }
            }
            return bd;
        }

        /// <summary>Через сколько стрела этой мишени долетит до точки c (летящая к ней — по ней, иначе — следующий выстрел).</summary>
        static float ArrowEta(PfArrowLauncher l, Vector3 c)
        {
            float eta = float.MaxValue, v = Mathf.Max(0.1f, l.speed);
            foreach (var a in l.arrows)
                if (a && a.Now == PfArrow.State.Fly) { float along = Vector3.Dot(Flat(c - a.Pos), Flat(l.Dir).normalized); if (along > -0.1f) eta = Mathf.Min(eta, along / v); }
            float fromMouth = Vector3.Dot(Flat(c - l.Mouth), Flat(l.Dir).normalized);
            return Mathf.Min(eta, l.TimeToFire + fromMouth / v);
        }

        /// <summary>Впереди полоса стрел, а стрела прилетит раньше, чем тело её перейдёт: игрок ждёт у края полосы и
        /// перебегает сразу за стрелой. Уже в полосе — не ждать (ползти дальше).</summary>
        static bool ArrowAhead(Vector3 aim)
        {
            Vector3 c = H.body.Rb.position, dir = Flat(aim - c); if (dir.sqrMagnitude < 1e-4f) return false;
            if (LaneDist(c, out _) < LaneBand) return false;
            Vector3 n = c + dir.normalized * 0.35f;
            if (LaneDist(n, out var l) >= LaneBand) return false;
            return ArrowEta(l, n) < 4.0f;
        }

        /// <summary>Луч лазера поперёк пути dir впереди тела c (не дальше 0.9 м): какой и на каком расстоянии (от центра тела до линии луча).</summary>
        static bool LaserAcross(Vector3 c, Vector3 dir, out PfLaser hit, out float dist)
        {
            hit = null; dist = float.MaxValue; dir = Flat(dir).normalized; if (dir.sqrMagnitude < 1e-4f) return false;
            foreach (var l in PfLaser.All)
            {
                Vector3 a = Flat(l.From), b = Flat(l.From + l.Dir * l.range), u = b - a;
                // c + dir·t = a + u·s (на плоскости)
                float den = dir.x * u.z - dir.z * u.x; if (Mathf.Abs(den) < 1e-4f) continue;
                Vector3 ac = a - Flat(c);
                float t = (ac.x * u.z - ac.z * u.x) / den, s = (ac.x * dir.z - ac.z * dir.x) / den;
                // конец луча — там, где его остановил мир (на погашенном — дальняя стена: длина та же, что у горящего в прошлый раз)
                float len = Vector3.Distance(Flat(l.From), Flat(l.End)) / Mathf.Max(0.01f, u.magnitude);
                if (s < -0.02f || s > Mathf.Max(len, 0.05f) + 0.02f || t < 0.1f || t > 0.9f) continue;
                if (t < dist) { dist = t; hit = l; }
            }
            return hit != null;
        }

        /// <summary>Лазер впереди: у заслонки — подползти на 0.3 и одним жестом через луч (кисть на заслонке за лучом);
        /// мигающий — ждать, пока погаснет так, что успеть перейти. true — этот шаг занят (жест сделан или ждём).</summary>
        static bool LaserStep(Vector3 aim, StringBuilder log, ref int gestures, ref float waited, ref float waitedAll)
        {
            Vector3 c = H.body.Rb.position, dir = Flat(aim - c);
            if (!LaserAcross(c, dir, out var l, out float dc)) return false;
            if (dc < 0.17f) return false;                                   // тело уже над линией — ползти дальше
            if (l.shutter)
            {
                if (dc > 0.34f) return false;                                // подползти обычным жестом (цель ниже — точка до луча)
                Vector3 hand = c + dir.normalized * (dc + 0.38f); hand.y = l.shutter.bounds.max.y;
                ShutterGesture(hand, log); gestures++;
                return true;
            }
            if (l.onTime > 0f && l.offTime > 0f && (l.On || l.ToSwitch < 3.4f) && waited < 50f)
            { Hold(H.arm.HandPos, 0.2f, false, Vector2.zero); waited += 0.2f; waitedAll += 0.2f; return true; }
            return false;
        }

        /// <summary>Жест через луч с заслонкой: кисть на заслонку за лучом (луч гаснет, пока держит), тяга прямо, отпустить.</summary>
        static void ShutterGesture(Vector3 hand, StringBuilder log)
        {
            Vector3 c0 = H.body.Rb.position;
            Hold(hand, 0.5f, false, Vector2.zero);
            Hold(hand, 0.3f, true, Vector2.zero);
            bool gripped = H.state.gripped;
            Hold(hand, 1.6f, true, new Vector2(0f, -3f));
            Hold(hand, 0.2f, true, Vector2.zero);
            Hold(hand, 0.3f, false, Vector2.zero);
            if (Verbose && log != null) log.Append($"    жест [заслонка]: тело {c0:F2} → {H.body.Rb.position:F2}, кисть-цель {hand:F2}, хват {gripped}\n");
            stall = 0; lastAng = 0f;
        }

        /// <summary>Страж: следующая точка открыта (над ней нет крыши), а страж не в ловушке и близко — ждать в укрытии, пока не уйдёт
        /// (уже открыт — ползти дальше). Плита ловушки впереди — давить, только когда страж стоит под клеткой.</summary>
        static bool GuardAhead(Vector3 aim)
        {
            var g = PfGuard.Live; if (!g) return false;
            Vector3 c = H.body.Rb.position, dir = Flat(aim - c); if (dir.sqrMagnitude < 1e-4f) return false;
            Vector3 n = c + dir.normalized * 0.35f;
            foreach (var pl in PfPlate.All)
            {
                if (!pl.trap || pl.trap.Now != PfGuardTrap.State.Armed || pl.Contains(c) || g.IsTrapped || Flat(g.Pos - Pf01Layout.PostA).magnitude < 0.25f) continue;   // страж встал на пост под клеткой — давить
                Vector3 rel = Flat(pl.transform.position - c), dn = dir.normalized; float along = Vector3.Dot(rel, dn), lat = (rel - dn * along).magnitude;
                if (along > 0.15f && along < 0.9f && lat < pl.size.x * 0.5f + 0.2f) return true;   // плита впереди — ждать, пока страж встанет под клетку
            }
            if (g.IsTrapped || g.CalmLeft > 1f) return false;
            if (!PfGuard.Covered(c) || PfGuard.Covered(n)) return false;          // уже на виду или дальше тоже укрыто
            return Flat(g.Pos - n).magnitude < g.sight + 0.3f;
        }

        /// <summary>Поймал страж: пока несёт — руки не трогать; отпустил в клетке — выползти по cageOut.</summary>
        static void CageEscape(Pf01Layout.Zone z, StringBuilder sb, ref int gestures)
        {
            while (PfGuard.Carrying && simTime < 3000f) Hold(H.arm.HandPos, 0.2f, false, Vector2.zero);
            Hold(H.arm.HandPos, 0.6f, false, Vector2.zero);
            if (z.cageOut == null) return;
            sb.Append($"  отпустил в клетке, {simTime:F0} с — выползаю\n");
            Vector3 prevP = H.body.Rb.position;
            foreach (var p in z.cageOut)
            {
                int tries = 0;
                while (Flat(p - H.body.Rb.position).magnitude > 0.3f && tries++ < 14) { Gesture(Carrot(prevP, p, H.body.Rb.position), sb); gestures++; }
                prevP = p;
            }
        }

        /// <summary>Под телом или прямо перед ним (до 0.5 м) — ломкая доска.</summary>
        static bool PlankNear(Vector3 c, Vector3 fwd)
        {
            foreach (float r in new[] { 0f, 0.25f, 0.5f })
                if (Physics.Raycast(c + fwd * r + Vector3.up * 0.3f, Vector3.down, out RaycastHit h, 1f, ~(1 << LayerMask.NameToLayer("HeroArm")), QueryTriggerInteraction.Ignore)
                    && h.collider.attachedRigidbody != H.body.Rb && h.collider.GetComponent<PfBreakPlank>()) return true;
            return false;
        }

        static PfMover MoverUnder()
        {
            var hits = Physics.RaycastAll(H.body.Rb.position, Vector3.down, Arm2Body.Height, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.attachedRigidbody == H.body.Rb || h.collider.gameObject.layer == LayerMask.NameToLayer("HeroArm")) continue;
                var m = h.collider.GetComponentInParent<PfMover>(); if (m) return m;
            }
            return null;
        }

        /// <summary>На карусели и лицом не к цели: ехать, пока карусель сама не повернёт лицом к цели (поворот рукой против
        /// вращения не успевает — проверено ботом), потом ползти прямо.</summary>
        static bool SpinnerFacingAway(Vector3 w)
        {
            var m = MoverUnder(); if (!m || m.travel > 0f) return false;
            var rb = H.body.Rb;
            float ang = Vector3.SignedAngle(Flat(rb.rotation * Vector3.forward).normalized, Flat(w - rb.position).normalized, Vector3.up) - m.spin * 1.5f;
            return Mathf.Abs(ang) > 30f;
        }

        /// <summary>Тело стоит на челноке, который едет или скоро тронется: игрок едет и ждёт остановки (ползти по едущему к краю — свалиться).
        /// Карусель (без хода) не в счёт — по ней ползут.</summary>
        static bool RidingMover()
        {
            Vector3 c = H.body.Rb.position;
            var hits = Physics.RaycastAll(c, Vector3.down, Arm2Body.Height, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.attachedRigidbody == H.body.Rb || h.collider.gameObject.layer == LayerMask.NameToLayer("HeroArm")) continue;
                var m = h.collider.GetComponentInParent<PfMover>();
                if (m && m.travel > 0f && m.DwellLeft < 3.2f) return true;      // едет или вот-вот тронется — жест (≈ 2.8 с) не успеть: кисть на берегу, челнок уедет из-под тела
            }
            return false;
        }

        /// <summary>Впереди (к цели) обрыв глубже 0.5 — ров, платформа ещё не подъехала: игрок ждёт, а не ползёт в пустоту.</summary>
        static bool GapAhead(Vector3 w)
        {
            Vector3 c = H.body.Rb.position, dir = Flat(w - c); if (dir.sqrMagnitude < 1e-4f) return false;
            float feet = c.y - Arm2Body.Height * 0.5f;
            foreach (float r in new[] { 0.3f, 0.45f })
            {
                Vector3 p = c + dir.normalized * r;
                // обрыв — если и здесь, и на 4 см дальше пусто (щель 1 см между досками моста — не обрыв: бот стоял перед ней 50 с)
                if ((!Surface(p, c.y + 0.6f, out Vector3 h) || h.y < feet - 0.5f)
                    && (!Surface(p + dir.normalized * 0.04f, c.y + 0.6f, out Vector3 h2) || h2.y < feet - 0.5f)) return true;
                // впереди челнок, который едет или скоро тронется — ждать его остановки, а не хвататься за едущий
                if (Physics.Raycast(new Vector3(p.x, c.y + 0.6f, p.z), Vector3.down, out RaycastHit rh, 1.5f, ~(1 << LayerMask.NameToLayer("HeroArm")), QueryTriggerInteraction.Ignore)
                    && rh.collider.attachedRigidbody != H.body.Rb)
                {
                    var m = rh.collider.GetComponentInParent<PfMover>();
                    if (m && m.travel > 0f && m.DwellLeft < 3.2f && MoverUnder() != m) return true;
                }
            }
            return false;
        }

        /// <summary>Пол прямо перед телом на r (для жестов выхода из тупика); не нашёлся — прежняя точка.</summary>
        static Vector3 FloorAhead(Vector3 c, Vector3 fwd, float r, Vector3 fallback)
        {
            float feet = c.y - Arm2Body.Height * 0.5f;
            foreach (float a in new[] { 20f, 0f, 40f })
                if (Surface(c + Quaternion.AngleAxis(a, Vector3.up) * fwd * r, c.y + 0.6f, out Vector3 h) && Mathf.Abs(h.y - feet) < 0.3f) return h;
            return fallback;
        }

        /// <summary>Знак хода мыши для поворота вправо — один раз, пробным жестом на ровном полу старта (потом не меняется).</summary>
        static void CalibrateTurn(StringBuilder log)
        {
            var rb = H.body.Rb; Vector3 c = rb.position, fwd = Flat(rb.rotation * Vector3.forward).normalized;
            Vector3 p = c + fwd * 0.4f; if (Surface(p, c.y + 0.6f, out Vector3 h)) p = h;
            float y0 = Vector3.SignedAngle(Vector3.forward, fwd, Vector3.up);
            Hold(p, 0.5f, false, Vector2.zero); Hold(p, 0.3f, true, Vector2.zero);
            Hold(p, 0.6f, true, new Vector2(2f, 0f)); Hold(p, 0.3f, false, Vector2.zero);
            float dy = Mathf.DeltaAngle(y0, Vector3.SignedAngle(Vector3.forward, Flat(rb.rotation * Vector3.forward), Vector3.up));
            turnSign = dy > 0f ? 1 : -1;
            log?.Append($"  калибровка: мышь вправо → курс {dy:+0.0;-0.0}°, знак поворота вправо {turnSign}\n");
        }

        /// <summary>Точка на отрезке a→b на 0.7 м впереди проекции тела c (на высоте b) — «держаться линии», а не только смотреть на цель.</summary>
        static Vector3 Carrot(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = Flat(b - a); float L = ab.magnitude; if (L < 0.05f) return b;
            Vector3 d = ab / L; float t = Mathf.Clamp(Vector3.Dot(Flat(c - a), d) + 0.7f, 0f, L);
            Vector3 p = a + d * t; p.y = b.y; return p;
        }

        public static string RunZone(int zi, float maxSeconds = 700f) => RunZoneFrom(zi, -1, maxSeconds);

        /// <summary>Прогон зоны с точки маршрута from (−1 — со старта зоны): для разбора одного места.</summary>
        public static string RunZoneFrom(int zi, int from, float maxSeconds = 700f, int alt = -1)
        {
            var z = Pf01Layout.Zones[zi];
            return RunRoute(z, alt < 0 ? z.route : z.alts[alt], alt < 0 ? z.name : $"{z.name} — {z.altNames[alt]}", from, maxSeconds);
        }

        /// <summary>Прогон по любому маршруту (уровень 2 даёт свои блоки тем же ботом). Последняя строка шапки — «жестов N».</summary>
        public static string RunRoute(Pf01Layout.Zone z, Vector3[] route, string label, int from = -1, float maxSeconds = 700f)
        {
            string err = Begin(); if (err != null) return err;
            var sb = new StringBuilder();
            try
            {
                simTime = 0f; lastLmb = false; stall = 0; lastAng = 0f;
                foreach (var m in Arm2Mover.All) m.ResetPhase();
                foreach (var m in PfMover.All) m.ResetPhase();
                foreach (var p in PfBreakPlank.All) p.ResetPlank();
                foreach (var l in PfArrowLauncher.All) l.ResetLauncher();
                foreach (var lz in PfLaser.All) lz.ResetLaser();
                foreach (var tr in PfGuardTrap.All) tr.ResetTrap();
                if (PfGuard.Live) PfGuard.Live.ResetGuard();
                foreach (var bo in PfBounce.All) bo.ResetBounce();
                foreach (var lv in PfLever.All) lv.ResetLever();
                foreach (var dr in PfDoor.All) dr.ResetDoor();
                PfFinish.ResetFinish();
                H.PlaceAtStart((from < 0 ? z.start : route[from]) + Vector3.up * (Arm2Body.Height * 0.5f + 0.005f), Quaternion.Euler(0f, z.yaw, 0f));
                if (H.cam) H.cam.ResetView();
                for (int i = 0; i < 80; i++) Step();
                CalibrateTurn(sb);
                int wi = from < 0 ? 0 : from + 1, gestures = 0, noProgress = 0, coins0 = PfRun.Coins, ri = -1, rphase = 0, falls = 0, caught = 0, leverPulls = 0;
                float best = float.MaxValue, maxTilt = 0f, waited = 0f, waitedAll = 0f;
                Vector3 prev = from < 0 ? z.start : route[from];
                while (wi < route.Length && simTime < maxSeconds)
                {
                    Vector3 w = route[wi], c = H.body.Rb.position; float feet = c.y - Arm2Body.Height * 0.5f;
                    // УПАЛ в ров или яму глубже 0.4: как игрок — к ближайшему склону-выходу (низ → верх), выбрался — к ближайшей точке пути
                    if (z.exits != null && (ri >= 0 || feet < w.y - 0.4f))
                    {
                        if (ri < 0)
                        {
                            float bd = float.MaxValue;                       // ближайшая точка на дне среди всех путей к выходам
                            for (int e = 0; e < z.exits.Length; e++)
                                for (int k = 0; k < z.exits[e].Length - 1; k++)
                                { float d = Flat(z.exits[e][k] - c).magnitude; if (d < bd) { bd = d; ri = e; rphase = k; } }
                            falls++; best = float.MaxValue; noProgress = 0;
                            var ex = z.exits[ri]; sb.Append($"  упал у {c:F2}, {simTime:F0} с — ползу к выходу {ex[rphase]:F1} → {ex[ex.Length - 1]:F1}\n");
                        }
                        if (feet > w.y - 0.1f)
                        {
                            int nearest = 0; for (int k = 1; k < route.Length; k++) if (Flat(route[k] - c).magnitude < Flat(route[nearest] - c).magnitude) nearest = k;
                            wi = nearest; prev = new Vector3(c.x, route[wi].y, c.z); ri = -1;   // линия — от того места, где вылез (не от точки пути: вела бы вкось к краю моста) best = float.MaxValue; noProgress = 0;
                            sb.Append($"  выбрался, {simTime:F0} с — снова к точке {wi + 1}\n"); continue;
                        }
                        var path = z.exits[ri];
                        if (rphase < path.Length - 1 && Flat(path[rphase] - c).magnitude < 0.4f) { rphase++; best = float.MaxValue; noProgress = 0; }
                        Vector3 rt = rphase > 0 ? Carrot(path[rphase - 1], path[rphase], c) : path[rphase];
                        rescuing = true; Gesture(rt, sb); rescuing = false; gestures++;
                        float rd = Flat(rt - H.body.Rb.position).magnitude;
                        if (rd < best - 0.03f) { best = rd; noProgress = 0; } else noProgress++;
                        if (noProgress >= 12) { sb.Append($"  ЗАСТРЯЛ во рву у {H.body.Rb.position:F2}\n"); break; }
                        continue;
                    }
                    // упал в мелкую яму (до 0.4) — ползти по яме вперёд к её выходу: точка того же Z прямо перед собой
                    if (feet < w.y - 0.15f && wi < route.Length - 1) w = new Vector3(c.x, w.y, w.z);
                    float dd = Flat(w - c).magnitude;
                    bool last = wi == route.Length - 1;
                    // на льду точку проскальзывают: уехал за неё по ходу (проекция на отрезок prev→w дальше конца) — считается пройденной
                    if (PfIce.HeroOnIce && !last)
                    {
                        Vector3 seg = Flat(w - prev); float L2 = seg.sqrMagnitude;
                        if (L2 > 0.01f && Vector3.Dot(Flat(c - prev), seg) / L2 > 1f && dd < 1.5f) dd = 0f;
                    }
                    if (dd < (last ? 0.25f : 0.35f) && (!last || Mathf.Abs((c.y - Arm2Body.Height * 0.5f) - w.y) < 0.2f))   // промежуточные — по плану (из ямы тоже), последняя — и по высоте
                    { sb.Append($"  точка {wi + 1}/{route.Length} {w}: дошёл, {simTime:F0} с, жестов {gestures}\n"); prev = route[wi]; wi++; best = float.MaxValue; noProgress = 0; waited = 0f; continue; }
                    // держаться линии пути: цель — точка на отрезке prev→w на 0.7 м впереди проекции тела (одна рука уводит вбок)
                    if (PfGuard.Carrying)
                    {
                        sb.Append($"  ПОЙМАЛ страж у {c:F2}, {simTime:F0} с\n"); caught++;
                        CageEscape(z, sb, ref gestures);
                        c = H.body.Rb.position;
                        int nearest = 0; for (int k = 1; k < route.Length; k++) if (Flat(route[k] - c).magnitude < Flat(route[nearest] - c).magnitude) nearest = k;
                        wi = nearest; prev = new Vector3(c.x, route[wi].y, c.z); best = float.MaxValue; noProgress = 0; waited = 0f;
                        sb.Append($"  выполз, {simTime:F0} с — снова к точке {wi + 1}\n"); continue;
                    }
                    // унесло вперёд (лёд, батуты): тело уже у какой-то из следующих точек на её уровне — перескочить к ней
                    {
                        int jump = -1;
                        for (int k = wi + 1; k < route.Length; k++)
                            if (Flat(route[k] - c).magnitude < 0.6f && Mathf.Abs(feet - route[k].y) < 0.15f) jump = k;
                        if (jump > wi) { sb.Append($"  унесло вперёд — к точке {jump + 1}, {simTime:F0} с\n"); prev = route[jump]; wi = jump + 1; best = float.MaxValue; noProgress = 0; waited = 0f; continue; }
                    }
                    // подбросило раньше, чем дошёл до точки батута: тело уже на уровне следующей точки — эту пропустить
                    if (wi + 1 < route.Length && feet > w.y + 0.3f && Mathf.Abs(feet - route[wi + 1].y) < 0.15f)
                    { sb.Append($"  точка {wi + 1}/{route.Length}: подбросило выше — дальше, {simTime:F0} с\n"); prev = route[wi]; wi++; best = float.MaxValue; noProgress = 0; waited = 0f; continue; }
                    // батут: следующая точка выше на уступе — встать на батут и замереть (кисть отпущена), пока не подбросит
                    if (w.y > feet + 0.3f)
                    {
                        PfBounce pad = null; float pd = 0.9f;
                        foreach (var bo in PfBounce.All) { float d = Flat(bo.transform.position - c).magnitude; if (d < pd && Mathf.Abs(bo.transform.position.y - feet) < 0.15f && Vector3.Dot(Flat(bo.transform.forward).normalized, Flat(w - bo.transform.position).normalized) > 0.5f) { pd = d; pad = bo; } }   // только батут, который бросает в сторону точки
                        if (pad)
                        {
                            if (pad.Over(c) && waited < 30f) { Hold(H.arm.HandPos, 0.2f, false, Vector2.zero); waited += 0.2f; waitedAll += 0.2f; continue; }
                            if (!pad.Over(c)) { Gesture(pad.transform.position, sb); gestures++; continue; }
                        }
                    }
                    // рычаг рядом и двери ещё закрыты — взяться за верх рукояти и тянуть на себя (как игрок), пока не откроет
                    {
                        PfLever lev = null;
                        foreach (var lv in PfLever.All) if (!lv.Opened && lv.handle && Flat(lv.handle.bounds.center - c).magnitude < 0.75f && lv.handle.bounds.max.y - feet < 0.42f) lev = lv;   // тянуть, только стоя на том же уровне (не с пола под помостом)
                        if (lev && leverPulls < 10)
                        {
                            Vector3 hp = lev.handle.bounds.center; hp += Flat(hp - c).normalized * 0.04f; hp.y = lev.handle.bounds.max.y;   // чуть за центр ручки: на ближнем краю кисть попадала в боковую грань
                            Hold(hp, 0.5f, false, Vector2.zero); Hold(hp, 0.3f, true, Vector2.zero);
                            bool g0 = H.state.gripped; string gb = (H.state.gripBody ? H.state.gripBody.name : "мир") + " | " + Arm2Grip.Last; Hold(hp, 1.4f, true, new Vector2(0f, -3f)); Hold(hp, 0.3f, false, Vector2.zero);
                            leverPulls++; gestures++;
                            sb.Append($"  рычаг {lev.name}: тяну (хват {g0} за {gb}, кисть {H.arm.HandPos:F2}, ручка {hp:F2}), поворот {lev.Angle:F0}°, {(lev.Opened ? "ОТКРЫЛ" : "ещё нет")}, {simTime:F0} с\n");
                            continue;
                        }
                    }
                    Vector3 aim = Carrot(prev, w, c);
                    if (LaserStep(aim, sb, ref gestures, ref waited, ref waitedAll)) continue;
                    // перед лучом с заслонкой — подползать не ближе 0.3 до линии (одним жестом через луч — только оттуда)
                    if (LaserAcross(c, Flat(aim - c), out var lzr, out float ldc) && lzr.shutter && ldc > 0.34f)
                        aim = c + Flat(aim - c).normalized * Mathf.Min(Flat(aim - c).magnitude, ldc - 0.28f + 0.2f);
                    if (waited < (PfGuard.Live ? 120f : 50f) && (RidingMover() || GapAhead(aim) || SpinnerFacingAway(aim) || ArrowAhead(aim) || GuardAhead(aim))) {
                        Hold(H.arm.HandPos, 0.2f, false, Vector2.zero); waited += 0.2f; waitedAll += 0.2f;
                        if (Verbose && PfGuard.Live && Mathf.Repeat(waited, 5f) < 0.19f)
                        {
                            var gl = PfGuard.Live; string trs = ""; foreach (var tr in PfGuardTrap.All) trs += $" ловушка {tr.Now}";
                            sb.Append($"    жду: страж {gl.Now} у {gl.Pos:F1}, до тела {Flat(gl.Pos - c).magnitude:F1}{trs}\n");
                        }
                        continue;
                    }
                    Gesture(aim, sb); gestures++;
                    maxTilt = Mathf.Max(maxTilt, Vector3.Angle(H.body.Rb.rotation * Vector3.up, Vector3.up));
                    float nd = Flat(w - H.body.Rb.position).magnitude;
                    if (nd < best - 0.03f) { best = nd; noProgress = 0; } else noProgress++;
                    if (noProgress >= 12) { sb.Append($"  ЗАСТРЯЛ у точки {wi + 1} {w}: тело {H.body.Rb.position}, до точки {nd:F2} м\n"); break; }
                }
                bool ok = wi >= route.Length;
                sb.Insert(0, $"Зона «{label}»: {(ok ? "ПРОЙДЕНА" : "НЕ ПРОЙДЕНА")} за {simTime:F0} с (сим.), жестов {gestures}, падений {falls}, ждал {waitedAll:F0} с, поймал страж {caught}, монет взял {PfRun.Coins - coins0}, наклон тела макс {maxTilt:F0}°\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e); }
            finally { End(); }
            return sb.ToString();
        }

        [MenuItem("Fortress/Platformer/Бот: пройти все зоны (в Play)")]
        public static void ZonesMenu() { Debug.Log(Zones(1, Pf01Layout.Zones.Length - 1)); }

        public static string Zones(int from, int to)
        {
            var sb = new StringBuilder($"ПЛАТФОРМЕР 01 — БОТ-ПОЛЗУН {System.DateTime.Now:yyyy-MM-dd HH:mm}\n");
            if (EditorApplication.isPlaying) PfRun.ResetCoins();
            for (int i = from; i <= to; i++) sb.Append(RunZone(i));
            return Save(sb, "pf01_bot.txt");
        }

        [MenuItem("Fortress/Platformer/Бот: развилки и тупики всех зон (в Play)")]
        public static void AltsMenu() { Debug.Log(Alts(1, Pf01Layout.Zones.Length - 1)); }

        /// <summary>Другие рукава развилок и заходы в тупики (и обратно) — каждый со старта своей зоны.</summary>
        public static string Alts(int from, int to)
        {
            var sb = new StringBuilder($"ПЛАТФОРМЕР 01 — БОТ: РАЗВИЛКИ И ТУПИКИ {System.DateTime.Now:yyyy-MM-dd HH:mm}\n");
            if (EditorApplication.isPlaying) PfRun.ResetCoins();
            for (int i = from; i <= to; i++)
                if (Pf01Layout.Zones[i].alts != null)
                    for (int a = 0; a < Pf01Layout.Zones[i].alts.Length; a++) sb.Append(RunZoneFrom(i, -1, 700f, a));
            return Save(sb, "pf01_bot_alts.txt");
        }

        static string Save(StringBuilder sb, string file)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/herosim/out"));
            Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, file), sb.ToString());
            return sb.ToString();
        }
    }
}
