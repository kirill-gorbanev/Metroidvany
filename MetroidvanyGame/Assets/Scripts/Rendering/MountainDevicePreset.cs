using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Fortress.Rendering
{
    /// <summary>Пресет устройства «Горы 01» — рядом с <see cref="MountainAtmosphere"/> на объекте «Атмосфера (слои)».
    /// «Обычное» — ничего не трогает: картинку задают слои атмосферы как выставлены. «Слабое устройство» — только картинка,
    /// поведение героя, хват и физика не меняются (коллайдер террейна берёт полную карту высот, pixel error — только отрисовка):
    ///  • все слои атмосферы на «Низко» (2 каскада тени на 60 м, тень солнца 1024, без облаков, мягкое свечение и виньетка выкл.,
    ///    снег 2000 хлопьев, позёмка 50/с); при возврате на «Обычное» — уровни, которые были;
    ///  • у камеры выключены экранные эффекты: SSAO, SSR, контактные тени, объёмный свет, подповерхностное рассеяние, просвет, искажения;
    ///  • полноэкранная «грязь в стыках» (Custom Pass «Crease Grime») выключена;
    ///  • террейн рисуется грубее вдали (pixel error 2 → 8: треугольников в кадре в 4–6 раз меньше);
    ///  • текстуры на мип ниже (половина стороны): память текстур −120 МБ, при 720p на глаз не отличить;
    ///  • в сборке — разрешение рендера renderScale от экрана (в редакторе не действует: окно Game задаёт размер само).
    /// Работает в Play (в редакторе вне Play не пишет в сцену). Цена — design/mountain_01.md, «Оптимизация под слабое устройство».</summary>
    [DisallowMultipleComponent]
    public class MountainDevicePreset : MonoBehaviour
    {
        public enum Device { Normal, Weak }

        [Tooltip("Обычное — как выставлены слои атмосферы; Слабое устройство — пресет для встроенной графики")]
        public Device device = Device.Normal;
        [Tooltip("Слабое устройство, только сборка: доля разрешения экрана, в котором рисуется кадр")]
        [Range(0.5f, 1f)] public float renderScale = 0.67f;
        [Tooltip("Слабое устройство: pixel error террейна (было 2)")]
        [Range(1f, 16f)] public float terrainPixelError = 8f;
        [Tooltip("Слабое устройство: на сколько мипов уменьшить все текстуры (0 — как есть, 1 — половина стороны)")]
        [Range(0, 3)] public int textureMipLimit = 1;

        static readonly FrameSettingsField[] OffFields =
        {
            FrameSettingsField.SSAO, FrameSettingsField.SSR, FrameSettingsField.ContactShadows, FrameSettingsField.Volumetrics,
            FrameSettingsField.SubsurfaceScattering, FrameSettingsField.Transmission, FrameSettingsField.Distortion,
        };

        Device applied = Device.Normal;
        MountainAtmosphere atmo;
        MountainAtmosphere.Level[] atmoWas;
        Terrain terrain; float terrainWas;
        readonly List<CustomPassVolume> passesOff = new List<CustomPassVolume>();
        HDAdditionalCameraData camHd; bool camCustomWas; FrameSettingsOverrideMask camMaskWas; FrameSettings camFsWas;
        Vector2Int screenWas; int mipWas;

        /// <summary>Пресет в сцене (для пункта «Графика» в паузе).</summary>
        public static MountainDevicePreset Live { get; private set; }
        const string PrefKey = "Mountain01.Device";

        // в сборке выбор игрока из PlayerPrefs, по умолчанию «Слабое устройство» (демо на itch.io: железо неизвестно);
        // в редакторе — как выставлено в сцене. Аргумент «-device Normal|Weak» — для замеров сборки.
        void Awake()
        {
            Live = this;
            if (Application.isEditor) return;
            device = (Device)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)Device.Weak), 0, 1);
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-device" && System.Enum.TryParse(a[i + 1], out Device d)) device = d;
            if (System.Array.IndexOf(a, "-perfLog") >= 0) StartCoroutine(PerfLog(System.Array.IndexOf(a, "-perfQuit") >= 0));
        }

        /// <summary>Выбор игрока: применяется в следующем кадре и запоминается.</summary>
        public void Select(Device d) { device = d; PlayerPrefs.SetInt(PrefKey, (int)d); PlayerPrefs.Save(); }

        // Замер сборки (только с «-perfLog»): первый кадр, затем по 600 кадров в текущем пресете и в другом, без vsync; строки «[Perf]» в Player.log.
        System.Collections.IEnumerator PerfLog(bool quit)
        {
            yield return null;
            Debug.Log($"[Perf] первый кадр через {Time.realtimeSinceStartup:F1} с после запуска, экран {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}");
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(8f);
            var first = device;
            foreach (var d in new[] { first, first == Device.Weak ? Device.Normal : Device.Weak })
            {
                device = d;
                yield return new WaitForSecondsRealtime(4f);
                var ms = new List<float>(600);
                while (ms.Count < 600) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000f); }
                ms.Sort(); float sum = 0f; foreach (var m in ms) sum += m;
                Debug.Log($"[Perf] {d}: кадр средний {sum / ms.Count:F2} мс ({1000f * ms.Count / sum:F0} к/с), медиана {ms[300]:F2}, p95 {ms[570]:F2}, макс {ms[599]:F2}; экран {Screen.width}x{Screen.height}");
            }
            device = first;
            if (quit) { yield return new WaitForSecondsRealtime(1f); Application.Quit(); }
        }

        void OnDisable() { if (applied == Device.Weak) Restore(); }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (device != applied) { if (device == Device.Weak) ApplyWeak(); else Restore(); }
            // камеру героя могут пересоздать — пресет догоняет новую
            if (applied == Device.Weak) { var c = Camera.main; var hd = c ? c.GetComponent<HDAdditionalCameraData>() : null; if (hd != camHd) { RestoreCamera(); ApplyCamera(hd); } }
        }

        void ApplyWeak()
        {
            applied = Device.Weak;
            atmo = GetComponent<MountainAtmosphere>(); if (!atmo) atmo = FindAnyObjectByType<MountainAtmosphere>();
            if (atmo)
            {
                atmoWas = new[] { atmo.lightSky, atmo.fogAir, atmo.post, atmo.snow, atmo.wind, atmo.heightLight, atmo.heroLight, atmo.cloudsBelow, atmo.frost, atmo.borderMist };
                atmo.lightSky = Low(atmo.lightSky); atmo.fogAir = Low(atmo.fogAir); atmo.post = Low(atmo.post);
                atmo.snow = Low(atmo.snow); atmo.wind = Low(atmo.wind);
                atmo.heightLight = Low(atmo.heightLight);   // слой 6: на Низко — только температура и сила солнца (сессия атмосферы: цена в шуме)
                atmo.heroLight = Low(atmo.heroLight);       // слой 7: свет робота 7 м (без теней на всех уровнях)
                atmo.cloudsBelow = Low(atmo.cloudsBelow);   // слой 8: 90 клубов вместо 260
                atmo.frost = Low(atmo.frost);               // слой 9: иней без искажения (цена прохода та же, ≈0.05–0.1 мс; Off сэкономил бы её)
                atmo.borderMist = Low(atmo.borderMist);     // слой 10: мгла на границах, 60 клубов вместо 160
                atmo.Apply();
            }
            terrain = Terrain.activeTerrain;
            if (terrain) { terrainWas = terrain.heightmapPixelError; terrain.heightmapPixelError = Mathf.Max(terrainWas, terrainPixelError); }
            mipWas = QualitySettings.globalTextureMipmapLimit;
            QualitySettings.globalTextureMipmapLimit = Mathf.Max(mipWas, textureMipLimit);
            passesOff.Clear();
            foreach (var v in FindObjectsByType<CustomPassVolume>(FindObjectsInactive.Exclude)) if (v.enabled) { v.enabled = false; passesOff.Add(v); }
            var c = Camera.main; ApplyCamera(c ? c.GetComponent<HDAdditionalCameraData>() : null);
            if (!Application.isEditor)
            {
                screenWas = new Vector2Int(Screen.width, Screen.height);
                var r = Screen.currentResolution;
                Screen.SetResolution(Mathf.RoundToInt(r.width * renderScale), Mathf.RoundToInt(r.height * renderScale), Screen.fullScreenMode);
            }
        }

        // выключенный слой остаётся выключенным: «Низко» только понижает
        static MountainAtmosphere.Level Low(MountainAtmosphere.Level l) => l == MountainAtmosphere.Level.Off ? l : MountainAtmosphere.Level.Low;

        void ApplyCamera(HDAdditionalCameraData hd)
        {
            camHd = hd; if (!hd) return;
            camCustomWas = hd.customRenderingSettings; camMaskWas = hd.renderingPathCustomFrameSettingsOverrideMask; camFsWas = hd.renderingPathCustomFrameSettings;
            hd.customRenderingSettings = true;
            foreach (var f in OffFields) { hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; hd.renderingPathCustomFrameSettings.SetEnabled(f, false); }
        }

        void RestoreCamera()
        {
            if (camHd) { camHd.customRenderingSettings = camCustomWas; camHd.renderingPathCustomFrameSettingsOverrideMask = camMaskWas; camHd.renderingPathCustomFrameSettings = camFsWas; }
            camHd = null;
        }

        void Restore()
        {
            applied = Device.Normal;
            if (atmo && atmoWas != null)
            {
                atmo.lightSky = atmoWas[0]; atmo.fogAir = atmoWas[1]; atmo.post = atmoWas[2]; atmo.snow = atmoWas[3]; atmo.wind = atmoWas[4]; atmo.heightLight = atmoWas[5];
                atmo.heroLight = atmoWas[6]; atmo.cloudsBelow = atmoWas[7]; atmo.frost = atmoWas[8]; atmo.borderMist = atmoWas[9];
                atmo.Apply();
            }
            if (terrain) terrain.heightmapPixelError = terrainWas;
            QualitySettings.globalTextureMipmapLimit = mipWas;
            foreach (var v in passesOff) if (v) v.enabled = true;
            passesOff.Clear();
            RestoreCamera();
            if (!Application.isEditor && screenWas.x > 0) Screen.SetResolution(screenWas.x, screenWas.y, Screen.fullScreenMode);
        }
    }
}
