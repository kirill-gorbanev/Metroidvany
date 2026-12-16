using System.Linq;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>Доделки приёмной, которые ставятся кодом при запуске (сцена не правится). Зовётся из PfBodyShop.Awake.
    /// Перенос приёмной и старта к «Началу тропы» с правкой рельефа, сделанный 16.12 как ответ на «расстояния сократить», автор отменил в тот же день:
    /// «я не просил — убирай». Здание, старт и рельеф — как в сцене.</summary>
    public static class PfBase
    {
        /// <summary>Предметы приёмной твёрдые (автор 16.12: «поставь коллайдеры, а то мы проходим насквозь предметов»; то же в плейтесте 15.12 и на DTF:
        /// «через текстуры можно пройти»). Стол, шкафчики, полки, аптечки ставились как декор без коллайдеров. Каждому предмету набора (Prop_*)
        /// без своего коллайдера — коробка по его сетке. Стены, пол и потолок не трогаются: у них свои правила.</summary>
        public static int SolidProps(Transform shop)
        {
            int n = 0;
            foreach (var prop in shop.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Prop_") && !t.GetComponentInChildren<Collider>(true)).ToArray())
                foreach (var mf in prop.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.sharedMesh) continue;
                    var b = mf.sharedMesh.bounds; var box = mf.gameObject.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; n++;
                }
            // СТЕНЫ: у стеновых модулей набора коллайдер — невыпуклая сетка, она держит только изнутри. Снаружи тело проходило сквозь фасад
            // и сквозь закрытый вход (замер 16.12: пробный шар 0,15 м прошёл в двух местах из четырёх). Каждому модулю стены — сплошная коробка по сетке.
            // Рама входа не трогается: проём должен остаться проёмом (его закрывает заглушка — копия бокового модуля, уже с коробкой).
            int walls = 0;
            foreach (var mf in shop.GetComponentsInChildren<MeshFilter>(true))
            {
                string nm = mf.name; if (!mf.sharedMesh || mf.GetComponent<BoxCollider>()) continue;
                if (!(nm.StartsWith("стена") || nm.StartsWith("задняя") || nm.StartsWith("фасад: боковой") || nm.StartsWith("фасад: витрина"))) continue;
                var b = mf.sharedMesh.bounds; var box = mf.gameObject.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; walls++;
            }
            if (n + walls > 0) Physics.SyncTransforms();
            Debug.Log($"[Приёмная] стенам поставлены сплошные коллайдеры: {walls}");
            Debug.Log($"[Приёмная] предметам приёмной поставлены коллайдеры: {n}");
            return n;
        }
    }
}
