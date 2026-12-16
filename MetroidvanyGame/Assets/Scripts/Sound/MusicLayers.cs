using UnityEngine;
using Fortress.Hero.Arm2;
using Fortress.Platformer;

namespace Fortress.Sound
{
    /// <summary>Музыка по планам (кусок 5). Дальний — подложка холода: внизу «Cold Silence», выше плавно «Post Apocalyptic Wastelands»;
    /// средний — движение и подъём; ближний — напряжение (вис, тело на спине, натяжение крюка, падение). Тишина — приём: после поломки,
    /// смерти, сдачи тела и в финале музыка уходит в глушение. Все слои идут непрерывно (старт на одном dspTime), меняется только громкость
    /// по плавным кривым — стыков нет. Дорожки разные, не стемы одной вещи: сведение — только громкостью.</summary>
    public sealed class MusicLayers : MonoBehaviour
    {
        [Range(0f, 1f)] public float farGain = 0.70f, midGain = 0.36f, nearGain = 0.26f;      // средний и ближний звучат, только если в PfTuning снята галка musicOneTrack
        public Vector2 farCross = new Vector2(0.50f, 0.60f);          // билд 2: было 0.35–0.75 — две разные дорожки звучали вместе на половине горы          // высоты (доли), между которыми дальний слой переходит с низкого на высокий
        public Vector2 midTau = new Vector2(3f, 15f);                 // рост / спад, с
        public Vector2 nearTau = new Vector2(1.5f, 10f);
        public float duckTau = 1.2f;
        [Tooltip("Срез басов музыки, Гц (автор 13.12: «басы сильно бьют»): ниже этой частоты слой не играет. Ближний слой режется выше — в нём пульс.")]
        public float bassCut = 160f, nearBassCut = 260f;

        AudioSource far0, far1, mid, near; readonly System.Collections.Generic.List<AudioHighPassFilter> cuts = new System.Collections.Generic.List<AudioHighPassFilter>();
        bool upper; float lastCut = -1f;
        /// <summary>Сколько дорожек музыки сейчас слышно (громкость больше 0,01) — для проверок.</summary>
        public int Audible { get { int n = 0; foreach (var a in new[] { far0, far1, mid, near }) if (a && a.volume > 0.01f) n++; return n; } }
        float vFar0, vFar1, vMid, vNear, activity, danger, duck = 1f, duckUntil, duckLevel = 1f;
        float prevY; bool havePrev; float fall;
        int robotBreaks, deliveries; bool alive = true;
        public float Activity => activity; public float Danger => danger; public float Duck => duck;

        AudioSource Make(string name, string clip)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>("MountainSound/music/" + clip);
            a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f; a.priority = 32;
            var hp = go.AddComponent<AudioHighPassFilter>(); hp.cutoffFrequency = clip == "near" ? nearBassCut : bassCut; hp.highpassResonanceQ = 1f;
            cuts.Add(hp);
            return a;
        }

        void Awake()
        {
            far0 = Make("музыка: дальний низ", "far_low"); far1 = Make("музыка: дальний верх", "far_high");
            mid = Make("музыка: средний", "mid"); near = Make("музыка: ближний", "near");
            double t = AudioSettings.dspTime + 0.3;
            foreach (var a in new[] { far0, far1, mid, near }) if (a.clip) a.PlayScheduled(t);
            robotBreaks = PfRobotBreak.Breaks; deliveries = PfBodyShop.Deliveries;
        }

        static float Follow(float cur, float target, float dt, Vector2 tau)
        {
            float t = target > cur ? tau.x : tau.y;
            return cur + (target - cur) * (1f - Mathf.Exp(-dt / Mathf.Max(0.01f, t)));
        }

