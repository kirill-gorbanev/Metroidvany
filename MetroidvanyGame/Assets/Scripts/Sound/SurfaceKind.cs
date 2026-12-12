using System.Collections.Generic;
using UnityEngine;

namespace Fortress.Sound
{
    public enum Surface { Rock, Snow, Wood, Metal, Body }

    /// <summary>Из чего сделана поверхность — для звука. Тегов и физ-материалов в сцене нет, поэтому по имени объекта
    /// (и родителей): доски, перила, стойки — дерево; кабина, рельс, рычаг — металл; террейн — снег; остальное — камень.
    /// Ответ запоминается на коллайдер: строки разбираются один раз, потом поиск по словарю без выделений.</summary>
    public static class SurfaceKind
    {
        static readonly Dictionary<Collider, Surface> cache = new Dictionary<Collider, Surface>(64);

        public static Surface Of(Collider c)
        {
            if (!c) return Surface.Rock;
            if (cache.TryGetValue(c, out var s)) return s;
            s = Detect(c);
            cache[c] = s;
            return s;
        }

        static Surface Detect(Collider c)
        {
            if (c is TerrainCollider) return Surface.Snow;
            var t = c.transform;
            for (int i = 0; i < 4 && t; i++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("альпинист") || n.Contains("climber")) return Surface.Body;
                if (n.Contains("кабин") || n.Contains("рельс") || n.Contains("трос") || n.Contains("рычаг") || n.Contains("ручка") || n.Contains("подъёмн") || n.Contains("подъемн") || n.Contains("rail") || n.Contains("lift")) return Surface.Metal;
                if (n.Contains("доск") || n.Contains("перил") || n.Contains("стойк") || n.Contains("поручень") || n.Contains("rope") || n.Contains("plank") || n.Contains("wood")) return Surface.Wood;
            }
            return Surface.Rock;
        }
    }
}
