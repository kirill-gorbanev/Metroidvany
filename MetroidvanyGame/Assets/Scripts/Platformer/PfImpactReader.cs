using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>Читает «большое падение» из скорости тела (контроллер героя не трогается): за последние ~0.1 с (6 шагов) скорость ВНИЗ была не меньше
    /// порога, а полная скорость упала вдвое — это удар падения. Берётся именно вертикальная скорость: скольжение вдоль крутого склона
    /// быстрое, но не падение (автор 12.12: «вот тут падение уже = поломка» — на осыпи считалась полная скорость). Порог 5.0 м/с вниз ≈ падение с 1.3 м
    /// (замер: обычная игра ≤ 1.7 м/с вниз, настоящее падение ≥ 7.8; design/mountain_01.md).</summary>
    public class PfImpactReader
    {
        readonly float[] sp = new float[6], down = new float[6]; int i;
        public float PeakDown { get; private set; }

        /// <summary>Вызывать каждый FixedUpdate. Возвращает вертикальную скорость падения (м/с, &gt; 0) в шаг удара, иначе 0.</summary>
        public float Read(Rigidbody rb, float threshold)
        {
            var v = rb.linearVelocity; sp[i % sp.Length] = v.magnitude; down[i % sp.Length] = Mathf.Max(0f, -v.y); i++;
            float pk = 0f, pd = 0f; for (int k = 0; k < sp.Length; k++) { pk = Mathf.Max(pk, sp[k]); pd = Mathf.Max(pd, down[k]); }
            PeakDown = pd;
            return pd >= threshold && v.magnitude < pk * 0.5f ? pd : 0f;
        }

        public void Clear() { System.Array.Clear(sp, 0, sp.Length); System.Array.Clear(down, 0, down.Length); PeakDown = 0f; }
    }
}
