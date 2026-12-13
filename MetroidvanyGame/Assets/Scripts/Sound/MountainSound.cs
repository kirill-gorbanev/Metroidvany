using UnityEngine;
using UnityEngine.SceneManagement;
using Fortress.Rendering;

namespace Fortress.Sound
{
    /// <summary>Звук «Горы 01», снаружи героя: контроллер Arm2 не трогается, всё читается из мира.
    /// Кусок 2: ветер и подложка от высоты. Создаётся сам при загрузке сцены Mountain01 (в сцену ничего не пишется).
    /// Источники и клипы заводятся один раз; в кадре только арифметика над готовыми полями — без выделений.</summary>
    [DisallowMultipleComponent]
    public sealed class MountainSound : MonoBehaviour
    {
        public const string SceneName = "Mountain01";
        /// <summary>Общая громкость всего звука горы (позже — ползунок микшера).</summary>
        public static float Master = 1f;
        /// <summary>Общие ползунки по группам (0..1): музыка, атмосфера (ветер, подложка), эффекты. Каждый множится на Master.</summary>
        public static float MusicLevel = 1f, AmbienceLevel = 1f, SfxLevel = 1f;
        public static float MusicVol => Master * MusicLevel;
        public static float AmbienceVol => Master * AmbienceLevel;
        public static float SfxVol => Master * SfxLevel;
        public static MountainSound Live { get; private set; }

        [Header("Высоты камеры (м): низ и верх — ветер и подложка меняются плавно")]
        public Vector2 heights = new Vector2(0f, 100f);
        [Header("Ветер")]
        [Range(0f, 1f)] public float windBase = 0.02f;          // у подножия ветер почти не слышен
        [Range(0f, 1f)] public float windGain = 0.40f;
        [Range(0f, 1f)] public float whooshGain = 0.55f;
        [Tooltip("Порывы-«волны» начинаются только выше этой доли высоты (внизу они звучали как прибой)")]
        [Range(0f, 1f)] public float whooshFrom = 0.45f;
        [Range(0f, 1f)] public float bedLow = 0.03f, bedHigh = 0.16f;
        public Vector2 cutoffLowHigh = new Vector2(900f, 8000f);   // внизу ветер глуше, наверху звонче
        [Tooltip("Постоянная времени сглаживания, с: вверх / вниз")]
        public Vector2 smooth = new Vector2(0.6f, 1.6f);

        // состояние для сим-скриптов и отладки
        public float Height01 { get; private set; }
        public float VolWind { get; private set; }
        public float VolWhoosh { get; private set; }
        public float VolBed { get; private set; }

        AudioSource aWind, aWhoosh, aBed;
        AudioLowPassFilter fWind, fWhoosh;
        MountainAtmosphere atmo;
        Camera cam; Transform camT;
        float vWind, vWhoosh, vBed, gustS;
        int searchIn;
        public SoundPool Pool { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name != SceneName || Live) return;
            new GameObject("Звук горы").AddComponent<MountainSound>();
        }

        AudioSource Loop(string name, string clip, float pitchMin, float pitchMax, out AudioLowPassFilter lp)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.clip = Resources.Load<AudioClip>("MountainSound/" + clip);
            a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
            a.pitch = Random.Range(pitchMin, pitchMax);
            lp = go.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = cutoffLowHigh.x;
            if (a.clip) { a.time = Random.value * a.clip.length; a.Play(); }
            else Debug.LogWarning("[Звук] нет клипа " + clip);
            return a;
        }

        void Awake()
        {
            Live = this; Master = 1f;
            aWind = Loop("ветер: ровный", "wind_low", 0.97f, 1.03f, out fWind);
            aWhoosh = Loop("ветер: порывы", "wind_whoosh", 0.97f, 1.0f, out fWhoosh);
            AudioLowPassFilter unused;
            aBed = Loop("подложка горы", "mountain_bed", 1f, 1f, out unused);
            Destroy(unused);                                                     // подложке фильтр не нужен
            Pool = new SoundPool(transform, 12, null);
            gameObject.AddComponent<HeroSound>();
            gameObject.AddComponent<BodySound>();
            gameObject.AddComponent<MechSound>();
            gameObject.AddComponent<ClimberSound>();
            gameObject.AddComponent<MusicLayers>();
            atmo = FindFirstObjectByType<MountainAtmosphere>();
            if (atmo) heights = atmo.lightHeights;
        }

        void OnDestroy() { if (Live == this) Live = null; }

        void FindCamera()
        {
            cam = Camera.main; if (!cam) cam = FindFirstObjectByType<Camera>();
            if (!cam) return;
            camT = cam.transform;
            if (!FindFirstObjectByType<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
        }

        static float Follow(float cur, float target, float dt, Vector2 tau)
        {
            float t = target > cur ? tau.x : tau.y;
            return cur + (target - cur) * (1f - Mathf.Exp(-dt / Mathf.Max(0.01f, t)));
        }

        void Update()
        {
            if (!camT) { if (--searchIn <= 0) { searchIn = 30; FindCamera(); } if (!camT) return; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            float y = camT.position.y;
            float h = Mathf.Clamp01(Mathf.InverseLerp(heights.x, heights.y, y));
            Height01 = h;

            Vector3 w = MountainAtmosphere.Wind;
            float spd = w.magnitude;
            float wn = Mathf.Clamp01(spd / 12f);                                  // 12 м/с — «сильный» (порыв до двух средних)
            gustS = Follow(gustS, MountainAtmosphere.Gust, dt, new Vector2(0.25f, 0.9f));

            float hw = 0.12f + 0.88f * h * h;                                    // внизу тихо, сильный ветер — высоко
            float tWind = (windBase + windGain * wn) * hw;
            float wh = Mathf.Clamp01((h - whooshFrom) / Mathf.Max(0.01f, 1f - whooshFrom));
            float tWhoosh = whooshGain * gustS * Mathf.Sqrt(wn) * wh * wh;
            float tBed = Mathf.Lerp(bedLow, bedHigh, h);

            vWind = Follow(vWind, tWind, dt, smooth); vWhoosh = Follow(vWhoosh, tWhoosh, dt, smooth); vBed = Follow(vBed, tBed, dt, smooth);
            SoundPool.Tick(dt);
            float m = AmbienceVol * SoundPool.Duck;
            aWind.volume = VolWind = vWind * m; aWhoosh.volume = VolWhoosh = vWhoosh * m; aBed.volume = VolBed = vBed * m;

            float cut = Mathf.Lerp(cutoffLowHigh.x, cutoffLowHigh.y, h);
            fWind.cutoffFrequency = cut; fWhoosh.cutoffFrequency = cut;
            aWind.pitch = Mathf.Lerp(0.94f, 1.06f, wn); aWhoosh.pitch = Mathf.Lerp(0.9f, 1.05f, gustS);

            // откуда дует: сторона источника — против вектора ветра; в стерео — по оси «право» камеры
            if (spd > 0.05f)
            {
                Vector3 toSrc = new Vector3(-w.x, 0f, -w.z);
                float l = toSrc.magnitude;
                if (l > 0.001f)
                {
                    float p = Vector3.Dot(toSrc / l, camT.right);
                    aWind.panStereo = p * 0.35f; aWhoosh.panStereo = p * 0.7f;
                }
            }
        }
    }
}
