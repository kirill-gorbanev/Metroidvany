using UnityEngine;

namespace Fortress.Hero.Arm2
{
    /// <summary>Касания тела — из самой физики (события столкновений тела), без запросов. Висит на теле героя.
    /// Нужны блоку «Рука», чтобы понять: тело упёрлось во что-то впереди по ходу тяги (грань ступени).
    /// Урок 4: это те же коллайдеры, что двигаются; урок 11: никаких своих прямоугольников «обрыв / стена».</summary>
    public class Arm2BodyContact : MonoBehaviour
    {
        public Transform heroRoot;
        public const int Max = 12;
        public readonly Vector3[] normals = new Vector3[Max];
        public readonly Vector3[] points = new Vector3[Max];
        /// <summary>Чьё это касание: тело физики (платформа) или null — неподвижный мир.</summary>
        public readonly Rigidbody[] bodies = new Rigidbody[Max];
        public int count;
        /// <summary>Сколько нормалей этого шага пришло «наоборот» и было развёрнуто (для замеров и записи).</summary>
        public int flipped;
        /// <summary>Выключатель правила «нормаль — от чужого к своему» (только для замера «до правки»).</summary>
        public static bool Orient = true;

        /// <summary>Блок прочитал — ждать касаний следующего шага.</summary>
        public void Clear()
        {
            if (count > 0 || lastCount > 0)
            {
                lastCount = count; lastFlipped = flipped; lastUp = 0;
                for (int i = 0; i < count; i++) if (normals[i].y > 0.3f) lastUp++;
            }
            count = 0; flipped = 0;
        }
        /// <summary>Что было в прошлом прочитанном шаге (для записи состояния): касаний, из них опорных, развёрнутых нормалей.</summary>
        public int lastCount, lastUp, lastFlipped;

        void OnCollisionStay(Collision c) { Take(c); }
        void OnCollisionEnter(Collision c) { Take(c); }

        void Take(Collision c)
        {
            for (int i = 0; i < c.contactCount && count < Max; i++)
            {
                var cp = c.GetContact(i);
                if (!cp.otherCollider || cp.otherCollider.transform.IsChildOf(heroRoot)) continue;     // своя рука — не опора и не преграда
                // НОРМАЛЬ — ВСЕГДА ОТ ЧУЖОГО К СВОЕМУ ТЕЛУ. Unity отдаёт её в том порядке, в каком пара коллайдеров записана в физике,
                // а порядок меняется, когда коллайдер заново вставляется в сцену физики (выключили и включили, добавили, убрали).
                // Замер лаборатории 12.12: тело лежит на площадке, после перевставки коллайдеров все четыре касания приходят с
                // нормалью (0, −1, 0) — «опоры нет», и при каждом хвате через 0.08 с включался «вис»: рука несёт вес вверх и не тянет
                // вдоль площадки (автор 10.12: «торможение, трение бесконечное»; записи 215108 и 001633 — «вис» в каждом хвате).
                // Правило: свой коллайдер выпуклый, точка касания — на его поверхности, значит нормаль «к своему» смотрит от точки
                // к его середине. Смотрит наоборот — разворачиваем.
                Vector3 n = cp.normal;
                if (Orient && cp.thisCollider && Vector3.Dot(n, cp.thisCollider.bounds.center - cp.point) < 0f) { n = -n; flipped++; }
                normals[count] = n; points[count] = cp.point; bodies[count] = cp.otherCollider.attachedRigidbody; count++;
            }
        }
    }
}
