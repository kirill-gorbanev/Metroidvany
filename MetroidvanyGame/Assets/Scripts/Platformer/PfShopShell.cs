using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ОБШИВКА ПРИЁМНОЙ НЕ ЗАСЛОНЯЕТ ГЕРОЯ (автор 13.12, билд: «камера внутри перекрывается неадекватно» — кадр занят наружной обшивкой, робота не видно).
    /// Камера проекта — обычная от третьего лица, она не менялась; стены у дома двусторонние, и камера, оказавшаяся за стеной или под крышей, видит их.
    /// Пока герой в доме или в дверях (контур пола + 1.5 м), каждая деталь обшивки (стены, фасад, столбы, потолок), которую пересекает отрезок
    /// камера → герой (или внутри которой камера), перестаёт рисоваться (тени остаются). Герой и физика не трогаются; вне дома всё как было.</summary>
    public class PfShopShell : MonoBehaviour
    {
        class Piece { public Renderer r; public UnityEngine.Rendering.ShadowCastingMode mode; public bool hidden; }
        readonly List<Piece> pieces = new List<Piece>();
        Bounds floor; bool haveFloor; Camera cam;
        /// <summary>Герой сейчас считается «в доме» (для проверок).</summary>
        public static bool Inside { get; private set; }
        /// <summary>Сколько деталей обшивки сейчас не рисуется (для проверок).</summary>
        public int HiddenCount { get { int n = 0; foreach (var p in pieces) if (p.hidden) n++; return n; } }

        void Awake()
        {
            bool first = true;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                string n = r.name;
                if (n.StartsWith("пол"))
                {
                    // пол — в осях самого дома: дом стоит под углом, и мировой прямоугольник вокруг него захватывал площадку снаружи
                    var lb = r.localBounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                        Vector3 p = transform.InverseTransformPoint(r.transform.TransformPoint(corner));
                        if (first) { floor = new Bounds(p, Vector3.zero); first = false; } else floor.Encapsulate(p);
                    }
                    haveFloor = true;
                }
                else if (n.StartsWith("потолок") || n.StartsWith("стена") || n.StartsWith("задняя") || n.StartsWith("фасад") || n.StartsWith("угловой")) pieces.Add(new Piece { r = r, mode = r.shadowCastingMode });
            }
            if (!haveFloor) Debug.LogError("[Приёмная] обшивка: пол не найден — камера не будет раздевать стены");
        }

        void LateUpdate()
        {
            var hero = Arm2Hero.Live; if (!haveFloor || !hero || !hero.body) { Restore(); return; }
            if (!cam) cam = Camera.main; if (!cam) return;
            Vector3 h = hero.body.Rb.position, c = cam.transform.position;
            // только когда герой внутри дома (автор 16.12: снаружи у стены «текстуры растворяются» — было «контур пола + 1.5 м» по мировым осям)
            float m = PfTuning.Live.shellHideMargin * 2f; var near = floor; near.Expand(new Vector3(m, 6f, m));     // Expand удваивает
            Inside = near.Contains(transform.InverseTransformPoint(h));
            if (!Inside) { Restore(); return; }
            Vector3 d = h - c; float len = d.magnitude; var ray = new Ray(c, d / Mathf.Max(len, 0.001f));
            foreach (var p in pieces)
            {
                if (!p.r) continue;
                var b = p.r.bounds; b.Expand(0.15f);
                bool block = b.Contains(c) || (b.IntersectRay(ray, out float dist) && dist < len);
                if (block && !p.hidden) { p.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; p.hidden = true; }
                else if (!block && p.hidden) { p.r.shadowCastingMode = p.mode; p.hidden = false; }
            }
        }

        void Restore() { foreach (var p in pieces) if (p.hidden && p.r) { p.r.shadowCastingMode = p.mode; p.hidden = false; } }
        void OnDisable() { Restore(); }
    }
}
