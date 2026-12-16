using System.Linq;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЛЕНТА У СТАРТА «Горы 01», кусок 1 (автор 16.12: «поставить эскалатор, чтоб конвейер в нужную сторону крутил… катсцена — потом сразу
    /// включается конвейер и робот едет к камням… если робот пытается повернуться не в ту сторону, эскалатор его толкает к камням в гору»).
    /// Причина: после показа игрок хочет к альпинисту, управления ещё не знает, а ровное ползание не даёт ни одного решения и позволяет уйти не туда.
    /// Форма: мир сам везёт к первому камню — первое решение игрока это первый хват.
    /// Физика настоящая: кинематический Rigidbody, в каждом шаге «назад телепортом, вперёд MovePosition» — тело едет трением, как на PfMover.
    /// Собрана из плит пола приёмной (готовый набор). Три участка: дверь приёмной → площадка → старт → камни. Без альпиниста везёт к камням,
    /// с альпинистом на спине — обратно к двери и быстрее («эскалатор будет его быстрее везти к двери, которая будет открыта»).
    /// Числа — PfTuning (startBelt, beltSpeed, beltSpeedBack, beltWidth). Участки лежат в сцене; если их там нет, строятся кодом из PfOpening.</summary>
    [DefaultExecutionOrder(-100)]   // раньше героя, как PfMover
    public class PfBelt : MonoBehaviour
    {
        /// <summary>Все участки ленты, от двери приёмной к камням.</summary>
        public static readonly System.Collections.Generic.List<PfBelt> All = new System.Collections.Generic.List<PfBelt>();
        public static PfBelt Live => All.Count > 0 ? All[All.Count - 1] : null;      // участок у камней
        [SerializeField] Vector3 dir; [SerializeField] float length;
        /// <summary>Направление участка «к камням» (вдоль поверхности).</summary>
        public Vector3 Dir => dir;
        public float Length => length;
        /// <summary>Скорость ленты сейчас, м/с (плюс — к камням).</summary>
        public float Speed { get; private set; }
        Rigidbody rb;
        const float SlatPitch = 0.22f, Roll = 0.11f;      // шаг звеньев и радиус валика на концах, м
        [SerializeField] Transform[] slats; [SerializeField] float loop; [SerializeField] bool arcStart = true, arcEnd = true; [SerializeField] Vector3 slatOffset;
        float phase, sinceReady;

        void Update() { if (slats == null || slats.Length == 0 || Mathf.Abs(Speed) < 1e-4f) return; phase = Mathf.Repeat(phase + Speed * Time.deltaTime, loop); Place(); }

        /// <summary>Звенья по кругу: верх ленты → через валик вниз под землю → под землёй назад (не рисуются) → из-под земли через валик наверх.</summary>
        void Place()
        {
            if (slats == null) return; float arc = Mathf.PI * 0.5f * Roll, half = length * 0.5f;
            for (int i = 0; i < slats.Length; i++)
            {
                var t = slats[i]; if (!t) continue; float s = Mathf.Repeat(i * SlatPitch + phase, loop); bool show = true; Vector3 p; float tilt = 0f;
                if (s <= length) p = new Vector3(0f, 0f, -half + s);
                else if (arcEnd && s <= length + arc) { float a = (s - length) / Roll; p = new Vector3(0f, -Roll * (1f - Mathf.Cos(a)), half + Roll * Mathf.Sin(a)); tilt = a; }
                else if (arcStart && s >= loop - arc) { float a = (loop - s) / Roll; p = new Vector3(0f, -Roll * (1f - Mathf.Cos(a)), -half - Roll * Mathf.Sin(a)); tilt = -a; }
                else { p = new Vector3(0f, -0.5f, 0f); show = false; }
                t.localPosition = p; t.localRotation = Quaternion.Euler(tilt * Mathf.Rad2Deg, 0f, 0f);
                if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); if (!rb) rb = GetComponent<Rigidbody>(); }
        void OnDisable() { All.Remove(this); }

        /// <summary>Лента от точки a до точки b по земле (обе — на рельефе), шириной width. tile — плита пола, с которой берётся вид.</summary>
        public static PfBelt Create(Vector3 a, Vector3 b, float width, Renderer tile, string name = "Гора: лента старта", bool arcAtStart = true, bool arcAtEnd = true, float lift = 0.04f)
        {
            Vector3 along = b - a; float len = along.magnitude; if (len < 0.05f) return null; along /= len;
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized, up = Vector3.Cross(along, side).normalized;
            var go = new GameObject(name); go.transform.SetPositionAndRotation((a + b) * 0.5f + up * lift, Quaternion.LookRotation(along, up));
            var belt = go.AddComponent<PfBelt>(); belt.dir = along; belt.length = len;
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0f, -0.06f, 0f); box.size = new Vector3(width, 0.12f, len);
            belt.rb = go.AddComponent<Rigidbody>(); belt.rb.isKinematic = true; belt.rb.interpolation = RigidbodyInterpolation.None;
            // ВИД: поперечные звенья из плиты пола приёмной. Звенья едут вместе с лентой, на конце переваливаются через валик вниз под землю
            // и выезжают из-под земли в начале (автор 16.12: «конвейер… из ленты, которые едут по кругу — уходит под землю и выезжает с другой стороны»).
            if (tile && tile.GetComponent<MeshFilter>() && tile.GetComponent<MeshFilter>().sharedMesh)
            {
                var mesh = tile.GetComponent<MeshFilter>().sharedMesh; var mb = mesh.bounds;
                belt.arcStart = arcAtStart; belt.arcEnd = arcAtEnd; float arc = Mathf.PI * 0.5f * Roll;
                int n = Mathf.CeilToInt((len + (arcAtStart ? arc : 0f) + (arcAtEnd ? arc : 0f)) / SlatPitch) + 1; belt.loop = n * SlatPitch;
                Vector3 sc = new Vector3(width / Mathf.Max(mb.size.x, 0.01f), 0.03f / Mathf.Max(mb.size.y, 0.01f), (SlatPitch - 0.025f) / Mathf.Max(mb.size.z, 0.01f));
                belt.slats = new Transform[n]; belt.slatOffset = new Vector3(-mb.center.x * sc.x, -mb.max.y * sc.y, -mb.center.z * sc.z);
                for (int i = 0; i < n; i++)
                {
                    var pivot = new GameObject("звено " + (i + 1)).transform; pivot.SetParent(go.transform, false);
                    var t = new GameObject("плита"); t.transform.SetParent(pivot, false); t.transform.localScale = sc; t.transform.localPosition = belt.slatOffset;
                    t.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = t.AddComponent<MeshRenderer>(); mr.sharedMaterials = tile.sharedMaterials; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    belt.slats[i] = pivot;
                }
                belt.Place();
            }
            Physics.SyncTransforms(); if (!All.Contains(belt)) All.Add(belt);
            return belt;
        }

        void FixedUpdate()
        {
            var tune = PfTuning.Live;
            // куски 2 и 3: с альпинистом на спине лента идёт обратно, к двери, и быстрее; без него — к камням (кто повернул не туда, того везёт обратно)
            var c = PfClimber.Live; bool carrying = c && c.Hooked && c.Alive;
            // пауза после показа (автор 16.12: «не хватает пространства между катсценой и как конвейер включился»): игрок успевает осмотреться
            if (PfOpening.Ready) sinceReady += Time.fixedDeltaTime; else sinceReady = 0f;
            float want = !Application.isPlaying || sinceReady < tune.beltStartDelay || PfDemoEnd.Ended || PfBodyShop.Deliveries > 0 ? 0f : carrying ? -tune.beltSpeedBack : tune.beltSpeed;   // включается, когда показ закончен
            Speed = Mathf.MoveTowards(Speed, want, 2.5f * Time.fixedDeltaTime);                // разгон без рывка
            if (Mathf.Abs(Speed) < 1e-4f) return;
            Vector3 d = Dir * Speed * Time.fixedDeltaTime;
            rb.position -= d; rb.MovePosition(rb.position + d);                               // поверхность «едет», сама лента стоит на месте
        }
    }
}
