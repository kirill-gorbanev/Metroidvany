using UnityEngine;
using Fortress.Platformer;

namespace Fortress.Sound
{
    /// <summary>Звук альпиниста и событий забега (кусок 4b): крюк (выстрел, натяжение, посадка, срыв), дыхание пока жив, смерть,
    /// флажок-сейв, поломка робота, медпункт и деньги. Всё по публичному состоянию PfClimber / PfRun / PfRobotBreak / PfBodyShop.</summary>
    public sealed class ClimberSound : MonoBehaviour
    {
        [Range(0f, 1f)] public float hookGain = 0.7f, breathGain = 0.22f, saveGain = 0.28f, breakGain = 0.8f, coinGain = 0.45f;
        public Vector2 breathGap = new Vector2(3.5f, 6f);
        public float breathGapHooked = 2.2f;

        AudioClip swish, clink, breath, coin, spark, creak, snap, crash, thud; AudioClip[] bell;
        AudioSource breathSrc;
        PfClimber cl; bool hooked, seated, alive = true; int breaks;
        PfCheckpoint lastFlag; int robotBreaks, deliveries; bool ended;
        float breathNext, creakNext, coinNext; int coinsLeft;
        public int Events;

        static AudioClip One(AudioClip[] all, string n) { return System.Array.Find(all, c => c.name == n); }

        void Awake()
        {
            var all = Resources.LoadAll<AudioClip>("MountainSound/climber");
            swish = One(all, "hook_swish"); clink = One(all, "hook_clink"); breath = One(all, "breath_1"); coin = One(all, "coin_1");
            spark = One(all, "spark_1"); creak = One(all, "rope_creak"); snap = One(all, "snap_1"); crash = One(all, "crash_1");
            thud = Resources.Load<AudioClip>("MountainSound/body/hit_body_1");
            int n = 0; foreach (var c in all) if (c.name.StartsWith("bell_")) n++;
            bell = new AudioClip[n]; n = 0; foreach (var c in all) if (c.name.StartsWith("bell_")) bell[n++] = c;
            var go = new GameObject("дыхание"); go.transform.SetParent(transform, false);
            breathSrc = go.AddComponent<AudioSource>(); breathSrc.clip = breath; breathSrc.playOnAwake = false; breathSrc.spatialBlend = 1f;
            breathSrc.minDistance = 1.5f; breathSrc.maxDistance = 9f;      // билд 2: было 2 / 25 м — вздохи были слышны у флажка «Начало тропы» и читались как случайный шум breathSrc.rolloffMode = AudioRolloffMode.Linear;
            robotBreaks = PfRobotBreak.Breaks; deliveries = PfBodyShop.Deliveries; lastFlag = PfRun.Last; ended = PfDemoEnd.Ended;
            breathNext = Time.unscaledTime + 3f;
        }

        void Update()
        {
            var ms = MountainSound.Live; if (ms == null) return; var pool = ms.Pool;
            float m = Time.timeScale > 0f ? MountainSound.SfxVol : 0f;
            float now = Time.unscaledTime;

            var c = PfClimber.Live;
            if (c != cl) { cl = c; if (c) { hooked = c.Hooked; seated = c.Seated; alive = c.Alive; breaks = c.Breaks; } }
            if (cl)
            {
                Vector3 p = cl.Center;
                if (cl.Hooked != hooked)
                {
                    hooked = cl.Hooked; Events++;
                    if (hooked) { pool.PlayAt(swish, p, hookGain * m, Random.Range(0.9f, 1.05f)); pool.PlayAt(clink, p, hookGain * 0.8f * m, 0.9f); }
                    else pool.PlayAt(swish, p, hookGain * 0.4f * m, 0.7f);
                }
                if (cl.Seated != seated) { seated = cl.Seated; if (seated) { pool.PlayAt(thud, p, hookGain * 0.7f * m, 1.1f); pool.PlayAt(clink, p, hookGain * 0.5f * m, 0.7f); Events++; } }
                // натяжение: пока подтягивается — скрип каната зёрнами
                if (hooked && !seated && now > creakNext && creak) { creakNext = now + creak.length * 0.9f + Random.Range(0f, 1.5f); pool.PlayAt(creak, p, 0.35f * m, Random.Range(0.9f, 1.2f), SoundPool.PrioLow); }
                if (cl.Breaks != breaks)
                {
                    breaks = cl.Breaks; float k = Mathf.Clamp01(cl.LastBreakForce / 3500f); Events++;
                    pool.PlayAt(snap, p, hookGain * (0.5f + 0.5f * k) * m, Random.Range(0.9f, 1.1f), SoundPool.PrioHigh);
                }
                if (cl.Alive != alive)
                {
                    alive = cl.Alive;
                    if (!alive) { breathSrc.Stop(); pool.PlayAt(thud, p, hookGain * m, 0.75f, SoundPool.PrioHigh); pool.PlayAt(breath, p, breathGain * m, 0.6f, SoundPool.PrioHigh); Events++; }
                }
                // дыхание, пока жив: реже в покое, чаще на спине у робота
                breathSrc.transform.position = p;
                if (alive && !breathSrc.isPlaying && now > breathNext && breath)
                {
                    breathSrc.volume = Mathf.Min(1f, breathGain * m * SoundTrim.Of(breath)); breathSrc.pitch = Random.Range(0.92f, 1.04f) * (hooked ? 1.08f : 1f); breathSrc.Play();
                    breathNext = now + breath.length + (hooked ? breathGapHooked : Random.Range(breathGap.x, breathGap.y));
                }
            }

            // флажок-сейв: новый последний флажок — мягкий колокольчик
            if (PfRun.Last != lastFlag) { lastFlag = PfRun.Last; if (lastFlag && bell.Length > 0) { pool.Play(bell[Random.Range(0, bell.Length)], saveGain * m, Random.Range(0.8f, 0.95f)); Events++; } }
            // поломка робота при большом падении
            if (PfRobotBreak.Breaks != robotBreaks)
            {
                robotBreaks = PfRobotBreak.Breaks; Events++;
                float k = Mathf.Clamp01(PfRobotBreak.LastImpactSpeed / 9f);
                pool.Play(crash, breakGain * m, 0.8f, 0f, SoundPool.PrioHigh); pool.Play(spark, breakGain * 0.8f * m, 0.9f, 0f, SoundPool.PrioHigh); pool.Play(snap, breakGain * 0.5f * m * (0.5f + k), 0.6f, 0f, SoundPool.PrioHigh);
            }
            // медпункт: деньги — три монеты подряд
            if (PfBodyShop.Deliveries != deliveries) { deliveries = PfBodyShop.Deliveries; coinsLeft = 3; coinNext = now + 0.5f; Events++; }
            if (coinsLeft > 0 && now > coinNext) { coinsLeft--; coinNext = now + 0.16f; pool.Play(coin, coinGain * m, Random.Range(0.95f, 1.2f)); }
            if (PfDemoEnd.Ended && !ended) { ended = true; Events++; }
        }
    }
}
