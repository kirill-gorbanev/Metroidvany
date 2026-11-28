using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>НАЖИМНАЯ ПЛИТА уровня «Платформер 01» (2026-11-28): тело героя над плитой — нажата (спускает ловушку для стража).
    /// Своего коллайдера-триггера нет: проверка — центр тела над прямоугольником плиты (как у ломкой доски), шаг физики.
    /// Плита вдавливается рисунком на 1 см (коллайдер стоит — тело не дёргает).</summary>
    [DefaultExecutionOrder(-86)]
    public class PfPlate : MonoBehaviour
    {
        public Vector2 size = new Vector2(0.7f, 0.6f);   // x, z
        public PfGuardTrap trap;
        public Transform look; public Renderer lookR; public Material up, pressed;
        public bool Pressed { get; private set; }
        public static readonly System.Collections.Generic.List<PfPlate> All = new System.Collections.Generic.List<PfPlate>();
        Vector3 look0;

        void Awake() { if (look) look0 = look.localPosition; }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        /// <summary>Точка на опоре в плоскости плиты внутри неё (для бота).</summary>
        public bool Contains(Vector3 p) { Vector3 l = transform.InverseTransformPoint(p); return Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.z) < size.y * 0.5f; }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            var h = Arm2Hero.Live; bool on = false;
            if (h && h.body)
            {
                Vector3 l = transform.InverseTransformPoint(h.body.Rb.position);
                on = Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.z) < size.y * 0.5f && l.y > 0f && l.y < 0.3f;
            }
            if (on && !Pressed && trap) trap.Spring();
            Pressed = on;
            if (look) look.localPosition = look0 - Vector3.up * (on ? 0.01f : 0f);
            if (lookR && up && pressed) lookR.sharedMaterial = on ? pressed : up;
        }
    }
}
