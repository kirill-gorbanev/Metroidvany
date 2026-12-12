using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Fortress.Rendering
{
    /// <summary>Атмосфера «Горы 01» — один компонент настроек сцены, слоями. У каждого слоя выключатель и три уровня
    /// качества (Выкл = базовый профиль сцены «HDRP Atmosphere» без изменений). Слой не трогает базовый профиль:
    /// он кладёт свои значения в собственный объём с большим приоритетом (создаётся в памяти, в сцену не пишется),
    /// а солнце меняет, помня исходное (Выкл — вернуть как было).
    ///
    /// Цена каждого слоя и уровня (мс CPU/GPU относительно базы) — в design/mountain_01.md, «Атмосфера слоями».
    /// Частицы и ветер — только картинка: без коллайдеров и без влияния на физику героя и предметов.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class MountainAtmosphere : MonoBehaviour
    {
        public enum Level { Off, Low, Medium, High }

        [Header("Слои (Выкл = как было до атмосферы)")]
        [Tooltip("1. Свет и небо: солнце, физическое небо, облака, непрямой свет, тени")]
        public Level lightSky = Level.Off;
        [Tooltip("2. Туман и воздух: высотный туман цвета неба, объёмная дымка")]
        public Level fogAir = Level.Off;
        [Tooltip("3. Постэффекты: тонмаппинг, цветокоррекция, мягкое свечение, виньетка")]
        public Level post = Level.Off;
        [Header("Ссылки (ставит сборщик)")]
        public Light sun;
        public Texture2D cloudMap;

        [System.Serializable]
        struct SunBase
        {
            public bool captured;
            public Quaternion rotation;
            public float intensity, temperature, volumetricDimmer, angularDiameter;
            public bool useTemperature;
            public Color color;
            public int shadowLevel, shadowOverride; public bool shadowUseOverride;
        }
        [SerializeField, HideInInspector] SunBase sunBase;

        Volume vol; VolumeProfile prof;
        bool dirty = true;

        // ------------------------------------------------------------------ жизнь

        void OnEnable()
        {
            if (!sun) foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { sun = l; break; }
            CaptureSun();
            dirty = true;
            Apply();
        }

        void OnDisable()
        {
            RestoreSun();
            Kill(ref vol); if (prof) { DestroyImmediate(prof); prof = null; }
        }

        void OnValidate() { dirty = true; }

        void Update()
        {
            if (dirty) Apply();
        }

        /// <summary>Пересобрать всё по текущим уровням (зовётся само при правке в инспекторе).</summary>
        public void Apply()
        {
            dirty = false;
            EnsureVolume();
            prof.components.ForEach(c => DestroyImmediate(c));
            prof.components.Clear();
            prof.isDirty = true;
            ApplySun();
            ApplyLightSky();
            ApplyFog();
            ApplyPost();
        }

        void EnsureVolume()
        {
            if (!prof) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); prof.name = "Mountain atmosphere (runtime)"; prof.hideFlags = HideFlags.HideAndDontSave; }
            if (!vol)
            {
                var go = new GameObject("_atmosphere volume") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(transform, false);
                vol = go.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 50f;          // поверх базового «HDRP Atmosphere» (0)
            }
            vol.sharedProfile = prof;
        }

        T Add<T>() where T : VolumeComponent => prof.Add<T>(false);
        static void Q(VolumeComponentWithQuality c, Level l) => c.quality.Override(Mathf.Clamp((int)l - 1, 0, 2));

        // ------------------------------------------------------------------ 1. свет и небо

        void CaptureSun()
        {
            if (!sun || sunBase.captured) return;
            var hd = sun.GetComponent<HDAdditionalLightData>();
            sunBase = new SunBase
            {
                captured = true, rotation = sun.transform.rotation, intensity = sun.intensity,
                temperature = sun.colorTemperature, useTemperature = sun.useColorTemperature, color = sun.color,
                volumetricDimmer = hd ? hd.volumetricDimmer : 1f, angularDiameter = hd ? hd.angularDiameter : 0.5f,
                shadowLevel = hd ? hd.shadowResolution.level : 0, shadowUseOverride = hd && hd.shadowResolution.useOverride,
                shadowOverride = hd ? hd.shadowResolution.@override : 512,
            };
        }

        void RestoreSun()
        {
            if (!sun || !sunBase.captured) return;
            sun.transform.rotation = sunBase.rotation; sun.intensity = sunBase.intensity;
            sun.colorTemperature = sunBase.temperature; sun.useColorTemperature = sunBase.useTemperature; sun.color = sunBase.color;
            if (sun.TryGetComponent(out HDAdditionalLightData hd))
            {
                hd.volumetricDimmer = sunBase.volumetricDimmer; hd.angularDiameter = sunBase.angularDiameter;
                hd.SetShadowResolutionLevel(sunBase.shadowLevel); hd.SetShadowResolutionOverride(sunBase.shadowUseOverride);
                if (sunBase.shadowUseOverride) hd.SetShadowResolution(sunBase.shadowOverride);
            }
        }

        void ApplySun()
        {
            if (!sun) return;
            RestoreSun();
            if (lightSky == Level.Off) return;
            // холодный высокогорный день: солнце с юго-запада, невысоко (35°) — свет скользит по южному склону, у камней и
            // уступов длинные тени, рельеф читается; цвет — 6300 K (чуть холоднее полудня внизу), сила как раньше
            sun.transform.rotation = Quaternion.Euler(35f, 35f, 0f);
            sun.useColorTemperature = true; sun.colorTemperature = 6300f; sun.color = Color.white;
            FortRender.SetIntensity(sun, 1.2f);
            if (sun.TryGetComponent(out HDAdditionalLightData hd))
            {
                hd.angularDiameter = 0.53f;
                hd.SetShadowResolutionOverride(true);
                hd.SetShadowResolution(lightSky == Level.Low ? 1024 : 2048);
                if (fogAir == Level.Off) hd.volumetricDimmer = sunBase.volumetricDimmer;
            }
        }

        void ApplyLightSky()
        {
            if (lightSky == Level.Off) return;
            var ve = Add<VisualEnvironment>();
            ve.skyType.Override((int)SkyType.PhysicallyBased);
            ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);

            // тонкий чистый воздух: меньше пыли (аэрозоль) — небо глубже и синее к зениту, у горизонта светлее
            var pbs = Add<PhysicallyBasedSky>();
            pbs.aerosolDensity.Override(pbs.aerosolDensity.value * 0.35f);
            pbs.aerosolTint.Override(new Color(0.86f, 0.9f, 0.95f));
            pbs.airTint.Override(new Color(0.9f, 0.95f, 1f));
            pbs.groundTint.Override(new Color(0.35f, 0.36f, 0.38f));          // внизу снег, а не тёмная земля: отражённый снизу свет светлее
            pbs.horizonTint.Override(new Color(0.92f, 0.96f, 1f));

            var il = Add<IndirectLightingController>();
            il.indirectDiffuseLightingMultiplier.Override(1.25f);          // тени от неба — голубые, не провалы
            il.reflectionLightingMultiplier.Override(1f);

            var sh = Add<HDShadowSettings>();
            sh.cascadeShadowSplitCount.Override(lightSky == Level.Low ? 2 : lightSky == Level.Medium ? 3 : 4);
            sh.maxShadowDistance.Override(lightSky == Level.Low ? 60f : lightSky == Level.Medium ? 110f : 160f);

            var ao = Add<ScreenSpaceAmbientOcclusion>();
            Q(ao, lightSky);
            ao.intensity.Override(1.0f); ao.radius.Override(0.8f); ao.directLightingStrength.Override(0.2f);

            var cs = Add<ContactShadows>();
            cs.enable.Override(lightSky != Level.Low);
            Q(cs, lightSky);
            cs.length.Override(0.15f);

            // облака: Низко — нет, Средне — один слой, Высоко — два слоя с собственным светом и тенью облаков на склонах
            if (lightSky >= Level.Medium && cloudMap)
            {
                ve.cloudType.Override((int)CloudType.CloudLayer);
                var cl = Add<CloudLayer>();
                cl.opacity.Override(0.85f);
                cl.upperHemisphereOnly.Override(true);
                cl.layers.Override(lightSky == Level.High ? CloudMapMode.Double : CloudMapMode.Single);
                SetLayer(cl.layerA, 0.7f, 2400f, lightSky == Level.High, 10f);
                if (lightSky == Level.High)
                {
                    SetLayer(cl.layerB, 0.35f, 4200f, true, 1f);
                    cl.shadowMultiplier.Override(0.6f);
                    cl.shadowSize.Override(260f);
                    cl.layerA.castShadows.Override(true);
                }
            }
        }

        void SetLayer(CloudLayer.CloudMap m, float opacity, float altitude, bool lighting, float rot)
        {
            m.cloudMap.Override(cloudMap);
            m.opacityR.Override(opacity); m.opacityG.Override(opacity * 0.5f);
            m.altitude.Override(altitude);
            m.rotation.Override(rot);
            m.lighting.Override(lighting);
            m.steps.Override(lighting ? 6 : 2);
            m.thickness.Override(0.4f);
            m.tint.Override(new Color(0.96f, 0.97f, 1f));
        }

        // ------------------------------------------------------------------ 2. туман и воздух

        void ApplyFog()
        {
            if (sun && sun.TryGetComponent(out HDAdditionalLightData hd) && sunBase.captured) hd.volumetricDimmer = sunBase.volumetricDimmer;
            if (fogAir == Level.Off) return;
            // воздух — светлая голубоватая дымка, гуще у подножия: глядя с высоты вниз, земля уходит в дымку, у вершины
            // прозрачно. Туман аналитический (почти бесплатный). Объёмный туман HDRP пробовался: в ясный день он даёт
            // тёмную «грозовую» мглу и стоит +2.8 мс (среднее качество) … +6 мс (высокое) — выключен на всех уровнях
            // (у базового профиля он был включён). Уровни — плотность дымки, цена у всех одна.
            var fog = Add<Fog>();
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(false);
            // цвет постоянный, как у неба над горизонтом: «цвет неба» при взгляде с высоты вниз брал тёмную землю под горизонтом
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.color.Override(new Color(0.60f, 0.68f, 0.80f) * FortRender.NitsScale);
            fog.meanFreePath.Override(fogAir == Level.Low ? 150f : fogAir == Level.Medium ? 110f : 80f);
            fog.baseHeight.Override(0f);                                          // старт — y 0, земля вокруг — y −2
            fog.maximumHeight.Override(50f);                                      // выше — воздух прозрачнее
            fog.maxFogDistance.Override(5000f);
        }

        // ------------------------------------------------------------------ 3. постэффекты

        void ApplyPost()
        {
            if (post == Level.Off) return;
            var mb = Add<MotionBlur>(); mb.intensity.Override(0f);                   // наведение руки: без размытия движения
            var dof = Add<DepthOfField>(); dof.focusMode.Override(DepthOfFieldMode.Off);   // и без глубины резкости

            // ACES даёт снегу мягкий «плечевой» уход в белое вместо плоской засветки; чуть выше экспозиция кадра, чтобы
            // снег был белым, а не серым
            var tm = Add<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
            var ca = Add<ColorAdjustments>();
            ca.postExposure.Override(0.35f);
            ca.contrast.Override(8f);
            ca.saturation.Override(-8f);                                            // суровый воздух: цвета приглушены
            var wb = Add<WhiteBalance>(); wb.temperature.Override(-7f); wb.tint.Override(2f);
            var smh = Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.88f, 0.95f, 1.12f, 0f));            // тени — синие
            smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            smh.highlights.Override(new Vector4(1.04f, 1.02f, 0.98f, 0f));         // солнечный снег — чуть тёплый

            var bloom = Add<Bloom>();
            if (post == Level.Low) bloom.intensity.Override(0f);
            else
            {
                Q(bloom, post);
                bloom.threshold.Override(1.1f);
                bloom.intensity.Override(post == Level.High ? 0.14f : 0.1f);
                bloom.scatter.Override(0.6f);
                bloom.tint.Override(new Color(0.92f, 0.96f, 1f));
            }
            var vg = Add<Vignette>();
            vg.intensity.Override(post == Level.Low ? 0f : 0.22f);
            vg.smoothness.Override(0.45f);
            vg.color.Override(new Color(0.02f, 0.03f, 0.05f));
            if (post == Level.High)
            {
                var fg = Add<FilmGrain>();                                          // датчик камеры робота: едва заметное зерно
                fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.12f); fg.response.Override(0.85f);
            }
        }

        // ------------------------------------------------------------------ служебное

        static void Kill<T>(ref T c) where T : Component
        {
            if (c) { if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject); }
            c = null;
        }
    }
}
