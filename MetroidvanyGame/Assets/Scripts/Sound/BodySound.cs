using UnityEngine;
using Fortress.Hero.Arm2;

namespace Fortress.Sound
{
    /// <summary>Звук тела героя (кусок 3b): удары корпуса (от скорости по нормали) и волочение по поверхности (от скорости).
    /// Читает Arm2 снаружи: тело Arm2Body.Rb и своё касание BodyContactSound на том же объекте, что Arm2BodyContact.</summary>
    public sealed class BodySound : MonoBehaviour
    {
        [Header("Удары")]
        [Range(0f, 1f)] public float hitGain = 0.8f;
        [Tooltip("Слабее этой скорости по нормали (м/с) удар не звучит; 5.5 — порог поломки, громкость максимум")]
        public float hitMin = 0.6f, hitFull = 5.5f;
        public float hitGap = 0.08f;
        [Header("Волочение")]
        [Range(0f, 1f)] public float dragGain = 0.35f;
        [Tooltip("Медленнее этой скорости тела (м/с) не слышно; выше dragFull — частота и громкость максимум")]
        public float dragMin = 0.08f, dragFull = 1.2f;
        public Vector2 dragInterval = new Vector2(0.6f, 0.18f);

        const int Kinds = 5;
        static readonly string[] names = { "rock", "snow", "wood", "metal", "body" };
        readonly AudioClip[][] hit = new AudioClip[Kinds][], drag = new AudioClip[Kinds][];
        AudioClip[] hitBody;                                                       // корпус робота — металл: звучит под любой удар
        Arm2Hero hero; BodyContactSound bcs;
        float lastHit = -9f, nextDrag;
        public int Hits, Drags; public float LastHitVol, LastDragVol; public Surface LastSurface;

        static AudioClip[] Bank(AudioClip[] all, string prefix)
        {
            int n = 0; foreach (var c in all) if (c.name.StartsWith(prefix)) n++;
            var a = new AudioClip[n]; n = 0; foreach (var c in all) if (c.name.StartsWith(prefix)) a[n++] = c;
            return a;
        }

        void Awake()
        {
            var all = Resources.LoadAll<AudioClip>("MountainSound/body");
            for (int k = 0; k < Kinds; k++) { hit[k] = Bank(all, "hit_" + names[k] + "_"); drag[k] = Bank(all, "drag_" + names[k] + "_"); }
            hitBody = hit[(int)Surface.Metal];
            // у тела альпиниста волочения нет — глухой камень
            if (drag[(int)Surface.Body].Length == 0) drag[(int)Surface.Body] = drag[(int)Surface.Rock];
            for (int k = 0; k < Kinds; k++) if (hit[k].Length == 0) hit[k] = hit[(int)Surface.Rock];
        }

        void Update()
        {
            var h = Arm2Hero.Live;
            if (h != hero) { hero = h; bcs = null; }
            var pool = MountainSound.Live ? MountainSound.Live.Pool : null;
            if (!hero || pool == null || !hero.body || !hero.body.Rb) return;
            if (!bcs)
            {
                var src = hero.arm ? hero.arm.bodyContact : null; if (!src) return;
                bcs = src.GetComponent<BodyContactSound>();
                if (!bcs) { bcs = src.gameObject.AddComponent<BodyContactSound>(); bcs.heroRoot = src.heroRoot; }
            }
            float m = Time.timeScale > 0f ? MountainSound.SfxVol : 0f;
            float now = Time.unscaledTime;

            // удар
            float v = bcs.impactSpeed;
            if (v > 0f)
            {
                var col = bcs.impactCol; bcs.impactSpeed = 0f; bcs.impactCol = null;
                if (v >= hitMin && now - lastHit > hitGap)
                {
                    lastHit = now;
                    float k = Mathf.Clamp01((v - hitMin) / (hitFull - hitMin));
                    var s = SurfaceKind.Of(col); LastSurface = s;
                    float vol = hitGain * (0.2f + 0.8f * k) * m; LastHitVol = vol;
                    float pitch = Mathf.Lerp(1.15f, 0.8f, k);                      // сильнее — ниже и тяжелее
                    pool.Play(hitBody[Random.Range(0, hitBody.Length)], vol * 0.9f, pitch * Random.Range(0.95f, 1.05f), 0f, SoundPool.PrioHigh);
                    var bank = hit[(int)s];
                    pool.Play(bank[Random.Range(0, bank.Length)], vol * 0.8f, pitch * Random.Range(0.95f, 1.05f), 0f, SoundPool.PrioHigh);
                    Hits++;
                }
            }

            // волочение: зёрна короткого клипа, чаще и громче со скоростью
            if (Time.fixedTime - bcs.stayAt < 0.12f && bcs.stayFloor)
            {
                Vector3 vel = hero.body.Rb.linearVelocity - bcs.PlatformVelocity(); float sp = vel.magnitude;
                if (sp > dragMin && !hero.state.hanging)
                {
                    float k = Mathf.Clamp01((sp - dragMin) / (dragFull - dragMin));
                    nextDrag -= Time.deltaTime;
                    if (nextDrag <= 0f)
                    {
                        nextDrag = Mathf.Lerp(dragInterval.x, dragInterval.y, k);
                        var s = SurfaceKind.Of(bcs.stayCol); LastSurface = s;
                        var bank = drag[(int)s];
                        if (bank.Length > 0)
                        {
                            LastDragVol = dragGain * (0.25f + 0.75f * k) * m;
                            pool.Play(bank[Random.Range(0, bank.Length)], LastDragVol, Mathf.Lerp(0.9f, 1.15f, k) * Random.Range(0.96f, 1.04f), 0f, SoundPool.PrioLow);
                            Drags++;
                        }
                    }
                }
                else nextDrag = 0f;
            }
            else nextDrag = 0f;
        }
    }
}
