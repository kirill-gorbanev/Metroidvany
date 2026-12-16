using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЦЕПЬ ЗВЕНЬЕВ КОНВЕЙЕРА «Горы 01» — вид ленты одним куском (автор 16.12: «конвейер имеет 2 заворота, которые идут в пол в никуда —
    /// некрасиво… сделать без таких визуальных грязных кусков»). Звенья идут по одной плавной линии от приёмной до камней: прямо из двери,
    /// дуга, прямо к камням. Концов два: в приёмной и у камней — там звено переваливается через валик под порог и выезжает с другого конца.
    /// На дуге звенья лежат внахлёст, как плиты багажной ленты, поэтому щелей на внешней стороне нет.
    /// Только вид: возят тело участки PfBelt (у каждого свой кинематический Rigidbody и своё направление), скорость берётся у них.
    /// Лежит в сцене; линия (path) и звенья записаны туда скриптом редактора.</summary>
    public class PfBeltChain : MonoBehaviour
    {
        [Tooltip("Линия ленты в мире: от конца в приёмной до конца у камней.")]
        public Vector3[] path;
        public Transform[] slats;
        public float pitch = 0.2f, roll = 0.1f;
        [Tooltip("Наклон звена вперёд, градусы: звенья лежат внахлёст и не мерцают друг в друге.")]
        public float shingle = 3.5f;
        [SerializeField] float[] cum; [SerializeField] float length, loop;
        float phase;

        /// <summary>Пересчитать длины и расставить звенья (зовёт скрипт редактора после записи линии).</summary>
        public void Rebuild()
        {
            cum = new float[path.Length]; for (int i = 1; i < path.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            length = cum[cum.Length - 1]; loop = slats.Length * pitch; Place();
        }

        void Update()
        {
            if (slats == null || slats.Length == 0 || PfBelt.All.Count == 0) return;
            float v = PfBelt.All[0].Speed; if (Mathf.Abs(v) < 1e-4f) return;
            phase = Mathf.Repeat(phase + v * Time.deltaTime, loop); Place();
        }

        void At(float s, out Vector3 p, out Vector3 fwd)
        {
            s = Mathf.Clamp(s, 0f, length); int i = 1; while (i < cum.Length - 1 && cum[i] < s) i++;
            float seg = Mathf.Max(cum[i] - cum[i - 1], 1e-5f); p = Vector3.Lerp(path[i - 1], path[i], (s - cum[i - 1]) / seg); fwd = (path[i] - path[i - 1]).normalized;
        }

        void Place()
        {
            if (cum == null || cum.Length != path.Length) return; float arc = Mathf.PI * 0.5f * roll;
            for (int i = 0; i < slats.Length; i++)
            {
                var t = slats[i]; if (!t) continue; float s = Mathf.Repeat(i * pitch + phase, loop); bool show = true; Vector3 p, f; float tilt = shingle;
                if (s <= length) At(s, out p, out f);
                else if (s <= length + arc) { float a = (s - length) / roll; At(length, out p, out f); Vector3 up = Up(f); p += f * (roll * Mathf.Sin(a)) - up * (roll * (1f - Mathf.Cos(a))); tilt += a * Mathf.Rad2Deg; }
                else if (s >= loop - arc) { float a = (loop - s) / roll; At(0f, out p, out f); Vector3 up = Up(f); p += -f * (roll * Mathf.Sin(a)) - up * (roll * (1f - Mathf.Cos(a))); tilt -= a * Mathf.Rad2Deg; }
                else { At(0f, out p, out f); p += Vector3.down * 0.6f; show = false; }
                t.SetPositionAndRotation(p, Quaternion.LookRotation(f, Up(f)) * Quaternion.Euler(tilt, 0f, 0f));
                if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
            }
        }

        static Vector3 Up(Vector3 f) { Vector3 side = Vector3.Cross(Vector3.up, f).normalized; return Vector3.Cross(f, side).normalized; }
    }
}
