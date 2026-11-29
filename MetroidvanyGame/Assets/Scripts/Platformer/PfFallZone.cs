using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПРОВАЛ уровня «Платформер 02» (2026-11-29; автор: «под платформой — телепорт в начало зоны»). Область под
    /// движущимися платформами: центр тела опустился в неё — герой возвращается в начало зоны (spawn, лицом yaw).
    /// Это решение автора — второе разрешённое перемещение героя, кроме кнопки «вернуться на отметку». Наказание — время.
    /// Своего коллайдера нет — проверка по центру тела, как у плит первого уровня. Шагается и ботом (FixedStep).</summary>
    public class PfFallZone : MonoBehaviour
    {
        public Vector3 size = new Vector3(4f, 1f, 4f);   // область в локальных осях (центр — позиция объекта)
        public Vector3 spawn; public float yaw;
        public string title = "начало зоны";
        public static int Falls { get; private set; }
        public static readonly List<PfFallZone> All = new List<PfFallZone>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Falls = 0; }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Inside(Vector3 p)
        {
            Vector3 l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.y) < size.y * 0.5f && Mathf.Abs(l.z) < size.z * 0.5f;
        }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            var h = Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return;
            if (!Inside(h.body.Rb.position)) return;
            h.PlaceAtStart(spawn + Vector3.up * (Arm2Body.Height * 0.5f + 0.005f), Quaternion.Euler(0f, yaw, 0f));
            if (h.cam) h.cam.ResetView();
            Falls++;
            PfRun.Say("Упал — назад в " + title);
        }

        void OnDrawGizmos() { Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.4f); Gizmos.matrix = transform.localToWorldMatrix; Gizmos.DrawWireCube(Vector3.zero, size); }
    }
}
