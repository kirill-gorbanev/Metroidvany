using System.Collections;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>Отладочные аргументы командной строки СБОРКИ (автор 13.12: финал в exe надо проверять в exe). Без аргумента компонент ничего не делает.
    /// -startAtShop       — альпинист на спину, робот с ним переносится в зону «на лечение» (сдача должна случиться сама, потом финал);
    /// -startAtShop:dead  — то же, но альпинист мёртв (сообщение «за погибшего не платят», тело возвращается на уступ);
    /// -startFall         — альпинист на спину, робот переносится на 9 м над склоном и падает (сообщения «Робот сломан», счётчик «Поломки»);
    /// -autoClick         — когда финал показан, через 3 с «нажимает» обе кнопки (PfDemoEnd.Open → строка в Player.log);
    /// -shot=<префикс>    — снимки экрана каждые 3 с: префикс_0.png …</summary>
    public class PfDebugArgs : MonoBehaviour
    {
        static string Arg(string key) { foreach (var a in System.Environment.GetCommandLineArgs()) if (a == key || a.StartsWith(key + ":") || a.StartsWith(key + "=")) return a; return null; }

        IEnumerator Start()
        {
            string shot = Arg("-shot"), shop = Arg("-startAtShop"), fall = Arg("-startFall"), click = Arg("-autoClick"), tour = Arg("-shellTour");
            if (shot == null && shop == null && fall == null && click == null && tour == null) yield break;
            Debug.Log("[Отладка] аргументы: " + string.Join(" ", System.Environment.GetCommandLineArgs()));
            if (shot != null) StartCoroutine(Shots(shot.Substring(shot.IndexOf('=') + 1)));
            if (click != null) StartCoroutine(Click());
            if (tour != null) { StartCoroutine(Tour()); yield break; }
            if (shop == null && fall == null) yield break;
            var wait = new WaitForSeconds(0.5f);
            while (!Arm2Hero.Live || !Arm2Hero.Live.body || !PfClimber.Live) yield return wait;
            yield return new WaitForSeconds(1.5f);
            var c = PfClimber.Live; var h = Arm2Hero.Live; var hb = h.body.Rb;
            hb.position = c.Center + new Vector3(0f, 1.0f, -1.2f); hb.linearVelocity = Vector3.zero; Physics.SyncTransforms();
            if (shop != null)
            {
                // сдача проверяется без переноса робота с грузом на спине (перенос рвёт крюк — это проверка, а не игра): тело кладётся в зону само
                var s0 = FindAnyObjectByType<PfBodyShop>(); var z0 = s0.dropoffs[0].zone;
                if (shop.EndsWith(":dead")) c.Kill();
                c.PlaceRest(z0.transform.TransformPoint(z0.center) + Vector3.up * 0.4f, Quaternion.identity);
                Debug.Log("[Отладка] тело" + (c.Alive ? "" : " (мёртвое)") + " положено в зону «" + s0.dropoffs[0].name + "»");
                yield break;
            }
            yield return wait; c.Hook();
            float t = 0f; while (!c.Seated && t < 12f) { t += Time.deltaTime; yield return null; }
            Debug.Log("[Отладка] альпинист на спине: " + c.Seated); yield return new WaitForSeconds(1f);
            {
                var tr = Terrain.activeTerrain; Vector3 p = hb.position; Vector3 q = new Vector3(p.x + 3f, 0f, p.z + 6f);
                float gy = tr.SampleHeight(q) + tr.transform.position.y;
                c.TeleportWith(() => h.PlaceAtStart(new Vector3(q.x, gy + 9f, q.z), Quaternion.identity));
                Debug.Log("[Отладка] робот сброшен с 9 м над склоном");
            }
        }

        /// <summary>Обход: снаружи → в дверях → у стола; герой ставится (без груза), в каждой точке камера сбрасывается за героя; снимки -shot идут сами.</summary>
        IEnumerator Tour()
        {
            while (!Arm2Hero.Live || !Arm2Hero.Live.body) yield return null;
            yield return new WaitForSeconds(2f);
            var h = Arm2Hero.Live; var s = FindAnyObjectByType<PfBodyShop>(); var tr = Terrain.activeTerrain;
            Vector3 table = s.dropoffs[0].zone.transform.TransformPoint(s.dropoffs[0].zone.center); Vector3 door = table;
            foreach (var r in s.GetComponentsInChildren<Renderer>()) if (r.name == "фасад: вход") door = r.bounds.center;
            Vector3 dir = door - table; dir.y = 0f; dir.Normalize();
            Vector3 G(Vector3 p) => new Vector3(p.x, tr.SampleHeight(p) + tr.transform.position.y + 0.35f, p.z);
            Vector3[] pts = { G(door + dir * 5f), G(door + dir * 0.4f), table + Vector3.up * 0.1f };
            string[] names = { "снаружи", "в дверях", "у стола" };
            for (int i = 0; i < pts.Length; i++)
            {
                PfRobotBreak.Ignore(1.5f); h.PlaceAtStart(pts[i], Quaternion.LookRotation(-dir)); if (h.cam) h.cam.ResetView();
                Debug.Log("[Отладка] обход: " + names[i] + " " + pts[i]);
                yield return new WaitForSeconds(3f);
            }
        }

        IEnumerator Shots(string prefix)
        {
            for (int i = 0; i < 14; i++) { yield return new WaitForSecondsRealtime(1.5f); ScreenCapture.CaptureScreenshot(prefix + "_" + i + ".png"); Debug.Log("[Отладка] снимок " + prefix + "_" + i + ".png"); }
        }

        IEnumerator Click()
        {
            while (!PfDemoEnd.Ended) yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForSecondsRealtime(5f);
            var e = FindAnyObjectByType<PfDemoEnd>(); PfDemoEnd.Open(e.YoutubeUrl); PfDemoEnd.Open(e.DtfUrl);
        }
    }
}
