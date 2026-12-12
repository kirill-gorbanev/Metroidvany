using UnityEngine;
using Fortress.Hero.Arm2;

namespace Fortress.Sound
{
    /// <summary>Звук руки героя (кусок 3a): серво плеча и кисти, хват и отпускание по материалу.
    /// Только читает Arm2 снаружи (положение кисти, угловые скорости звеньев, st.gripped) — контроллер не меняется.</summary>
    public sealed class HeroSound : MonoBehaviour
    {
        [Header("Серво")]
        [Range(0f, 1f)] public float servoGain = 0f;       // 12.12: клип-вентилятор звучал как двигатель и шумел при каждом движении — выключен до настоящего серво-клипа
        public float handSpeedFull = 0.8f, jointSpeedFull = 8f;
        [Range(0f, 0.5f)] public float idleDead = 0.2f;
        public Vector2 servoPitch = new Vector2(0.7f, 1.6f);
        [Header("Хват")]
        [Range(0f, 1f)] public float gripGain = 0.8f;
        [Range(0f, 1f)] public float releaseGain = 0.35f;

        const int Kinds = 5;
        readonly AudioClip[][] grip = new AudioClip[Kinds][];
        AudioSource servo;
        Arm2Hero hero;
        Vector3 prevHand; bool havePrev, wasGripped;
        float speed, peak, level;
        public float Level => level;
        /// <summary>Счётчики для проверки в Play: хватов и отпусканий, максимум уровня серво, последний материал.</summary>
        public int Grips, Releases; public float MaxLevel, LastVol; public Surface LastSurface;

        void Awake()
        {
            var all = Resources.LoadAll<AudioClip>("MountainSound/hand");
            var names = new[] { "grip_rock_", "grip_snow_", "grip_wood_", "grip_metal_", "grip_body_" };
            for (int k = 0; k < Kinds; k++)
            {
                int n = 0; foreach (var c in all) if (c.name.StartsWith(names[k])) n++;
                grip[k] = new AudioClip[n]; n = 0;
                foreach (var c in all) if (c.name.StartsWith(names[k])) grip[k][n++] = c;
            }
            // тела (альпиниста) своих клипов пока нет — берём глухой камень
            if (grip[(int)Surface.Body].Length == 0) grip[(int)Surface.Body] = grip[(int)Surface.Rock];
            var go = new GameObject("серво руки"); go.transform.SetParent(transform, false);
            servo = go.AddComponent<AudioSource>();
            servo.clip = System.Array.Find(all, c => c.name == "servo");
            servo.loop = true; servo.playOnAwake = false; servo.spatialBlend = 0f; servo.volume = 0f;
            if (servo.clip) servo.Play();
        }

        void Update()
        {
            var h = Arm2Hero.Live;
            if (h != hero) { hero = h; havePrev = false; wasGripped = false; }
            float dt = Time.deltaTime;
            if (!hero || !hero.arm || dt <= 0f) { servo.volume = 0f; return; }

            Vector3 hand = hero.arm.HandPos;
            if (havePrev)
            {
                float v = (hand - prevHand).magnitude / dt;
                speed += (v - speed) * (1f - Mathf.Exp(-dt / 0.06f));
            }
            prevHand = hand; havePrev = true;
            peak = Mathf.Max(speed, peak - dt * 2f);

            float rot = 0f;
            if (hero.arm.upper) rot += hero.arm.upper.angularVelocity.magnitude;
            if (hero.arm.fore) rot += hero.arm.fore.angularVelocity.magnitude;
            float target = Mathf.Clamp01(Mathf.Clamp01(speed / handSpeedFull) * 0.6f + Mathf.Clamp01(rot / jointSpeedFull) * 0.6f);
            target = Mathf.Clamp01((target - idleDead) / (1f - idleDead));        // дрожь в покое серво не включает
            level += (target - level) * (1f - Mathf.Exp(-dt / (target > level ? 0.08f : 0.25f)));
            float m = Time.timeScale > 0f ? MountainSound.Master : 0f;
            servo.volume = servoGain * Mathf.Pow(level, 0.8f) * m;
            servo.pitch = Mathf.Lerp(servoPitch.x, servoPitch.y, level);
            if (level > MaxLevel) MaxLevel = level; LastVol = servo.volume;

            bool g = hero.state.gripped;
            if (g != wasGripped)
            {
                var pool = MountainSound.Live ? MountainSound.Live.Pool : null;
                if (pool != null)
                {
                    var col = hero.grip ? hero.grip.GripCollider : null;
                    if (!col && hero.state.targetHold) col = hero.state.targetHold.GetComponentInChildren<Collider>();
                    var bank = grip[(int)SurfaceKind.Of(col)];
                    if (bank.Length > 0)
                    {
                        var clip = bank[Random.Range(0, bank.Length)];
                        if (g) Grips++; else Releases++; LastSurface = SurfaceKind.Of(col);
                        float p = Mathf.Clamp01(peak / 1.0f);
                        if (g) pool.Play(clip, gripGain * (0.3f + 0.7f * p) * m, Random.Range(0.92f, 1.08f));
                        else pool.Play(clip, releaseGain * (0.5f + 0.5f * p) * m, Random.Range(1.2f, 1.35f));
                    }
                }
                wasGripped = g;
            }
        }
    }
}
