using System.Collections.Generic;
using UnityEngine;

namespace Fortress.Sound
{
    /// <summary>Подрезка громкости клипов (замер 13.12: клипы разной громкости, коэффициенты их не выравнивали). Множитель по имени клипа;
    /// считается один раз на клип, дальше — поиск по словарю без выделений.</summary>
    public static class SoundTrim
    {
        static readonly Dictionary<AudioClip, float> cache = new Dictionary<AudioClip, float>(128);
        static readonly string[] prefix = { "grip_wood_", "grip_rock_", "servo_", "coin_", "breath_", "click_", "hit_wood_", "near", "bell_" };
        static readonly float[] gain =   { 0.25f,         2.5f,         0.4f,    0.4f,    5f,        0.7f,     0.5f,        0.63f,  0.8f };

        public static float Of(AudioClip c)
        {
            if (!c) return 1f;
            if (cache.TryGetValue(c, out var g)) return g;
            g = 1f;
            for (int i = 0; i < prefix.Length; i++) if (c.name.StartsWith(prefix[i])) { g = gain[i]; break; }
            cache[c] = g;
            return g;
        }
    }

    /// <summary>Пул одиночных звуков: фиксированное число источников, создаются один раз. При нехватке голосов вытесняется самый
    /// неважный (приоритет, потом громкость, потом давность); новый звук слабее всех играющих — пропускается. Каждый звук
    /// добавляет «энергию эффектов» — по ней фон (музыка, ветер) приглушается под звуки. Ничего не выделяется за кадр.</summary>
    public sealed class SoundPool
    {
        public const int PrioLow = 1, PrioMid = 2, PrioHigh = 3;
        readonly AudioSource[] src; readonly float[] vol, startedAt; readonly int[] prio;
        public readonly int Voices;
        /// <summary>Энергия недавних эффектов (затухает, tau ≈ 0.35 с) и приглушение фона 0.55..1.</summary>
        public static float Energy { get; private set; }
        public static float Duck { get; private set; } = 1f;
        public static int Dropped;

        public SoundPool(Transform parent, int voices, UnityEngine.Audio.AudioMixerGroup group)
        {
            Voices = voices; src = new AudioSource[voices]; vol = new float[voices]; startedAt = new float[voices]; prio = new int[voices];
            for (int i = 0; i < voices; i++)
            {
                var go = new GameObject("голос " + i); go.transform.SetParent(parent, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 0f; a.outputAudioMixerGroup = group;
                src[i] = a;
            }
        }

        /// <summary>Раз в кадр: затухание энергии и плавное приглушение (атака 0.05 с, спад 0.8 с).</summary>
        public static void Tick(float dt)
        {
            Energy *= Mathf.Exp(-dt / 0.35f);
            float target = 1f - Mathf.Clamp01(Energy / 0.6f) * 0.45f;
            Duck += (target - Duck) * (1f - Mathf.Exp(-dt / (target < Duck ? 0.05f : 0.8f)));
        }

        public int Play(AudioClip clip, float volume, float pitch = 1f, float pan = 0f, int priority = PrioMid) { return Play(clip, volume, pitch, pan, priority, false, default); }

        int Play(AudioClip clip, float volume, float pitch, float pan, int priority, bool at, Vector3 pos)
        {
            if (!clip) return -1;
            volume *= SoundTrim.Of(clip);
            if (volume <= 0.001f) return -1;
            int pick = -1; float worst = float.MaxValue;
            for (int i = 0; i < Voices; i++)
            {
                if (!src[i].isPlaying) { pick = i; worst = -1f; break; }
                float score = prio[i] * 100000f + vol[i] * 1000f - (Time.unscaledTime - startedAt[i]);   // неважный, тихий и давний — первый на вытеснение
                if (score < worst) { worst = score; pick = i; }
            }
            if (src[pick].isPlaying && (prio[pick] > priority || (prio[pick] == priority && vol[pick] > volume * 1.5f))) { Dropped++; return -1; }
            var a = src[pick];
            if (at) { a.transform.position = pos; a.spatialBlend = 1f; a.minDistance = 3f; a.maxDistance = 45f; a.rolloffMode = AudioRolloffMode.Linear; } else a.spatialBlend = 0f;
            a.clip = clip; a.volume = Mathf.Min(1f, volume); a.pitch = pitch; a.panStereo = pan; a.Play();
            vol[pick] = volume; startedAt[pick] = Time.unscaledTime; prio[pick] = priority;
            Energy += Mathf.Min(1f, volume) * (priority >= PrioHigh ? 2f : 1f);
            return pick;
        }

        /// <summary>То же, но звук стоит в точке мира (3D): тише с расстоянием.</summary>
        public int PlayAt(AudioClip clip, Vector3 pos, float volume, float pitch = 1f, int priority = PrioMid) { return Play(clip, volume, pitch, 0f, priority, true, pos); }
    }
}
