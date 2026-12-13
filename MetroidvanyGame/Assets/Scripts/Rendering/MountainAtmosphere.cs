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
        [Tooltip("4. Снегопад у камеры, гуще с высотой")]
        public Level snow = Level.Off;
        [Tooltip("5. Ветер: порывы в снегу, позёмка у земли, облака")]
        public Level wind = Level.Off;
        [Tooltip("6. Свет по высоте: у подножия мягче, теплее, дымка гуще; к вершине — холоднее и ярче, воздух прозрачнее, цвета насыщеннее. Низко — солнце, Средне — + дымка, Высоко — + цвет кадра")]
        public Level heightLight = Level.Off;
        [Tooltip("7. Свет робота: свой фонарь над корпусом — подсвечивает ближний снег и камни, хват читается и в тени. Низко 7 м, Средне 10 м, Высоко 12 м; без теней")]
        public Level heroLight = Level.Off;
        [Tooltip("8. Облака ниже вершины: пояс клубов вокруг горы — снизу висят над склоном, с вершины лежат морем, при подъёме проходишь сквозь дымку. Низко 70 клубов, Средне 140, Высоко 220")]
        public Level cloudsBelow = Level.Off;
        [Tooltip("9. Иней на камере: нарастает от краёв кадра с высотой и ветром — холод виден без шкал; центр с роботом и рукой всегда чистый. Низко — без искажения, Средне — лёгкое, Высоко — заметное искажение сквозь лёд")]
        public Level frost = Level.Off;
        [Tooltip("Иней: доля у подножия и у вершины (0–1), прибавка от сильного ветра")]
        public Vector3 frostAmount = new Vector3(0.06f, 0.42f, 0.06f);
        [Tooltip("10. Мгла на границах: стена тумана по краю мира, куда маршрут не ведёт, — вместо видимой пустоты и обреза земли. Низко 60 клубов, Средне 110, Высоко 160")]
        public Level borderMist = Level.Off;
        [Tooltip("Мгла на границах: отступ внутрь от края мира (м), высота стены над землёй (м)")]
        public Vector2 borderMistInset = new Vector2(10f, 28f);
        [Tooltip("Мгла на границах: высота камеры, где начинает таять и где пропадает совсем (м)")]
        public Vector2 borderMistFadeHeights = new Vector2(35f, 70f);
        [Tooltip("Пояс облаков, м над нулём сцены (низ, верх)")]
        public Vector2 cloudBand = new Vector2(36f, 56f);

        [Header("Свет по высоте")]
        [Tooltip("Высоты камеры (м, мир): подножие и вершина — между ними свет меняется плавно")]
        public Vector2 lightHeights = new Vector2(0f, 100f);

        [Header("Ветер — один на сцену (снег, позёмка, облака)")]
        [Tooltip("Откуда дует, градусы по компасу: 0 — с севера (от вершины), 90 — с востока")]
        [Range(0f, 360f)] public float windFrom = 300f;
        [Tooltip("Средняя скорость, м/с")]
        [Range(0f, 20f)] public float windSpeed = 6f;
        [Tooltip("Порывистость: 0 — ровный, 1 — порывы до двух средних")]
        [Range(0f, 1f)] public float gustiness = 0.6f;

        [Header("Снегопад")]
        [Tooltip("Высоты (м, мир), между которыми плотность растёт от «внизу» до «наверху»")]
        public Vector2 snowHeights = new Vector2(0f, 100f);
        [Range(0f, 2f)] public float snowDensityLow = 0.6f;
        [Range(0f, 2f)] public float snowDensityHigh = 1.4f;

        [Header("Ссылки (ставит сборщик)")]
        public Light sun;
        public Texture2D cloudMap;
        public Material flakeMaterial;
        public Material driftMaterial;
        public Material cloudPuffMaterial;
        public Material frostMaterial;

        /// <summary>Текущий ветер в мире (м/с, с порывом) — для всех, кто от него зависит.</summary>
        public static Vector3 Wind { get; private set; }
        /// <summary>0..1 — сила порыва сейчас.</summary>
        public static float Gust { get; private set; }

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
        ParticleSystem flakes, drift, puffs, mist;
        bool dirty = true;
        // свет по высоте: значения слоёв 1–3 до сдвига по высоте и сглаженная высота камеры (0 — подножие, 1 — вершина)
        float hlSunIntensity, hlSunTemp, hlFogPath, hlExposure, hlContrast, hlSaturation; Color hlFogColor; float hlT = -1f; Vector3 hlCamPrev;
        Fog hlFog; ColorAdjustments hlCa;
        Light heroLamp;
        CustomPassVolume frostVol; Material frostMat; float frostT = -1f; Vector3 frostCamPrev;
        static readonly int WindId = Shader.PropertyToID("_FortWind");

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
            KillPs(ref flakes); KillPs(ref drift); Kill(ref heroLamp); KillPs(ref puffs); KillPs(ref mist); KillFrost();
            Wind = Vector3.zero; Gust = 0f; Shader.SetGlobalVector(WindId, Vector4.zero);
        }

        void OnValidate() { dirty = true; }

        void Update()
        {
            if (dirty) Apply();
            UpdateWind();
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            var cam = Camera.main;
            if (!cam) return;
            UpdateSnow(cam);
            UpdateDrift(cam);
            UpdateHeightLight(cam);
            UpdateHeroLight(cam);
            UpdateClouds();
            UpdateMist(cam);
            UpdateFrost(cam);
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
            ApplyHeightLight();
            if (Application.isPlaying) ApplyHeroLight();
            if (Application.isPlaying) { ApplySnow(); ApplyDrift(); ApplyClouds(); ApplyMist(); ApplyFrost(); }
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

        // ------------------------------------------------------------------ 5. ветер (общий)

        // ------------------------------------------------------------------ 6. свет по высоте

        void ApplyHeightLight()
        {
            hlT = -1f; hlFog = null; hlCa = null;
            if (heightLight == Level.Off || !sun) return;
            // запомнить то, что поставили слои 1–3, — по высоте только сдвигаем от этих значений
            hlSunIntensity = sun.intensity; hlSunTemp = sun.useColorTemperature ? sun.colorTemperature : 6300f;
            if (heightLight >= Level.Medium && prof.TryGet(out hlFog))
            { hlFogPath = hlFog.meanFreePath.value; hlFogColor = hlFog.color.value; }
            if (heightLight == Level.High)
            {
                if (!prof.TryGet(out hlCa)) hlCa = Add<ColorAdjustments>();
                hlExposure = hlCa.postExposure.overrideState ? hlCa.postExposure.value : 0f;
                hlContrast = hlCa.contrast.overrideState ? hlCa.contrast.value : 0f;
                hlSaturation = hlCa.saturation.overrideState ? hlCa.saturation.value : 0f;
            }
        }

        void UpdateHeightLight(Camera cam)
        {
            if (heightLight == Level.Off || !sun) return;
            Vector3 p = cam.transform.position;
            float target = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lightHeights.x, lightHeights.y, p.y));
            // плавно (≈1.5 с) — свет не прыгает от рывков камеры; скачок камеры (R, телепорт) — сразу
            bool jump = hlT < 0f || (p - hlCamPrev).sqrMagnitude > 100f;
            hlT = jump ? target : Mathf.Lerp(hlT, target, 1f - Mathf.Exp(-Time.deltaTime / 1.5f));
            hlCamPrev = p;
            float t = hlT;
            // солнце: внизу 5600 K и слабее (воздух толще), наверху 7200 K и на 15 % сильнее
            sun.useColorTemperature = true;
            sun.colorTemperature = Mathf.Lerp(hlSunTemp - 700f, hlSunTemp + 900f, t);
            sun.intensity = hlSunIntensity * Mathf.Lerp(0.88f, 1.15f, t);
            if (hlFog)
            {   // дымка: у подножия плотнее и серее, наверху прозрачная и синяя
                hlFog.meanFreePath.Override(hlFogPath * Mathf.Lerp(0.7f, 1.8f, t));
                Color warm = new Color(0.68f, 0.70f, 0.76f), cold = new Color(0.52f, 0.64f, 0.86f);
                float k = hlFogColor.maxColorComponent > 0f ? hlFogColor.maxColorComponent / 0.80f : FortRender.NitsScale;
                hlFog.color.Override(Color.Lerp(warm, cold, t) * k);
            }
            if (hlCa)
            {   // цвет кадра: внизу мягче и приглушённее, наверху контрастнее, насыщеннее, чуть светлее
                hlCa.postExposure.Override(hlExposure + Mathf.Lerp(-0.1f, 0.15f, t));
                hlCa.contrast.Override(hlContrast + Mathf.Lerp(-3f, 10f, t));
                hlCa.saturation.Override(hlSaturation + Mathf.Lerp(-6f, 12f, t));
            }
        }

        // ------------------------------------------------------------------ 7. свет робота

        void ApplyHeroLight()
        {
            if (heroLight == Level.Off) { Kill(ref heroLamp); return; }
            if (!heroLamp)
            {   // отдельный объект, не ребёнок героя: свет только идёт следом, контроллер и физику героя не трогает
                var go = new GameObject("_hero lamp") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                heroLamp = go.AddComponent<Light>(); heroLamp.type = LightType.Point;
                go.AddComponent<HDAdditionalLightData>();
            }
            heroLamp.useColorTemperature = true; heroLamp.colorTemperature = 5200f; heroLamp.color = Color.white;   // тёплый фонарь против синей тени
            heroLamp.range = heroLight == Level.Low ? 7f : heroLight == Level.Medium ? 10f : 12f;
            heroLamp.lightUnit = UnityEngine.Rendering.LightUnit.Candela;
            heroLamp.intensity = HeroLampCandela;
            heroLamp.shadows = LightShadows.None;   // без теней на всех уровнях: тени от фонаря над корпусом ложились вторым кругом у робота и флажков (видео 13.12)
            if (heroLamp.TryGetComponent(out HDAdditionalLightData hd))
            {
                heroLamp.shapeRadius = 0.15f;                                                // мягкий край бликов
                hd.affectsVolumetric = false;
            }
        }
        [Tooltip("Сила фонаря робота, кд (днём — лёгкая подсветка у робота, в тени — тёплое пятно света)")]
        public float HeroLampCandela = 1500f;

        /// <summary>Для замеров: фонарь светит от этой точки вместо героя (кадр склона с камнями без переноса героя).</summary>
        public static Vector3? LampAnchorOverride;

        void UpdateHeroLight(Camera cam)
        {
            if (!heroLamp) return;
            var hero = Fortress.Hero.Arm2.Arm2Hero.Live;
            if (!hero || !hero.body || !hero.body.Rb) { heroLamp.enabled = false; return; }
            heroLamp.enabled = true;
            // над корпусом и чуть к камере: светит на то, что игрок видит вокруг робота, не слепит из-за корпуса
            Vector3 p = LampAnchorOverride ?? hero.body.Rb.worldCenterOfMass, toCam = cam.transform.position - p; toCam.y = 0f;
            heroLamp.transform.position = p + Vector3.up * 0.9f + toCam.normalized * 0.4f;
        }

        void UpdateWind()
        {
            float t = Application.isPlaying ? Time.time : (float)Time.realtimeSinceStartupAsDouble;
            Vector3 dir = Quaternion.Euler(0f, windFrom + 180f, 0f) * Vector3.forward;   // куда дует
            float gust = 0f, speed = 0f;
            if (wind != Level.Off)
            {
                // порыв: медленный шум (раз в 4–8 с) с резким нарастанием, поверх — мелкая дрожь
                float n = Mathf.PerlinNoise(t * 0.18f, 0.37f);
                gust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.8f, n)) * gustiness;
                float jitter = (Mathf.PerlinNoise(t * 1.3f, 5.1f) - 0.5f) * 0.3f;
                speed = windSpeed * (1f - 0.35f * gustiness + gust + jitter * gustiness);
                float swing = (Mathf.PerlinNoise(t * 0.07f, 9.3f) - 0.5f) * 30f * gustiness;   // направление гуляет ±15°
                dir = Quaternion.Euler(0f, swing, 0f) * dir;
            }
            Wind = dir * Mathf.Max(0f, speed); Gust = gust;
            Shader.SetGlobalVector(WindId, new Vector4(Wind.x, Wind.z, Wind.magnitude, gust));
            if (prof && prof.TryGet(out VisualEnvironment ve))
            {
                // облака плывут по тому же ветру (у облаков он сильнее — наверху)
                ve.windOrientation.Override(Mathf.Repeat(windFrom + 90f, 360f));
                ve.windSpeed.Override(wind == Level.Off ? 0f : windSpeed * 3.6f * 2f);
            }
        }

        // ------------------------------------------------------------------ 4. снегопад

        float SnowRadius => snow == Level.Low ? 7f : snow == Level.Medium ? 8f : 9f;
        int SnowMax => snow == Level.Low ? 2000 : snow == Level.Medium ? 4500 : 8000;

        void ApplySnow()
        {
            if (snow == Level.Off || !flakeMaterial) { KillPs(ref flakes); return; }
            if (!flakes) flakes = NewPs("_snowfall", flakeMaterial);
            var main = flakes.main;
            main.loop = true; main.playOnAwake = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);           // хлопья 3–8 см: на 1080p видны с 10 м
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.maxParticles = SnowMax;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var sh = flakes.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(SnowRadius * 2f, 8f, SnowRadius * 2f); sh.position = new Vector3(0f, 3f, 0f);
            var vel = flakes.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // все три оси — «две константы»: Unity требует один режим кривых
            vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.7f);
            var noise = flakes.noise; noise.enabled = snow != Level.Low;               // кружение хлопьев
            noise.strength = 0.35f; noise.frequency = 0.35f; noise.scrollSpeed = 0.3f; noise.quality = snow == Level.High ? ParticleSystemNoiseQuality.Medium : ParticleSystemNoiseQuality.Low;
            var col = flakes.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Fade(0.12f, 0.88f));
            var r = flakes.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard; r.maxParticleSize = 0.025f;    // у самой камеры хлопья не раздуваются (и гаснут в шейдере)
            if (!flakes.isPlaying) flakes.Play();
        }

        void UpdateSnow(Camera cam)
        {
            if (!flakes) return;
            // скачок камеры (возврат к флажку по R, телепорт) — снег сразу заполняет объём вокруг нового места
            bool jump = (cam.transform.position - flakes.transform.position).sqrMagnitude > SnowRadius * SnowRadius;
            flakes.transform.position = cam.transform.position;
            if (jump) { flakes.Simulate(7f, true, true); flakes.Play(); }
            float h = Mathf.InverseLerp(snowHeights.x, snowHeights.y, cam.transform.position.y);
            var em = flakes.emission;
            em.rateOverTime = SnowMax / 7.5f * Mathf.Lerp(snowDensityLow, snowDensityHigh, h) / Mathf.Max(snowDensityLow, snowDensityHigh);
            var vel = flakes.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(Wind.x * 0.8f, Wind.x); vel.z = new ParticleSystem.MinMaxCurve(Wind.z * 0.8f, Wind.z);                           // хлопья сносит почти со скоростью ветра
            // при сильном ветре облако спавна сдвигается навстречу ветру, чтобы у камеры снег не кончался
            var sh = flakes.shape; sh.position = new Vector3(-Wind.x * 2.5f, 3f, -Wind.z * 2.5f);
        }

        // ------------------------------------------------------------------ 5. позёмка

        int DriftRate => wind == Level.Low ? 50 : wind == Level.Medium ? 140 : 280;
        float driftAcc;

        void ApplyDrift()
        {
            if (wind == Level.Off || snow == Level.Off || !driftMaterial) { KillPs(ref drift); return; }
            if (!drift) drift = NewPs("_ground drift", driftMaterial);
            var main = drift.main;
            main.loop = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);           // тонкие крупинки: растягивает их скорость, а не размер
            main.startColor = new Color(1f, 1f, 1f, 0.6f);
            main.maxParticles = DriftRate * 2;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var em = drift.emission; em.enabled = false;                              // выпуск — из кода, у самой земли
            var sh = drift.shape; sh.enabled = false;
            var col = drift.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Fade(0.25f, 0.6f));
            var noise = drift.noise; noise.enabled = wind == Level.High; noise.strength = 0.25f; noise.frequency = 0.8f;
            var r = drift.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1f; r.maxParticleSize = 0.01f;   // штрих 2–5 см толщиной, не пятно
            if (!drift.isPlaying) drift.Play();
        }

        void UpdateDrift(Camera cam)
        {
            if (!drift) return;
            var terrain = Terrain.activeTerrain;
            float w = Wind.magnitude;
            if (!terrain || w < 1.5f) return;
            // позёмку поднимает только ветер: чем сильнее порыв, тем больше
            driftAcc += DriftRate * Mathf.Clamp01((w - 1.5f) / 8f) * (0.8f + Gust) * Time.deltaTime;
            int n = (int)driftAcc; driftAcc -= n;
            var ep = new ParticleSystem.EmitParams();
            Vector3 c = cam.transform.position, tp = terrain.transform.position;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Random.insideUnitCircle * 14f;
                var p = new Vector3(c.x + d.x - Wind.x * 0.6f, 0f, c.z + d.y - Wind.z * 0.6f);
                p.y = terrain.SampleHeight(p) + tp.y + Random.Range(0.02f, 0.25f);
                ep.position = p;
                ep.velocity = Wind * Random.Range(1.0f, 1.5f) + Vector3.up * Random.Range(0.05f, 0.5f);
                drift.Emit(ep, 1);
            }
        }

        // ------------------------------------------------------------------ 8. облака ниже вершины

        int PuffCount => cloudsBelow == Level.Low ? 90 : cloudsBelow == Level.Medium ? 170 : 260;
        Vector3 cloudCenter;

        void ApplyClouds()
        {
            if (cloudsBelow == Level.Off || !cloudPuffMaterial) { KillPs(ref puffs); return; }
            bool fresh = !puffs;
            if (!puffs) puffs = NewPs("_clouds below", cloudPuffMaterial);
            var main = puffs.main;
            main.loop = true; main.playOnAwake = true;
            main.startSpeed = 0f;
            main.maxParticles = PuffCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var em = puffs.emission; em.enabled = false;                              // выпуск — из кода, по поясу вокруг горы
            var sh = puffs.shape; sh.enabled = false;
            var col = puffs.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Fade(0.15f, 0.82f));
            var rot = puffs.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);   // клубы медленно клубятся
            var r = puffs.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard; r.sortMode = ParticleSystemSortMode.Distance;
            r.maxParticleSize = 4f; r.minParticleSize = 0f;
            r.flip = new Vector3(0.5f, 0f, 0f);                                        // половина клубов зеркальна — меньше повторов
            // центр пояса — вершина горы
            var t = Terrain.activeTerrain;
            if (t)
            {
                var td = t.terrainData; Vector3 tp = t.transform.position; float best = -1e9f;
                for (int i = 0; i < 32; i++) for (int j = 0; j < 32; j++)
                {
                    var q = tp + new Vector3(td.size.x * i / 31f, 0f, td.size.z * j / 31f);
                    float h = t.SampleHeight(q); if (h > best) { best = h; cloudCenter = q; }
                }
            }
            if (!puffs.isPlaying) puffs.Play();
            if (fresh) EmitPuffs(PuffCount, true);
        }

        void UpdateClouds()
        {
            if (!puffs) return;
            int need = PuffCount - puffs.particleCount;
            if (need > 0) EmitPuffs(Mathf.Min(need, 4), false);
        }

        void EmitPuffs(int n, bool prewarm)
        {
            var t = Terrain.activeTerrain; float ty = t ? t.transform.position.y : 0f;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                Vector3 p = default; bool ok = false; float rad = 0f;
                for (int k = 0; k < 16 && !ok; k++)
                {
                    // треть — пояс у склона (15–70 м от вершины, высота пояса): сквозь него идёшь при подъёме;
                    // остальное — море облаков дальше (55–220 м, ниже пояса): закрывает край мира и пустоту вокруг горы
                    bool belt = Random.value < 0.33f; float ang = Random.value * Mathf.PI * 2f;
                    rad = belt ? Mathf.Lerp(15f, 70f, Random.value) : Mathf.Lerp(60f, 240f, Mathf.Sqrt(Random.value));
                    p = cloudCenter + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                    p.y = belt ? Mathf.Lerp(cloudBand.x, cloudBand.y, Random.value) : Mathf.Lerp(cloudBand.x - 30f, cloudBand.x - 6f, Random.value);
                    ok = !t || t.SampleHeight(p) + ty < p.y + 4f;                      // не внутри склона
                    if (ok && !belt && t)
                    {   // море — за краем мира (и у самого края): равнина и тропа под ним остаются открытыми
                        Vector3 tp = t.transform.position, sz = t.terrainData.size;
                        ok = p.x < tp.x + 14f || p.x > tp.x + sz.x - 14f || p.z < tp.z + 14f || p.z > tp.z + sz.z - 14f;
                    }
                }
                if (!ok) continue;
                float life = Random.Range(45f, 110f);
                ep.position = p;
                ep.velocity = Wind * 0.2f + new Vector3(Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.15f, 0.15f));
                ep.startSize = rad < 70f ? Random.Range(16f, 34f) : Random.Range(36f, 70f);
                ep.startLifetime = life;
                ep.rotation = Random.Range(-12f, 12f);                                 // светотень клуба нарисована «сверху» — не переворачивать
                float g = Random.Range(0.9f, 1.05f);
                ep.startColor = new Color(g, g, g, rad < 70f ? Random.Range(0.3f, 0.5f) : Random.Range(0.6f, 0.85f));
                puffs.Emit(ep, 1);
            }
            if (prewarm)
            {   // на старте клубы уже висят: прокрутить на разное время, чтобы не родились и не исчезли разом
                var arr = new ParticleSystem.Particle[puffs.particleCount];
                int c = puffs.GetParticles(arr);
                for (int i = 0; i < c; i++) arr[i].remainingLifetime = arr[i].startLifetime * Random.Range(0.2f, 0.8f);
                puffs.SetParticles(arr, c);
            }
        }

        // ------------------------------------------------------------------ 10. мгла на границах

        int MistCount => borderMist == Level.Low ? 60 : borderMist == Level.Medium ? 110 : 160;

        void ApplyMist()
        {
            if (borderMist == Level.Off || !cloudPuffMaterial || !Terrain.activeTerrain) { KillPs(ref mist); return; }
            bool fresh = !mist;
            if (!mist) mist = NewPs("_border mist", cloudPuffMaterial);
            var main = mist.main;
            main.loop = true; main.playOnAwake = true; main.startSpeed = 0f;
            main.maxParticles = MistCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var em = mist.emission; em.enabled = false;
            var sh = mist.shape; sh.enabled = false;
            var col = mist.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Fade(0.2f, 0.8f));
            var r = mist.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard; r.sortMode = ParticleSystemSortMode.Distance;
            r.maxParticleSize = 4f; r.flip = new Vector3(0.5f, 0f, 0f);
            if (!mist.isPlaying) mist.Play();
            if (fresh) EmitMist(MistCount, true);
        }

        MaterialPropertyBlock mistMpb; static readonly int FadeId = Shader.PropertyToID("_FadeHeights");

        void UpdateMist(Camera cam)
        {
            if (!mist) return;
            // мгла — для низа: с высоты стена закрывала бы вид с вершины (автору он нравится) — тает к середине горы
            // (в шейдере, по высоте той камеры, что рисует кадр)
            mistMpb ??= new MaterialPropertyBlock();
            mistMpb.SetVector(FadeId, borderMistFadeHeights); mist.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(mistMpb);
            int need = MistCount - mist.particleCount;
            if (need > 0) EmitMist(Mathf.Min(need, 3), false);
        }

        void EmitMist(int n, bool prewarm)
        {
            var t = Terrain.activeTerrain; var td = t.terrainData; Vector3 tp = t.transform.position, sz = td.size;
            float per = 2f * (sz.x + sz.z);
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                // точка на периметре мира, чуть внутрь и наружу от края;
                float d = Random.value * per; Vector3 p; Vector3 inward;
                if (d < sz.x) { p = new Vector3(tp.x + d, 0f, tp.z); inward = Vector3.forward; }
                else if ((d -= sz.x) < sz.z) { p = new Vector3(tp.x + sz.x, 0f, tp.z + d); inward = Vector3.left; }
                else if ((d -= sz.z) < sz.x) { p = new Vector3(tp.x + sz.x - d, 0f, tp.z + sz.z); inward = Vector3.back; }
                else { d -= sz.x; p = new Vector3(tp.x, 0f, tp.z + sz.z - d); inward = Vector3.right; }
                p += inward * Random.Range(-borderMistInset.x * 0.6f, borderMistInset.x);
                float ground = t.SampleHeight(new Vector3(Mathf.Clamp(p.x, tp.x, tp.x + sz.x), 0f, Mathf.Clamp(p.z, tp.z, tp.z + sz.z))) + tp.y;
                p.y = ground + Random.Range(2f, borderMistInset.y);
                ep.position = p;
                ep.velocity = Wind * 0.15f + inward * Random.Range(-0.08f, 0.08f);
                ep.startSize = Random.Range(22f, 44f);
                ep.startLifetime = Random.Range(50f, 110f);
                ep.rotation = Random.Range(-12f, 12f);
                float g = Random.Range(0.92f, 1.02f);
                ep.startColor = new Color(g, g, g, Random.Range(0.55f, 0.8f));
                mist.Emit(ep, 1);
            }
            if (prewarm)
            {
                var arr = new ParticleSystem.Particle[mist.particleCount];
                int c = mist.GetParticles(arr);
                for (int i = 0; i < c; i++) arr[i].remainingLifetime = arr[i].startLifetime * Random.Range(0.2f, 0.8f);
                mist.SetParticles(arr, c);
            }
        }

        // ------------------------------------------------------------------ 9. иней на камере

        void ApplyFrost()
        {
            if (frost == Level.Off || !frostMaterial || !frostMaterial.GetTexture("_BlendTex")) { KillFrost(); return; }
            if (!frostVol)
            {
                var go = new GameObject("_frost pass") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                frostVol = go.AddComponent<CustomPassVolume>();
                frostVol.isGlobal = true;
                frostVol.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;  // буфер уже с экспозицией (1 ≈ белый); после пост-обработки цвет камеры не читается
                frostMat = new Material(frostMaterial) { hideFlags = HideFlags.DontSave };
                frostVol.customPasses.Add(new FullScreenCustomPass
                {
                    name = "Иней", fullscreenPassMaterial = frostMat, materialPassName = "Frost", fetchColorBuffer = true,
                    targetColorBuffer = CustomPass.TargetBuffer.Camera, targetDepthBuffer = CustomPass.TargetBuffer.None,
                    clearFlags = ClearFlag.None,
                });
            }
            frostMat.SetFloat("_EdgeSharpness", 1.6f);
            frostMat.SetFloat("_SeeThrough", 0.55f);
            frostMat.SetFloat("_Distortion", frost == Level.Low ? 0f : frost == Level.Medium ? 0.025f : 0.05f);
            frostMat.SetVector("_ClearCenter", new Vector4(0.30f, 0.33f, 0.35f, 0f));   // эллипс 60 % × 66 % кадра чистый, дальше плавный переход
            frostT = -1f;
        }

        void KillFrost()
        {
            Kill(ref frostVol);
            if (frostMat) { DestroyImmediate(frostMat); frostMat = null; }
        }

        void UpdateFrost(Camera cam)
        {
            if (!frostMat) return;
            // холод — по высоте героя (нет героя — по камере)
            var hero = Fortress.Hero.Arm2.Arm2Hero.Live;
            Vector3 at = hero && hero.body && hero.body.Rb ? hero.body.Rb.worldCenterOfMass : cam.transform.position;
            if (FrostHeightOverride.HasValue) at.y = FrostHeightOverride.Value;
            float h = Mathf.Clamp01(Mathf.InverseLerp(lightHeights.x, lightHeights.y, at.y));
            float w = Mathf.Clamp01((Wind.magnitude - 2f) / 8f) * (0.7f + 0.6f * Gust);
            // главное — высота (видео 13.12: на середине горы «тепло», а у старта на ветру инея было больше); ветер прибавляет, и тем сильнее, чем выше
            float target = Mathf.Clamp01(Mathf.Lerp(frostAmount.x, frostAmount.y, h) + frostAmount.z * w * (0.3f + 0.7f * h));
            // иней нарастает медленно (~4 с), тает чуть быстрее (~2.5 с); при скачке камеры (возврат к флажку) — сразу
            bool jump = (at - frostCamPrev).sqrMagnitude > 100f; frostCamPrev = at;
            if (frostT < 0f || jump) frostT = target;
            else frostT = Mathf.MoveTowards(frostT, target, Time.deltaTime / (target > frostT ? 4f : 2.5f));
            frostMat.SetFloat("_FrostAmount", frostT);
        }

        /// <summary>Для замеров: высота, по которой считается иней, вместо высоты героя.</summary>
        public static float? FrostHeightOverride;
        /// <summary>Текущая доля инея (для замеров).</summary>
        public float FrostNow => frostMat ? frostT : 0f;

        // ------------------------------------------------------------------ служебное

        ParticleSystem NewPs(string name, Material m)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var col = ps.collision; col.enabled = false;                       // без столкновений: физику не трогает
            return ps;
        }

        static Gradient Fade(float inEnd, float outStart)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inEnd), new GradientAlphaKey(1f, outStart), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static void Kill<T>(ref T c) where T : Component
        {
            if (c) { if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject); }
            c = null;
        }
        static void KillPs(ref ParticleSystem ps) => Kill(ref ps);
    }
}
