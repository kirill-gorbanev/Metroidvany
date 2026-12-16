using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПОДЪЁМНИК «Горы 01» (автор 2026-12-05: «сделай подъёмник — рычаг переключает направление»). Площадка ездит
    /// по прямой между a (низ) и b (верх) и стоит на концах. Рычаг — на самой площадке: взялся за ручку и потянул «на себя»
    /// на pullToSwitch — направление переключилось (вверх ↔ вниз), в том числе на ходу. Один хват — одно переключение.
    /// Кинематический Rigidbody, только MovePosition: герой и груз едут трением, как на PfMover. Разгон и торможение плавные.</summary>
    [DefaultExecutionOrder(-100)]   // раньше героя, как PfMover
    [RequireComponent(typeof(Rigidbody))]
    public class PfLift : MonoBehaviour
    {
        public Vector3 a, b;                       // центр площадки внизу и вверху (мир)
        [Tooltip("Линия хода от a до b по точкам (мир): повторяет профиль склона. Пусто — прямая a–b.")]
        public Vector3[] path;
        public float speed = 0.66f, accel = 0.8f;  // скорость v автора; разгон, м/с²
        public Collider handle;                    // ручка рычага (едет с площадкой)
        public Transform leverVisual;              // модель рычага: наклонена в сторону хода
        public float leverTilt = 28f, pullToSwitch = 0.05f;
        [Tooltip("Радиосигнал робота (автор 2026-12-05: «пускай он радиосигналом управляет»): E — вверх, Q — вниз, если герой ближе этого, м.")]
        public float radioRange = 25f;

        /// <summary>+1 — едет / стоит наверху, −1 — едет / стоит внизу.</summary>
        public int Dir { get; private set; } = -1;
        /// <summary>Где площадка: 0 — внизу, 1 — вверху.</summary>
        public float S { get; private set; }
        public Vector3 Velocity { get; private set; }
        public int Switches { get; private set; }
        public static readonly List<PfLift> All = new List<PfLift>();

        Rigidbody rb; float v, lastDist, pulled; bool had, fired; Quaternion lever0;

        void Awake()
        {
            rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.position = a; transform.position = a;
            if (leverVisual) { lever0 = leverVisual.localRotation; leverVisual.localRotation = lever0 * Quaternion.Euler(-leverTilt, 0f, 0f); }
        }
        void OnEnable() { All.Add(this); if (handle) Arm2Grip.Levers.Add(handle); }       // ручка — рычаг: тело к ней не тянет
        void OnDisable() { All.Remove(this); if (handle) Arm2Grip.Levers.Remove(handle); }

        public void Switch() { Dir = -Dir; Switches++; }

        bool Poly => path != null && path.Length >= 2;
        public float Length
        {
            get
            {
                if (!Poly) return Vector3.Distance(a, b);
                float l = 0f; for (int i = 0; i + 1 < path.Length; i++) l += Vector3.Distance(path[i], path[i + 1]);
                return l;
            }
        }
        /// <summary>Точка линии хода на расстоянии d от низа.</summary>
        public Vector3 At(float d)
        {
            if (!Poly) { float l = Vector3.Distance(a, b); return Vector3.Lerp(a, b, l > 1e-4f ? d / l : 0f); }
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float seg = Vector3.Distance(path[i], path[i + 1]);
                if (d <= seg || i + 2 == path.Length) return Vector3.Lerp(path[i], path[i + 1], seg > 1e-5f ? Mathf.Clamp01(d / seg) : 0f);
                d -= seg;
            }
            return path[path.Length - 1];
        }

        /// <summary>Герой в зоне радиосигнала этого подъёмника.</summary>
        public bool InRadio
        {
            get { var h = Arm2Hero.Live; return h && h.body && h.body.Rb && Vector3.Distance(h.body.Rb.position, rb.position) < radioRange; }
        }

        /// <summary>Радиосигнал с направлением (автор 2026-12-05: «просто дай удалённый радиосигнал — с направлением, через кнопки»):
        /// up — ехать вверх, иначе вниз. Работает издалека: вызвать уехавшую площадку или поехать, стоя на ней.</summary>
        public bool Radio(bool up)
        {
            if (!InRadio) return false;
            int want = up ? 1 : -1;
            if (Dir != want) { Dir = want; Switches++; }
            return true;
        }

        void Update()
        {
            UpdateHintNear();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || Arm2Hero.Manual || Time.timeScale <= 0f) return;
            if (!hintNear) return;     // билд 2 (игрок с DTF 16.12): радио работает только там, где показана подсказка — у кабины или у остановки, а не с любого места горы
            if (kb.eKey.wasPressedThisFrame) Radio(true);
            else if (kb.qKey.wasPressedThisFrame) Radio(false);
        }

        void OnGUI()
        {
            // только рядом с подъёмником (макет 2026-12-12): 7 м до кабины или любой из двух остановок, гаснет с 9 м; пока кабина едет — окно шире, 12 / 14 м.
            // Сами клавиши работают дальше (radioRange) — это только показ.
            bool near = !Arm2Hero.Manual && hintNear;
            float al = PfHints.Alpha(hintId, near);
            if (al <= 0f) return;
            bool movingUp = Dir > 0 && S < 0.98f, movingDown = Dir < 0 && S > 0.02f;
            var up = new PfHints.Item { key = "E", arrow = "▲", arrowColor = movingUp ? PfHints.Moving : Dir < 0 ? PfHints.Bright : PfHints.Dim, bob = movingUp };
            var dn = new PfHints.Item { key = "Q", arrow = "▼", arrowColor = movingDown ? PfHints.Moving : Dir > 0 ? PfHints.Bright : PfHints.Dim, bob = movingDown };
            PfHints.Row(0f, true, PfHints.SlotRadioY, al, "подъёмник", up, dn);
        }
        static int nextHintId = 1000; readonly int hintId = nextHintId++;
        bool hintNear;
        void UpdateHintNear()
        {
            var h = Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) { hintNear = false; return; }
            Vector3 p = h.body.Rb.position;
            float d = Mathf.Min(Vector3.Distance(p, rb.position), Vector3.Distance(p, a), Vector3.Distance(p, b));
            bool moving = Velocity.sqrMagnitude > 0.0004f;
            hintNear = d < (hintNear ? (moving ? 14f : 9f) : (moving ? 12f : 7f));
        }
        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            // РЫЧАГ: кисть держит ручку и тянет «на себя» (длина «плечо–кисть» сокращается)
            var h = Arm2Hero.Live;
            bool holding = handle && h && h.state != null && h.state.gripped && handle.bounds.SqrDistance(h.state.gripPoint) < 0.06f * 0.06f;
            if (holding)
            {
                float d = h.state.pullLength;
                if (had && d < lastDist) pulled += lastDist - d;
                lastDist = d; had = true;
                if (!fired && pulled >= pullToSwitch) { fired = true; Switch(); }
            }
            else { had = false; fired = false; pulled = 0f; }

            // ХОД: к своему концу, с плавным разгоном и торможением у конца
            float len = Length; if (len < 1e-3f) return;
            float pos = S * len, left = (Dir > 0 ? len : 0f) - pos;
            float want = Mathf.Sign(left) * Mathf.Min(speed, Mathf.Sqrt(2f * accel * Mathf.Abs(left)));
            v = Mathf.MoveTowards(v, want, accel * dt);
            pos = Mathf.Clamp(pos + v * dt, 0f, len);
            if (Mathf.Abs(left) < 2e-3f && Mathf.Abs(v) < 0.05f) { pos = Dir > 0 ? len : 0f; v = 0f; }
            S = pos / len;
            Vector3 p = At(pos);
            Velocity = (p - rb.position) / Mathf.Max(dt, 1e-5f);
            rb.MovePosition(p);

            if (leverVisual)
                leverVisual.localRotation = Quaternion.Slerp(leverVisual.localRotation, lever0 * Quaternion.Euler(Dir > 0 ? leverTilt : -leverTilt, 0f, 0f), 1f - Mathf.Exp(-10f * dt));
        }
    }
}
