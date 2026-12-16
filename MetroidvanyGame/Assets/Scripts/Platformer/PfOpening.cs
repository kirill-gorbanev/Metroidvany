using System.Collections;
using System.Linq;
using Fortress.Hero.Arm2;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortress.Platformer
{
    /// <summary>НАЧАЛО ИГРЫ, билд 2 (плейтест 15.12: новый игрок развернулся на старте, ушёл в приёмную и закрыл игру; до скалы и альпиниста не дошёл).
    /// 1. Вход в приёмную закрыт стеновым модулем самого здания, пока альпинист ни разу не был на спине; потом открыт до конца забега.
    /// 2. Старт перенесён к первым зацепам (ровный подход был 3.4 м — около 17 с ползания без единого решения).
    /// 3. Показ: камера 5 с — альпинист на уступе, потом спуск к роботу; пропуск только через Esc. Герой в это время не читает ввод (Arm2Hero.Manual).
    /// 4. Метка цели с расстоянием: альпинист, с грузом на спине — приёмная.
    /// Контроллер героя и его камера не меняются: показ двигает ту же камеру, пока герой её не ведёт. Добавляется кодом из PfBodyShop.Awake.
    /// Аргумент сборки -noIntro выключает показ; с -startAtShop / -startFall / -shellTour показа и переноса старта нет (это проверки, а не игра).</summary>
    public class PfOpening : MonoBehaviour
    {
        public static bool Playing { get; private set; }
        public static bool DoorOpen { get; private set; }
        /// <summary>Начало отработало: старт перенесён, показ закончен или пропущен — игроку отдано управление.</summary>
        public static bool Ready { get; private set; }
        public static float FirstRockDistance { get; private set; } = -1f;

        GameObject door; Vector3 entrance; bool haveEntrance;
        string caption; float captionA;

        static bool Arg(string key) { foreach (var a in System.Environment.GetCommandLineArgs()) if (a == key || a.StartsWith(key + ":") || a.StartsWith(key + "=")) return true; return false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Playing = false; DoorOpen = false; Ready = false; FirstRockDistance = -1f; }

        void Awake() { ResetStatics(); BuildDoor(); }      // статика не обнуляется при «начать заново» (сцена грузится без перезапуска игры)

        /// <summary>Закрытый вход — копия стенового модуля фасада, поставленная в проём (рисунок и коллайдер те же, что у соседних стен).</summary>
        void BuildDoor()
        {
            Transform ent = null, side = null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "фасад: вход") ent = t;
                else if (t.name == "фасад: боковой модуль" && !side) side = t;
            }
            if (!ent || !side) { Debug.LogError("[Начало] САМОПРОВЕРКА: не найден вход или боковой модуль фасада — приёмная со старта открыта"); return; }
            Bounds eb = BoundsOf(ent.gameObject); entrance = eb.center; haveEntrance = true;
            // Заглушка — копия соседнего модуля фасада, сдвинутая ВДОЛЬ фасада в проём: плоскость стены и высота те же, что у соседа.
            // Считается в осях дома по сеткам (16.12: прежний расчёт по мировым границам брал несинхронные границы коллайдера, заглушка
            // оставалась на месте соседа, и проём 1 м был открыт — замер лучами).
            door = Instantiate(side.gameObject, side.parent); door.name = "фасад: закрытый вход";
            Bounds le = LocalBounds(ent), ls = LocalBounds(side);
            door.transform.position += transform.TransformVector(new Vector3(le.center.x - ls.center.x, 0f, 0f));
            Physics.SyncTransforms();
            Bounds ld = LocalBounds(door.transform);
            Debug.Log($"[Начало] вход в приёмную закрыт модулем фасада: рама входа по фасаду {le.min.x:F2}…{le.max.x:F2} м, заглушка {ld.min.x:F2}…{ld.max.x:F2} м (в осях дома)");
            if (ld.min.x > le.min.x + 0.35f || ld.max.x < le.max.x - 0.35f) Debug.LogError("[Начало] САМОПРОВЕРКА: заглушка не закрывает проём входа");
        }

        static bool InTrail(Transform t, Transform root) { for (; t && t != root; t = t.parent) if (t.name.Contains("дорожка от старта")) return true; return false; }

        /// <summary>Границы детали в осях дома (по сеткам рендереров, без физики).</summary>
        Bounds LocalBounds(Transform t)
        {
            bool first = true; Bounds b = new Bounds(transform.InverseTransformPoint(t.position), Vector3.zero);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                var lb = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = transform.InverseTransformPoint(r.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); var cs = go.GetComponentsInChildren<Collider>();
            Bounds b = rs.Length > 0 ? rs[0].bounds : (cs.Length > 0 ? cs[0].bounds : new Bounds(go.transform.position, Vector3.zero));
            foreach (var r in rs) b.Encapsulate(r.bounds); foreach (var c in cs) b.Encapsulate(c.bounds);
            return b;
        }

        void OpenDoor(string why)
        {
            if (DoorOpen) return;
            DoorOpen = true; if (door) door.SetActive(false);
            Debug.Log("[Начало] вход в приёмную открыт: " + why);
        }

        IEnumerator Start()
        {
            bool check = Arg("-startAtShop") || Arg("-startFall") || Arg("-shellTour");
            if (check) { OpenDoor("отладочный аргумент"); Ready = true; yield break; }
            while (!Arm2Hero.Live || !Arm2Hero.Live.body || !PfClimber.Live) yield return null;
            yield return null; yield return null;
            var h = Arm2Hero.Live;
            MoveStart(h);
            if (Arg("-noIntro") || Arm2Hero.Manual) { Ready = true; yield break; }       // бот ведёт героя сам — показа нет
            yield return Intro(h);
            Ready = true;
        }

        /// <summary>Старт к первым зацепам: тело ставится за PfTuning.startGap до первого камня по ходу, лицом к камням.</summary>
        void MoveStart(Arm2Hero h)
        {
            var rocksRoot = GameObject.Find("Гора: камни-зацепы"); var tr = Terrain.activeTerrain;
            if (!rocksRoot || !tr) { Debug.LogError("[Начало] САМОПРОВЕРКА: нет камней-зацепов или террейна — старт не перенесён"); return; }
            Vector3 hp = h.body.Rb.position;
            if (PfTuning.Live.startSlopeLeft > 0.01f && StartOnSlope(h, hp, tr, rocksRoot, PfTuning.Live.startSlopeLeft)) return;
            // поле камней — без дорожки от старта (она может уже лежать в сцене): иначе её первый камень принимался за край поля
            bool haveTrail = rocksRoot.transform.Cast<Transform>().Any(t => t.name.Contains("дорожка от старта"));
            var near = rocksRoot.GetComponentsInChildren<Collider>().Where(c => !InTrail(c.transform, rocksRoot.transform)).Select(c => c.bounds.center).OrderBy(p => (p - hp).sqrMagnitude).Take(8).ToArray();
            if (near.Length == 0) { Debug.LogError("[Начало] САМОПРОВЕРКА: у камней-зацепов нет коллайдеров — старт не перенесён"); return; }
            Vector3 mid = Vector3.zero; foreach (var p in near) mid += p; mid /= near.Length;
            Vector3 dir = mid - hp; dir.y = 0f; dir.Normalize();
            float first = float.MaxValue; foreach (var p in near) { Vector3 v = p - hp; v.y = 0f; first = Mathf.Min(first, Vector3.Dot(v, dir)); }
            // Где тело стоит само. Замер 16.12: в 0,5–0,9 м от первых камней уклон 17–21°, и тело без хвата съезжало оттуда на 1,4–2,1 м
            // (за время показа и после возврата по R) — до камня выходило 1,7–2,5 м, а не обещанные 0,9. Поэтому: старт — последняя точка по ходу,
            // где уклон не больше startMaxSlope, а камни-зацепы приходят к старту сами (копии соседних камней поля, дорожкой до поля).
            var tune = PfTuning.Live; var td = tr.terrainData; Vector3 org = tr.transform.position;
            float Slope(Vector3 p) => Vector3.Angle(td.GetInterpolatedNormal((p.x - org.x) / td.size.x, (p.z - org.z) / td.size.z), Vector3.up);
            float move = 0f; for (float d = 0.2f; !haveTrail && d <= first - tune.startGap; d += 0.2f) { if (Slope(hp + dir * d) > tune.startMaxSlope) break; move = d; }
            Vector3 at = hp; Quaternion face = Quaternion.LookRotation(dir);
            if (move > 0.3f)
            {
                at = hp + dir * move; at.y = tr.SampleHeight(at) + org.y + Arm2Body.Height * 0.5f + 0.02f;
                PfRobotBreak.Ignore(1.5f); h.PlaceAtStart(at, face); if (h.cam) h.cam.ResetView();
            }
            else move = 0f;
            Vector3 ground = at - Vector3.up * (Arm2Body.Height * 0.5f);
            PfRun.SetStart(ground, face.eulerAngles.y);
            // отметка «Старт» — там же: иначе возврат по R и после поломки ставил робота в центр загона, в 3,3 м от камней
            var start = FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Include).FirstOrDefault(c => c.title == "Старт");
            if (start && move > 0f)
            {
                Vector3 fp = ground + Quaternion.Euler(0f, 90f, 0f) * dir * 0.7f; fp.y = tr.SampleHeight(fp) + org.y;
                start.transform.position += fp - start.spawn; start.spawn = ground; start.yaw = face.eulerAngles.y;
            }
            // дорожка камней от старта до поля: копии ближайших камней поля, шаг startRockStep, лёгкий зигзаг
            float left = first - move; int added = 0;
            if (tune.startRockTrail && !tune.startBelt && !haveTrail && left > tune.startGap + 0.25f)
            {
                // из префабов камня-зацепа (те же, что разбросаны по склону). Копировать камни сцены нельзя: они склеены в статическую сетку и рисуются на старом месте
                var prefabs = tune.grabRockPrefabs == null ? new GameObject[0] : tune.grabRockPrefabs.Where(g => g).ToArray();
                if (prefabs.Length == 0) Debug.LogError("[Начало] САМОПРОВЕРКА: в PfTuning не заданы префабы камня-зацепа — дорожки от старта нет");
                Vector3 sideDir = Quaternion.Euler(0f, 90f, 0f) * dir;
                for (float d = tune.startGap; prefabs.Length > 0 && d < left - 0.25f; d += tune.startRockStep, added++)
                {
                    Vector3 p = ground + dir * d + sideDir * ((added % 2 == 0 ? 1f : -1f) * 0.16f); p.y = tr.SampleHeight(p) + org.y;
                    var rock = Instantiate(prefabs[added % prefabs.Length], p, Quaternion.Euler(0f, 67f * (added + 1), 0f), rocksRoot.transform);
                    rock.name = "камень-зацеп (дорожка от старта) " + (added + 1); rock.transform.localScale = Vector3.one * (0.9f + 0.1f * (added % 3));
                }
            }
            // ЛЕНТА (кусок 1): от старта до первых камней поля, везёт к камням. Камни дорожки под ней убираются — к полю теперь везёт лента.
            if (tune.startBelt)
            {
                foreach (Transform t in rocksRoot.transform) if (t.name.Contains("дорожка от старта")) t.gameObject.SetActive(false);
                added = 0;
                if (PfBelt.All.Count == 0) Debug.LogError("[Начало] САМОПРОВЕРКА: в сцене нет конвейера (участков PfBelt) — к камням никто не везёт");
                Debug.Log($"[Начало] лента: участков {PfBelt.All.Count}, всего {PfBelt.All.Sum(x => x.Length):F1} м; к камням {tune.beltSpeed:F2} м/с, с альпинистом к двери {tune.beltSpeedBack:F2} м/с");
            }
            Physics.SyncTransforms();
            FirstRockDistance = !tune.startBelt && (added > 0 || haveTrail) ? tune.startGap : left;
            Debug.Log($"[Начало] старт перенесён на {move:F2} м к камням (уклон там {Slope(at):F0}°, дальше круче {tune.startMaxSlope:F0}°): до первого зацепа по ходу {FirstRockDistance:F2} м (было {first:F2} м), камней в дорожке от старта {added}");
        }

        /// <summary>Старт на склоне (автор 16.12: «расстояния сократить, пара шагов достаточно, чтобы разобраться в управлении»; выбрал 3 м):
        /// тело ставится в left метрах по горизонтали от флажка «Начало тропы», на линии от старого старта, лицом к флажку, по наклону склона.
        /// Точка на дуге этого радиуса выбирается так, чтобы тело не стояло в камне.</summary>
        bool StartOnSlope(Arm2Hero h, Vector3 hp, Terrain tr, GameObject rocksRoot, float left)
        {
            var flag = FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Exclude).FirstOrDefault(c => c.title == "Начало тропы");
            if (!flag) { Debug.LogError("[Начало] САМОПРОВЕРКА: нет отметки «Начало тропы» — старт на склон не перенесён"); return false; }
            Vector3 f = flag.spawn, back = hp - f; back.y = 0f;
            if (back.magnitude <= left + 0.3f) return false;                 // старт и так ближе
            back.Normalize();
            var td = tr.terrainData; Vector3 at = Vector3.zero, n = Vector3.up; bool found = false; float side = 0f;
            foreach (float deg in new[] { 0f, 6f, -6f, 12f, -12f, 18f, -18f, 24f, -24f })
            {
                Vector3 p = f + Quaternion.Euler(0f, deg, 0f) * back * left; p.y = tr.SampleHeight(p) + tr.transform.position.y;
                n = td.GetInterpolatedNormal((p.x - tr.transform.position.x) / td.size.x, (p.z - tr.transform.position.z) / td.size.z);
                at = p + n * (Arm2Body.Height * 0.5f + 0.03f); side = deg;
                if (!Physics.OverlapSphere(at, 0.45f, ~0, QueryTriggerInteraction.Ignore).Any(c => !(c is TerrainCollider) && !c.transform.IsChildOf(h.transform))) { found = true; break; }
            }
            if (!found) { Debug.LogError($"[Начало] САМОПРОВЕРКА: в {left:F1} м от «Начала тропы» нет места без камней — старт на склон не перенесён"); return false; }
            Vector3 dir = f - at; dir.y = 0f; dir.Normalize();
            Quaternion face = Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, n).normalized, n);
            PfRobotBreak.Ignore(1.5f); h.PlaceAtStart(at, face); if (h.cam) h.cam.ResetView();
            PfRun.SetStart(at - n * (Arm2Body.Height * 0.5f), Quaternion.LookRotation(dir).eulerAngles.y);
            FirstRockDistance = rocksRoot.GetComponentsInChildren<Collider>().Min(c => Vector3.Distance(c.ClosestPoint(at), at));
            Vector3 d = f - at; d.y = 0f;
            Debug.Log($"[Начало] старт на склоне: до флажка «Начало тропы» {d.magnitude:F2} м по горизонтали и {f.y - (at.y - Arm2Body.Height * 0.5f):F1} м вверх (настройка {left:F1} м, сдвиг по дуге {side:F0}°), уклон {Vector3.Angle(n, Vector3.up):F0}°, ближайший зацеп {FirstRockDistance:F2} м");
            return true;
        }

        IEnumerator Intro(Arm2Hero h)
        {
            var cam = h.cam ? h.cam.GetComponent<Camera>() : Camera.main; var c = PfClimber.Live; var tr = Terrain.activeTerrain;
            if (!cam || !c) yield break;
            Playing = true; Arm2Hero.Manual = true;
            Transform ct = cam.transform; Vector3 endPos = ct.position; Quaternion endRot = ct.rotation;
            Vector3 body = h.body.Rb.position, man = c.Center;
            Vector3 away = body - man; away.y = 0f; away.Normalize();
            Vector3 p0 = Above(tr, man + away * 2.2f + Vector3.up * 0.9f, 0.5f), p1 = Above(tr, man + away * 1.7f + Vector3.up * 0.7f, 0.5f);
            // поворот на спуске — один Slerp от взгляда на альпиниста к игровой камере (кратчайшая дуга). Раньше камера целилась в точку,
            // переезжавшую с альпиниста на робота, и пролетала над ним: разворот на 180° и обратно (билд автора 16.12)
            Quaternion flyFrom = Quaternion.LookRotation(man - p1), last = Quaternion.LookRotation(man - p0); float maxStep = 0f;
            float t = 0f; const float hold = 2.6f, fly = 3.0f; bool skip = false;
            Debug.Log("[Начало] показ: альпинист на уступе, потом спуск к роботу");
            while (t < hold + fly && !skip)
            {
                t += Time.deltaTime; skip = Skip();
                if (t < hold)
                {
                    float k = t / hold; ct.position = Vector3.Lerp(p0, p1, k); ct.rotation = Quaternion.LookRotation(man - ct.position);
                    caption = "На уступе живой человек"; captionA = Mathf.Clamp01(t / 0.3f);
                }
                else
                {
                    float k = Mathf.SmoothStep(0f, 1f, (t - hold) / fly);
                    Vector3 p = Vector3.Lerp(p1, endPos, k) + Vector3.up * (3f * Mathf.Sin(Mathf.PI * k)); p = Above(tr, p, 0.8f * (1f - k));
                    ct.position = p; ct.rotation = Quaternion.Slerp(flyFrom, endRot, k);
                    caption = "Спусти его вниз. Платят только за живого"; captionA = Mathf.Min(Mathf.Clamp01((t - hold) / 0.3f), 1f - Mathf.Clamp01((t - hold - fly + 0.5f) / 0.4f));
                }
                maxStep = Mathf.Max(maxStep, Quaternion.Angle(last, ct.rotation)); last = ct.rotation;
                yield return null;
            }
            Debug.Log($"[Начало] показ, камера: полный поворот на спуске {Quaternion.Angle(flyFrom, endRot):F0}°, наибольший поворот за кадр {maxStep:F1}°");
            caption = null; ct.SetPositionAndRotation(endPos, endRot);
            Arm2Hero.Manual = false; if (h.cam) h.cam.ResetView();
            Playing = false;
            Debug.Log("[Начало] показ закончен" + (skip ? " (пропущен игроком)" : "") + $", {t:F1} с");
        }

        static Vector3 Above(Terrain tr, Vector3 p, float min)
        {
            if (!tr) return p; float g = tr.SampleHeight(p) + tr.transform.position.y + min; if (p.y < g) p.y = g; return p;
        }

        static bool Skip()
        {
            var kb = Keyboard.current;      // только Esc (автор 16.12): клик показ не прерывает. Паузу это нажатие не откроет: PfPause ждёт !Arm2Hero.Manual
            return kb != null && kb.escapeKey.wasPressedThisFrame;
        }

        void Update()
        {
            var c = PfClimber.Live;
            if (!DoorOpen && c && c.Hooked) OpenDoor("альпинист на спине");
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float u = PfHints.U;
            if (Playing)
            {
                if (caption != null) { PfHints.Msg(Screen.height - 140f * u, captionA, caption, true); PfHints.Row(0f, true, Screen.height - 88f * u, 0.8f, "Esc: пропустить"); }
                return;
            }
            var h = Arm2Hero.Live; var c = PfClimber.Live; var shop = GetComponent<PfBodyShop>();
            if (!h || !h.body || !c) return;
            bool live = !Arm2Hero.Manual && !(shop && shop.Delivered) && !PfDemoEnd.Ended;
            Vector3 hp = h.body.Rb.position;
            // закрытый вход: зачем он закрыт
            bool atDoor = live && !DoorOpen && haveEntrance && (hp - entrance).sqrMagnitude < 2.4f * 2.4f;
            float aDoor = PfHints.Alpha(211, atDoor);
            if (aDoor > 0.003f) PfHints.Row(0f, true, PfHints.SlotHookY + 52f * u, aDoor, "приёмная откроется, когда принесёшь альпиниста");
            // метка цели
            var cam = h.cam ? h.cam.GetComponent<Camera>() : Camera.main; if (!cam) return;
            bool carry = c.Hooked;
            if (carry && !haveEntrance) return;
            Vector3 target = carry ? entrance : c.Center + Vector3.up * 0.5f;
            float dist = Vector3.Distance(hp, target);
            float a = PfHints.Alpha(carry ? 213 : 212, live && c.Alive && dist > 2.5f);
            if (a <= 0.003f) { haveMark = false; return; }
            if (shownDist < 0 || Mathf.Abs(dist - shownDist) > 0.7f) shownDist = Mathf.RoundToInt(dist);     // число не мигает между соседними на границе округления
            string text = PfText.T(carry ? "приёмная " : "альпинист ") + shownDist + PfText.T(" м");
            float w = (text.Length * 10.5f + 26f) * u;
            // место метки сглажено: числа — в PfTuning (автор 16.12: «ещё плавнее, ты её метаешь по поверхности»)
            var tune = PfTuning.Live; Vector2 want = MarkAt(cam, target, w, u) + new Vector2(w * 0.5f, 0f);       // по середине метки: смена ширины текста её не двигает
            if (!haveMark) { markAim = markNow = want; markVel = Vector2.zero; haveMark = true; }
            if ((want - markAim).magnitude > tune.markDeadZone) markAim = want;
            markNow = tune.markFollowTime > 0.001f ? Vector2.SmoothDamp(markNow, markAim, ref markVel, tune.markFollowTime, Mathf.Infinity, Time.unscaledDeltaTime) : markAim;
            MarkPos = new Vector2(Mathf.Round(markNow.x - w * 0.5f), Mathf.Round(markNow.y));
            PfHints.RowAt(MarkPos.x, 0, MarkPos.y, a * 0.9f, text);
        }

        int shownDist = -1; bool haveMark; Vector2 markAim, markNow, markVel;
        /// <summary>Левый верхний угол метки цели на экране (для проверок).</summary>
        public static Vector2 MarkPos { get; private set; }

        /// <summary>Где стоит метка: цель в кадре — над целью; вне кадра или за плоскостью камеры — на краю поля по направлению к цели.
        /// Направление берётся в осях камеры, поэтому при переходе цели через плоскость камеры метка не прыгает (автор 16.12: «жесть дёргается» —
        /// альпинист выше и впереди, камера смотрит вниз, угол до цели около 90°, и старая формула по знаку глубины перекидывала метку через экран).</summary>
        static Vector2 MarkAt(Camera cam, Vector3 target, float w, float u)
        {
            float x0 = 150f * u + w * 0.5f, x1 = Screen.width - 150f * u - w * 0.5f, y0 = 170f * u, y1 = Screen.height - 200f * u;
            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), p;
            Vector3 v = cam.transform.InverseTransformPoint(target);
            bool inside = false; p = c;
            if (v.z > 0.05f)
            {
                Vector3 sp = cam.WorldToScreenPoint(target); p = new Vector2(sp.x, Screen.height - sp.y);
                inside = p.x >= x0 && p.x <= x1 && p.y >= y0 && p.y <= y1;
            }
            if (!inside)
            {
                Vector2 d = new Vector2(v.x, -v.y); if (d.sqrMagnitude < 1e-8f) d = Vector2.up;
                float k = float.MaxValue;
                if (d.x > 1e-6f) k = Mathf.Min(k, (x1 - c.x) / d.x); else if (d.x < -1e-6f) k = Mathf.Min(k, (x0 - c.x) / d.x);
                if (d.y > 1e-6f) k = Mathf.Min(k, (y1 - c.y) / d.y); else if (d.y < -1e-6f) k = Mathf.Min(k, (y0 - c.y) / d.y);
                p = c + d * k;
            }
            return new Vector2(p.x - w * 0.5f, p.y - 20f * u);
        }
    }
}
