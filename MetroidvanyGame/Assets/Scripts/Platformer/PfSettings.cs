using System.Collections;
using System.Collections.Generic;
using Fortress.Rendering;
using Fortress.Sound;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>НАСТРОЙКИ ИГРОКА «Горы 01» (автор 16.12: «ограничение по фпс… бенчмарк… авто выбор — если комп слабый, автоматом 30 фпс и low графику,
    /// на мощный можно и повыше… в настройки не только управление, но и графику и оптимизацию, включая облака, партиклы… настройки музыки и звуков»).
    /// Хранит выбор в PlayerPrefs и применяет: ограничение кадров, качество (пресет устройства), облака и мгла, снег и позёмка, три громкости.
    /// ЗАМЕР: при первом запуске сборки (и по кнопке «Подобрать автоматически») — кадр на низком качестве, а если запас есть, то и на обычном;
    /// медленно → низкое и 30 к/с, средне → низкое и 60, запас на обычном → обычное и 60 (большой запас → 120). Итог — в Player.log.
    /// Вкладки — в паузе (PfPause). Добавляется кодом из PfBodyShop.Awake.</summary>
    public class PfSettings : MonoBehaviour
    {
        public static readonly int[] FpsChoices = { 30, 60, 120, 0 };       // 0 — без ограничения
        public static int FpsCap { get; private set; } = 60;
        public static bool Clouds { get; private set; } = true;
        public static bool Particles { get; private set; } = true;
        public static bool BenchRunning { get; private set; }
        /// <summary>Итог последнего замера: fps на низком, на обычном (0 — не мерили), что выбрано.</summary>
        public static float BenchLow { get; private set; }
        public static float BenchNormal { get; private set; }
        public static bool BenchDone { get; private set; }
        public static PfSettings Live { get; private set; }

        const string KFps = "Mountain01.FpsCap", KClouds = "Mountain01.Clouds", KParticles = "Mountain01.Particles", KBench = "Mountain01.BenchDone",
                     KMusic = "Mountain01.Music", KAmb = "Mountain01.Ambience", KSfx = "Mountain01.Sfx";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { BenchRunning = false; Live = null; }

        static bool Arg(string key) { foreach (var a in System.Environment.GetCommandLineArgs()) if (a == key || a.StartsWith(key + ":")) return true; return false; }

        void Awake()
        {
            Live = this;
            FpsCap = PlayerPrefs.GetInt(KFps, 60); Clouds = PlayerPrefs.GetInt(KClouds, 1) != 0; Particles = PlayerPrefs.GetInt(KParticles, 1) != 0;
            MountainSound.MusicLevel = PlayerPrefs.GetFloat(KMusic, 1f); MountainSound.AmbienceLevel = PlayerPrefs.GetFloat(KAmb, 1f); MountainSound.SfxLevel = PlayerPrefs.GetFloat(KSfx, 1f);
            BenchDone = PlayerPrefs.GetInt(KBench, 0) != 0;
            Apply();
            Debug.Log($"[Настройки] ограничение кадров {(FpsCap > 0 ? FpsCap.ToString() : "нет")}, облака {(Clouds ? "вкл" : "выкл")}, снег {(Particles ? "вкл" : "выкл")}, громкость музыка/окружение/эффекты {MountainSound.MusicLevel:F2}/{MountainSound.AmbienceLevel:F2}/{MountainSound.SfxLevel:F2}, язык {PfText.Codes[PfText.Lang]}, замер {(BenchDone ? "уже был" : "ещё не был")}");
        }

        IEnumerator Start()
        {
            // сам замер — только в сборке, один раз, и не в проверочных запусках (там свои числа)
            if (BenchDone || Application.isEditor || Arg("-device") || Arg("-perfLog") || Arg("-startAtShop") || Arg("-startFall") || Arg("-shellTour") || Arg("-shot") || Arg("-noBench")) yield break;
            while (!PfOpening.Ready) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Bench();
        }

        static void Apply()
        {
            QualitySettings.vSyncCount = 0;                                  // иначе targetFrameRate не действует
            Application.targetFrameRate = FpsCap > 0 ? FpsCap : -1;
            MountainDevicePreset.Clouds = Clouds; MountainDevicePreset.Particles = Particles;
        }

        public static void SetFps(int cap) { FpsCap = cap; PlayerPrefs.SetInt(KFps, cap); PlayerPrefs.Save(); Apply(); }
        public static void SetClouds(bool on) { Clouds = on; PlayerPrefs.SetInt(KClouds, on ? 1 : 0); PlayerPrefs.Save(); Apply(); }
        public static void SetParticles(bool on) { Particles = on; PlayerPrefs.SetInt(KParticles, on ? 1 : 0); PlayerPrefs.Save(); Apply(); }
        public static void SetVolumes(float music, float ambience, float sfx)
        {
            MountainSound.MusicLevel = music; MountainSound.AmbienceLevel = ambience; MountainSound.SfxLevel = sfx;
            PlayerPrefs.SetFloat(KMusic, music); PlayerPrefs.SetFloat(KAmb, ambience); PlayerPrefs.SetFloat(KSfx, sfx);
        }
        public static void SaveVolumes() { PlayerPrefs.Save(); }

        public void RunBench() { if (!BenchRunning) StartCoroutine(Bench()); }

        /// <summary>Замер: без ограничения кадров, низкое качество, потом (если запас есть) обычное. Считается медиана времени кадра.</summary>
        IEnumerator Bench()
        {
            var dev = MountainDevicePreset.Live; if (!dev) { Debug.LogError("[Настройки] САМОПРОВЕРКА: нет пресета устройства — замер невозможен"); yield break; }
            BenchRunning = true; BenchNormal = 0f;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            dev.Select(MountainDevicePreset.Device.Weak);
            yield return Measure(1.5f, v => BenchLow = v);
            var pick = MountainDevicePreset.Device.Weak; int cap = BenchLow < 45f ? 30 : 60;
            if (BenchLow >= 80f)
            {
                dev.Select(MountainDevicePreset.Device.Normal);
                yield return Measure(2.5f, v => BenchNormal = v);
                if (BenchNormal >= 55f) { pick = MountainDevicePreset.Device.Normal; cap = BenchNormal >= 125f ? 120 : 60; }
            }
            dev.Select(pick); SetFps(cap);
            BenchDone = true; PlayerPrefs.SetInt(KBench, 1); PlayerPrefs.Save();
            BenchRunning = false;
            Debug.Log($"[Настройки] замер: низкое {BenchLow:F0} к/с" + (BenchNormal > 0f ? $", обычное {BenchNormal:F0} к/с" : ", обычное не мерилось") + $" → качество {(pick == MountainDevicePreset.Device.Weak ? "низкое" : "обычное")}, ограничение {cap} к/с; {SystemInfo.graphicsDeviceName}, экран {Screen.width}x{Screen.height}");
        }

        IEnumerator Measure(float settle, System.Action<float> result)
        {
            yield return new WaitForSecondsRealtime(settle);
            var ms = new List<float>(160); float t = 0f;
            while (ms.Count < 150 && t < 6f) { yield return null; float dt = Time.unscaledDeltaTime; ms.Add(dt); t += dt; }
            ms.Sort(); result(1f / Mathf.Max(ms[ms.Count / 2], 1e-4f));
        }

        /// <summary>Строка итога замера для экрана настроек.</summary>
        public static string BenchText()
        {
            if (BenchRunning) return PfText.T("Идёт замер…");
            if (!BenchDone || BenchLow <= 0f) return "";
            var dev = MountainDevicePreset.Live; bool weak = !dev || dev.device == MountainDevicePreset.Device.Weak;
            return PfText.T("Подобрано: ") + PfText.T("качество ") + PfText.T(weak ? "низкое" : "обычное") + ", " + (FpsCap > 0 ? FpsCap + PfText.T(" к/с") : PfText.T("Без ограничения"))
                 + "  (" + Mathf.RoundToInt(BenchLow) + (BenchNormal > 0f ? " / " + Mathf.RoundToInt(BenchNormal) : "") + PfText.T(" к/с") + ")";
        }
    }
}
