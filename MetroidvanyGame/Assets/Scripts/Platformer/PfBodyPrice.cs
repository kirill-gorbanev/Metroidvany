using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЦЕНА ТЕЛА (автор 2026-12-12: «деньги в SO положи сумму 1000»). Сколько платит домик-приёмная за одно принесённое тело.</summary>
    [CreateAssetMenu(fileName = "BodyPrice", menuName = "Fortress/Платформер/Цена тела")]
    public class PfBodyPrice : ScriptableObject
    {
        public int amount = 1000;
    }
}