        void Quiet(float seconds, float level) { duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + seconds); duckLevel = Mathf.Min(duckLevel, level); }

        void Update()
        {
            var ms = MountainSound.Live; if (ms == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); float now = Time.unscaledTime;
            var hero = Arm2Hero.Live; var cl = PfClimber.Live;

            // события тишины
            if (PfRobotBreak.Breaks != robotBreaks) { robotBreaks = PfRobotBreak.Breaks; Quiet(5f, 0.05f); }
            if (PfBodyShop.Deliveries != deliveries) { deliveries = PfBodyShop.Deliveries; Quiet(10f, 0.15f); }
            if (cl && cl.Alive != alive) { alive = cl.Alive; if (!alive) Quiet(8f, 0.05f); }
            bool ended = PfDemoEnd.Ended;
            float duckTarget = ended ? 0.12f : (now < duckUntil ? duckLevel : 1f);
            if (now >= duckUntil && !ended) duckLevel = 1f;
            duck = Follow(duck, duckTarget, dt, new Vector2(duckTau, duckTau * 2f));

            // активность и опасность
            float h = ms.Height01, act = 0f, dang = 0f;
            if (hero && hero.body && hero.body.Rb)
            {
                float v = hero.body.Rb.linearVelocity.magnitude;
                act = Mathf.Clamp01(v / 0.8f);
                var hs = ms.GetComponent<HeroSound>(); if (hs) act = Mathf.Max(act, hs.Level);
                if (hero.state.hanging) dang = Mathf.Max(dang, 0.6f);
                if (hero.state.hanging && cl && cl.Hooked) dang = 0.9f;
                float y = hero.body.Rb.position.y;
                if (havePrev && dt > 0f) fall = Follow(fall, Mathf.Max(0f, -(y - prevY) / dt), dt, new Vector2(0.1f, 0.6f));
                prevY = y; havePrev = true;
                dang = Mathf.Max(dang, Mathf.Clamp01((fall - 1.5f) / 4f));
            }
            if (cl && cl.Alive && cl.Hooked) dang = Mathf.Max(dang, 0.35f + 0.5f * Mathf.Clamp01(cl.PeakForce / 3500f));
            activity = Follow(activity, act, dt, midTau); danger = Follow(danger, dang, dt, nearTau);

            // ОДНА ДОРОЖКА (автор 16.12, второй раз после билда 2: «накладывается друг на друга и давит басами»). В билде 2 дальний слой
            // только приглушался до 10 %, а средний входил поверх при каждом движении робота — две разные вещи звучали вместе почти всё время.
            // Теперь играет один дальний слой: внизу «низ», наверху «верх», переключение по высоте с гистерезисом и одним переходом за 3 с.
            var tune = Fortress.Platformer.PfTuning.Live; bool one = tune.musicOneTrack;
            if (tune.musicBassCut != lastCut) { lastCut = tune.musicBassCut; foreach (var c in cuts) c.cutoffFrequency = c.gameObject.name.Contains("ближний") ? Mathf.Max(nearBassCut, lastCut) : lastCut; }
            if (h > farCross.y) upper = true; else if (h < farCross.x) upper = false;
            float x = one ? (upper ? 1f : 0f) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(farCross.x, farCross.y, h));
            float tFar0 = Mathf.Cos(x * Mathf.PI * 0.5f), tFar1 = Mathf.Sin(x * Mathf.PI * 0.5f);
            float baseFar = farGain * (0.8f + 0.2f * h);                          // пол у подножия: музыка слышна с первой секунды
            float mv = MountainSound.MusicVol * duck * SoundPool.Duck;               // под одиночные звуки музыка отступает
            // билд 2 (игрок с DTF 16.12: «наслоение одной музыки на другую»): слышна одна дорожка — кто громче по смыслу, тот глушит остальные
            float lead = one ? 0f : Mathf.Max(danger, 0.85f * activity);        // средний и ближний вышли — дальний уходит почти целиком
            float dFar = 1f - 0.9f * Mathf.SmoothStep(0f, 1f, lead);
            float layers = one ? 0f : 1f;
            var farTau = one ? new Vector2(1.0f, 1.0f) : new Vector2(1.5f, 2.5f);    // одна дорожка: старая уходит так же быстро, как входит новая (переход около 3 с)
            vFar0 = Follow(vFar0, baseFar * tFar0 * dFar, dt, farTau);
            vFar1 = Follow(vFar1, baseFar * tFar1 * dFar, dt, farTau);
            vMid = Follow(vMid, layers * midGain * activity * (0.4f + 0.6f * h) * (1f - 0.9f * Mathf.SmoothStep(0f, 1f, danger)), dt, new Vector2(0.5f, 1.5f));   // в напряжении средний уступает ближнему
            vNear = Follow(vNear, layers * nearGain * danger, dt, new Vector2(0.5f, 1.5f));
            far0.volume = vFar0 * mv; far1.volume = vFar1 * mv; mid.volume = vMid * mv; near.volume = vNear * mv;
        }
    }
}
