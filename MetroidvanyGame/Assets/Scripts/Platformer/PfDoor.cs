using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ДВЕРЬ-РЕШЁТКА уровня «Платформер 01» (2026-11-28): закрывает проём; рычаг (PfLever) её открывает — плавно поднимается
    /// на lift за time с и остаётся. Кинематический Rigidbody, только MovePosition (тело под ней не давит: поднимается вверх).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PfDoor : MonoBehaviour
    {
        public float lift = 1.3f, time = 1.5f;
        public bool IsOpen { get; private set; }
        public static readonly List<PfDoor> All = new List<PfDoor>();
        Rigidbody rb; Vector3 closed; float t;

        void Awake() { rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate; closed = rb.position; }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Open() { IsOpen = true; }
        public void ResetDoor() { IsOpen = false; t = 0f; rb.position = closed; transform.position = closed; }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            if (!IsOpen || t >= time) return;
            t = Mathf.Min(time, t + dt);
            float u = t / time; u = u * u * (3f - 2f * u);
            rb.MovePosition(closed + Vector3.up * lift * u);
        }
    }
}
