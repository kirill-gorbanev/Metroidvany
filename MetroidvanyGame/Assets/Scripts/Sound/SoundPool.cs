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
        public int Play(AudioClip clip, float volume, float pitch = 1f, float pan = 0f)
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
            a.clip = clip; a.volume = volume; a.pitch = pitch; a.panStereo = pan; a.Play();
            vol[pick] = volume; startedAt[pick] = Time.unscaledTime;
            return pick;
        }
    }
}
