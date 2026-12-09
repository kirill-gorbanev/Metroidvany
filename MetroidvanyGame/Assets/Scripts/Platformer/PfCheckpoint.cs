using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ОТМЕТКА ВОЗВРАТА уровня «Платформер 01» (2026-11-28; план: «столбик в начале каждой зоны, касание телом — отметка
    /// запомнена; пауза → вернуться на отметку — единственный телепорт, и его нажимает игрок»).
    /// Триггер-шар вокруг столбика: коснулся телом или рукой — отметка стала последней (PfRun), столбик загорелся.
    /// Сам героя не двигает — возврат делает PfRun по кнопке игрока.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public class PfCheckpoint : MonoBehaviour
    {
        public string title;
        public Vector3 spawn;           // точка на опоре под центром тела
        public float yaw;               // лицом куда при возврате
        public float radius = 0.6f;
        public Renderer post;           // столбик
        public Material idle, visited, active;
        public int postSlot;            // слот материала на рендерере (у модели вымпела первый слот — металл колец, ткань — другой)

        void Awake()
        {
            var sc = GetComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = radius;
        }

        void OnTriggerEnter(Collider other)
        {
            if (PfRun.Last == this || !PfRun.IsHero(other)) return;
            PfRun.SetCheckpoint(this);
        }

        /// <summary>Вид столбика: горит — последняя, бледная — была, синяя — ещё нет.</summary>
        public void Show(bool isLast)
        {
            if (!post) return;
            SetMat(isLast ? active : visited);
        }

        public void ResetView() { if (post && idle) SetMat(idle); }

        void SetMat(Material m)
        {
            var ms = post.sharedMaterials;
            if (postSlot <= 0 && ms.Length <= 1) { post.sharedMaterial = m; return; }
            if (postSlot < ms.Length) { ms[postSlot] = m; post.sharedMaterials = ms; }
        }
    }
}
