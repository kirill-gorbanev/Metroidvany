using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>Передатчик срыва: сочленение крюка висит на тазе рэгдолла альпиниста, а событие OnJointBreak приходит только объекту с
    /// сочленением — отсюда оно уходит в PfClimber. Ставит PfClimber.Awake.</summary>
    public class PfClimberJoint : MonoBehaviour
    {
        public PfClimber owner;
        void OnJointBreak(float force) { if (owner) owner.JointBroke(force); }
    }
}
