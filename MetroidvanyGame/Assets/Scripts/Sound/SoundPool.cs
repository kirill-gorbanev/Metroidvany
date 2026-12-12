using UnityEngine;

namespace Fortress.Sound
{
    /// <summary>Пул одиночных звуков: фиксированное число источников, создаются один раз; при нехватке голосов
    /// вытесняется самый тихий (или самый старый). Ничего не выделяется за кадр.</summary>
    public sealed class SoundPool
    {
        readonly AudioSource[] src; readonly float[] vol, startedAt;
        public readonly int Voices;

        public SoundPool(Transform parent, int voices, UnityEngine.Audio.AudioMixerGroup group)
        {
            Voices = voices; src = new AudioSource[voices]; vol = new float[voices]; startedAt = new float[voices];
            for (int i = 0; i < voices; i++)
            {
                var go = new GameObject("голос " + i); go.transform.SetParent(parent, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 0f; a.outputAudioMixerGroup = group;
                src[i] = a;
            }
        }

        /// <summary>Играет клип; возвращает номер голоса или -1, если все заняты и вытеснять некого (громче новых).</summary>
        public int Play(AudioClip clip, float volume, float pitch = 1f, float pan = 0f) { return Play(clip, volume, pitch, pan, false, default); }

        int Play(AudioClip clip, float volume, float pitch, float pan, bool at, Vector3 pos)
        {
            if (!clip || volume <= 0.001f) return -1;
            int pick = -1; float worst = float.MaxValue;
            for (int i = 0; i < Voices; i++)
            {
                if (!src[i].isPlaying) { pick = i; break; }
                float score = vol[i] * 1000f - (Time.unscaledTime - startedAt[i]);   // тихий и давний — первый на вытеснение
                if (score < worst) { worst = score; pick = i; }
            }
            if (src[pick].isPlaying && vol[pick] > volume * 1.5f) return -1;
            var a = src[pick];
            if (at) { a.transform.position = pos; a.spatialBlend = 1f; a.minDistance = 3f; a.maxDistance = 45f; a.rolloffMode = AudioRolloffMode.Linear; } else a.spatialBlend = 0f;
            a.clip = clip; a.volume = volume; a.pitch = pitch; a.panStereo = pan; a.Play();
            vol[pick] = volume; startedAt[pick] = Time.unscaledTime;
            return pick;
        }

        /// <summary>То же, но звук стоит в точке мира (3D): тише с расстоянием.</summary>
        public int PlayAt(AudioClip clip, Vector3 pos, float volume, float pitch = 1f) { return Play(clip, volume, pitch, 0f, true, pos); }
    }
}
