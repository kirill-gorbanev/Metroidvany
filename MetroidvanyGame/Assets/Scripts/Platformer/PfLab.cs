using Fortress.Hero.Arm2;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortress.Platformer
{
    /// <summary>ЛАБОРАТОРИЯ ДВИЖУЩИХСЯ ПЛОЩАДОК (сцена PlatformLab, 2026-12-09; design/platform_lab.md). Автор: «двигающиеся платформы
    /// предлагаю проработать в лаборатории, а не в игровой локации». Этот класс — места стендов (одни для сборщика, клавиш и бота)
    /// и клавиши 1…5, 0: постановка героя на стенд (это старт, не движение).</summary>
    public class PfLab : MonoBehaviour
    {
        [System.Serializable]
        public struct Stand
        {
            public string name;
            [Tooltip("Опора, на которую ставится герой (площадка или настил); пусто — пол.")]
            public Transform support;
            [Tooltip("Где центр опоры тела относительно опоры (в её осях) и куда лицом (градусы вокруг вертикали, в её осях).")]
            public Vector3 local; public float yaw;
        }
        public Stand[] stands = new Stand[0];
        public static PfLab Live { get; private set; }
        void OnEnable() { Live = this; }
        void OnDisable() { if (Live == this) Live = null; }

        /// <summary>Поставить героя на опору: точка local на её верху (в осях опоры), лицом yaw. Опора — где она сейчас.</summary>
        public static void Place(Arm2Hero hero, Transform support, Vector3 local, float yaw)
        {
            Vector3 p = local; Quaternion r = Quaternion.Euler(0f, yaw, 0f);
            if (support)
            {
                var rb = support.GetComponent<Rigidbody>();
                Vector3 sp = rb ? rb.position : support.position; Quaternion sr = rb ? rb.rotation : support.rotation;
                p = sp + sr * local; r = sr * r;
            }
            // альпинист на спине переезжает вместе с героем (как при возврате к отметке)
            var cl = PfClimber.Live; Vector3 at = p + Vector3.up * (Arm2Body.Height * 0.5f + 0.01f);
            if (cl) cl.TeleportWith(() => hero.PlaceAtStart(at, r)); else hero.PlaceAtStart(at, r);
            if (hero.cam) hero.cam.ResetView();
        }

        string shown = ""; float shownAt = -99f;
        void Update()
        {
            var kb = Keyboard.current; var hero = Arm2Hero.Live;
            if (kb == null || !hero || Arm2Hero.Manual) return;
            for (int i = 0; i < stands.Length && i < 10; i++)
                if (kb[i == 9 ? Key.Digit0 : Key.Digit1 + i].wasPressedThisFrame)
                { Place(hero, stands[i].support, stands[i].local, stands[i].yaw); shown = stands[i].name; shownAt = Time.unscaledTime; }
        }

        void OnGUI()
        {
            string keys = "";
            for (int i = 0; i < stands.Length && i < 10; i++) keys += $"{(i == 9 ? 0 : i + 1)} — {stands[i].name}   ";
            GUI.Label(new Rect(12f, 28f, 1400f, 22f), "лаборатория площадок:  " + keys);
            if (Time.unscaledTime - shownAt < 2f) GUI.Label(new Rect(12f, 48f, 600f, 22f), "стенд: " + shown);
        }
    }
}
