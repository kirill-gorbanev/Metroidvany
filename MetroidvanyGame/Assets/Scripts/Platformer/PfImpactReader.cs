using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>Читает «большое падение» из скорости тела (контроллер героя не трогается). Удар = за последние ~0.1 с (6 шагов) скорость была велика,
    /// а теперь упала вдвое (или потеряла ≥ 4 м/с). «Велика» — любое из двух: скорость ВНИЗ ≥ downThreshold (падение с высоты) или полная скорость
    /// ≥ totalThreshold (падение/съезд по крутому склону — вертикальная часть мала, но удар о склон тот же; автор 12.12: «падение на уступе под
    /// мостом должно ломать»). Замер: обычная игра ≤ 2.5 м/с полной и ≤ 1.7 вниз; настоящее падение ≥ 8 полной (design/mountain_01.md).</summary>
    public class PfImpactReader
    {
        readonly float[] sp = new float[6], down = new float[6]; int i;
        public float PeakDown { get; private set; }
        public float PeakTotal { get; private set; }
        /// <summary>Резкая остановка была, но порог не набран (для журнала подбора порога).</summary>
        public bool NearMiss { get; private set; }

        /// <summary>Вызывать каждый FixedUpdate. Возвращает скорость удара, м/с (&gt; 0), в шаг удара, иначе 0.</summary>
        public float Read(Rigidbody rb, float downThreshold, float totalThreshold)
        {
            var v = rb.linearVelocity; float now = v.magnitude; sp[i % sp.Length] = now; down[i % sp.Length] = Mathf.Max(0f, -v.y); i++;
            float pk = 0f, pd = 0f; for (int k = 0; k < sp.Length; k++) { pk = Mathf.Max(pk, sp[k]); pd = Mathf.Max(pd, down[k]); }
            PeakDown = pd; PeakTotal = pk;
            bool stopped = now < pk * 0.5f || pk - now >= 4f;
            NearMiss = stopped && (pd >= downThreshold || pk >= totalThreshold) == false;
            return stopped && (pd >= downThreshold || pk >= totalThreshold) ? Mathf.Max(pd, pk) : 0f;
        }

        public void Clear() { System.Array.Clear(sp, 0, sp.Length); System.Array.Clear(down, 0, down.Length); PeakDown = 0f; PeakTotal = 0f; }
    }
}
