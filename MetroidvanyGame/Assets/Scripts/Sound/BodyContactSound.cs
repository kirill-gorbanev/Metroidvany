using UnityEngine;

namespace Fortress.Sound
{
    /// <summary>Свой слушатель касаний тела героя (Arm2 не меняется: события столкновений Unity шлёт всем компонентам объекта).
    /// Копит самый сильный удар шага и последнюю поверхность под телом; BodySound забирает это в Update.</summary>
    public sealed class BodyContactSound : MonoBehaviour
    {
        public Transform heroRoot;
        /// <summary>Самый сильный удар с прошлого забора: скорость по нормали (м/с) и коллайдер.</summary>
        public float impactSpeed; public Collider impactCol;
        /// <summary>Последняя поверхность в касании и когда (Time.fixedTime); «опорное» касание — нормаль по модулю y > 0.3.</summary>
        public Collider stayCol; public float stayAt = -9f; public bool stayFloor;

        Collider resolved; Platformer.PfMover mover; Platformer.PfLift lift;
        /// <summary>Скорость площадки под телом (челнок, подъёмник): волочение меряется относительно неё, а не мира.</summary>
        public Vector3 PlatformVelocity()
        {
            if (stayCol != resolved)
            {
                resolved = stayCol;
                mover = stayCol ? stayCol.GetComponentInParent<Platformer.PfMover>() : null;
                lift = stayCol ? stayCol.GetComponentInParent<Platformer.PfLift>() : null;
            }
            return mover ? mover.Velocity : lift ? lift.Velocity : Vector3.zero;
        }

        void OnCollisionEnter(Collision c)
        {
            if (!Own(c)) return;
            float v = 0f;
            int n = c.contactCount;
            if (n > 0) v = Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal));
            if (v > impactSpeed) { impactSpeed = v; impactCol = c.collider; }
            Stay(c);
        }

        void OnCollisionStay(Collision c) { if (Own(c)) Stay(c); }

        bool Own(Collision c) { return c.collider && (!heroRoot || !c.collider.transform.IsChildOf(heroRoot)); }

        void Stay(Collision c)
        {
            stayCol = c.collider; stayAt = Time.fixedTime;
            stayFloor = c.contactCount > 0 && Mathf.Abs(c.GetContact(0).normal.y) > 0.3f;
        }
    }
}
