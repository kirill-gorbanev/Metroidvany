using UnityEngine;
using Fortress.Hero.Arm2;
using Fortress.Platformer;

namespace Fortress.Sound
{
    /// <summary>Звук механизмов «Горы 01» (кусок 4a): подъёмник (ход, пуск, остановка), его рычаг и радио, рычаг двери, калитка,
    /// движущиеся площадки и фуникулёры. Читает публичное состояние PfLift / PfLever / PfClimberGate / PfMover снаружи.
    /// Звуки трёхмерные: стоят на механизме и тише с расстоянием. Все источники заводятся один раз при старте.</summary>
    public sealed class MechSound : MonoBehaviour
    {
        [Range(0f, 1f)] public float liftLoopGain = 0.30f, moverLoopGain = 0.14f, eventGain = 0.6f, radioGain = 0.35f;
        [Tooltip("Площадки дальше этого от камеры (м) не гудят")]
        public float moverRange = 40f;

        class Lift { public PfLift l; public AudioSource loop; public int sw; public bool moving; }
        class Lever { public PfLever l; public float tick; public bool opened; }
        class Gate { public PfClimberGate g; public float last; public bool moving; }
        class Mover { public PfMover m; public AudioSource loop; public bool moving; public float eventAt = -9f; }

        Lift[] lifts = new Lift[0]; Lever[] levers = new Lever[0]; Gate[] gates = new Gate[0]; Mover[] movers = new Mover[0];
        AudioClip loopClip, radioClip, creak, clank, rattle; AudioClip[] winch, clunk, click;
        AudioSource radio; float radioStop;
        float rescanIn; Transform cam;
        public int Events, Radios;

        static AudioClip[] Bank(AudioClip[] all, string prefix)
        {
            int n = 0; foreach (var c in all) if (c.name.StartsWith(prefix)) n++;
            var a = new AudioClip[n]; n = 0; foreach (var c in all) if (c.name.StartsWith(prefix)) a[n++] = c;
            return a;
        }
        static AudioClip One(AudioClip[] all, string name) { return System.Array.Find(all, c => c.name == name); }
        static T Pick<T>(T[] a) { return a[Random.Range(0, a.Length)]; }

        void Awake()
        {
            var all = Resources.LoadAll<AudioClip>("MountainSound/mech");
            loopClip = One(all, "lift_loop"); radioClip = One(all, "radio_noise"); creak = One(all, "creak_1"); clank = One(all, "clank_1"); rattle = One(all, "rattle_1");
            winch = Bank(all, "winch_"); clunk = Bank(all, "clunk_"); click = Bank(all, "click_");
            var go = new GameObject("радио робота"); go.transform.SetParent(transform, false);
            radio = go.AddComponent<AudioSource>(); radio.clip = radioClip; radio.playOnAwake = false; radio.spatialBlend = 0f; radio.volume = 0f;
        }

        AudioSource Loop(Transform at, float pitch)
        {
            var go = new GameObject("гул"); go.transform.SetParent(at, false);
            var a = go.AddComponent<AudioSource>();
            a.clip = loopClip; a.loop = true; a.playOnAwake = false; a.volume = 0f; a.pitch = pitch;
            a.spatialBlend = 1f; a.minDistance = 3f; a.maxDistance = 45f; a.rolloffMode = AudioRolloffMode.Linear;
            return a;
        }

        void Scan()
        {
            if (PfLift.All.Count != lifts.Length)
            {
                lifts = new Lift[PfLift.All.Count];
                for (int i = 0; i < lifts.Length; i++) lifts[i] = new Lift { l = PfLift.All[i], loop = Loop(PfLift.All[i].transform, 1f), sw = PfLift.All[i].Switches };
            }
            if (PfLever.All.Count != levers.Length)
            {
                levers = new Lever[PfLever.All.Count];
                for (int i = 0; i < levers.Length; i++) levers[i] = new Lever { l = PfLever.All[i], opened = PfLever.All[i].Opened };
            }
            if (PfClimberGate.All.Count != gates.Length)
            {
                gates = new Gate[PfClimberGate.All.Count];
                for (int i = 0; i < gates.Length; i++) gates[i] = new Gate { g = PfClimberGate.All[i], last = PfClimberGate.All[i].Angle };
            }
            if (PfMover.All.Count != movers.Length)
            {
                movers = new Mover[PfMover.All.Count];
                for (int i = 0; i < movers.Length; i++) movers[i] = new Mover { m = PfMover.All[i], loop = Loop(PfMover.All[i].transform, 0.7f) };
            }
        }

        /// <summary>Одиночные события механизмов — только ближе eventRange от камеры (дальше слышна лишь петля).</summary>
        public float eventRange = 25f;
        SoundPool poolRef;
        void At(AudioClip c, Vector3 p, float v, float pitch, int prio)
        {
            if (cam && (p - cam.position).sqrMagnitude > eventRange * eventRange) return;
            poolRef.PlayAt(c, p, v, pitch, prio);
        }

        void Update()
        {
            var ms = MountainSound.Live; if (ms == null || loopClip == null) return;
            var pool = ms.Pool; poolRef = pool;
            if (!cam) { var c = Camera.main; if (c) cam = c.transform; }
            if ((rescanIn -= Time.unscaledDeltaTime) <= 0f) { rescanIn = 3f; Scan(); }
            float m = Time.timeScale > 0f ? MountainSound.SfxVol : 0f;
            float now = Time.unscaledTime;
            var hero = Arm2Hero.Live;

            if (radioStop > 0f && now > radioStop) { radio.Stop(); radioStop = 0f; }

            for (int i = 0; i < lifts.Length; i++)
            {
                var L = lifts[i]; var l = L.l; if (!l) continue;
                float k = Mathf.Clamp01(l.Velocity.magnitude / Mathf.Max(0.1f, l.speed));
                L.loop.volume = liftLoopGain * k * m; L.loop.pitch = Mathf.Lerp(0.8f, 1.05f, k);
                bool mv = k > 0.05f;
                if (mv && !L.loop.isPlaying) L.loop.Play(); else if (!mv && k < 0.01f && L.loop.isPlaying) L.loop.Pause();
                if (mv && !L.moving) { At(Pick(winch), l.transform.position, eventGain * 0.8f * m, Random.Range(0.95f, 1.05f), SoundPool.PrioMid); Events++; }
                if (!mv && L.moving) { At(clank, l.transform.position, eventGain * m, Random.Range(0.9f, 1.0f), SoundPool.PrioMid); Events++; }
                L.moving = mv;
                if (l.Switches != L.sw)
                {
                    L.sw = l.Switches;
                    bool byHand = hero && hero.state.gripped && l.handle && l.handle.bounds.SqrDistance(hero.state.gripPoint) < 0.01f;
                    Vector3 p = l.handle ? l.handle.bounds.center : l.transform.position;
                    if (byHand) { At(Pick(click), p, eventGain * m, 1f, SoundPool.PrioMid); At(Pick(clunk), p, eventGain * 0.8f * m, 0.8f, SoundPool.PrioMid); }
                    else if (radioClip)                                                  // радио робота: короткий всплеск помех и щелчок
                    {
                        radio.time = Random.Range(0f, radioClip.length - 1f); radio.volume = radioGain * m; radio.pitch = Random.Range(0.95f, 1.1f);
                        radio.Play(); radioStop = now + 0.45f; Radios++;
                        pool.Play(Pick(click), 0.3f * m, 1.4f);
                    }
                    Events++;
                }
            }

            for (int i = 0; i < levers.Length; i++)
            {
                var V = levers[i]; var l = V.l; if (!l) continue;
                float a = l.Angle;
                if (a > V.tick + 6f) { V.tick = a; At(Pick(click), l.transform.position, eventGain * 0.7f * m, Random.Range(0.9f, 1.1f), SoundPool.PrioMid); Events++; }
                else if (a < V.tick - 6f) V.tick = a;
                if (l.Opened && !V.opened) { At(Pick(clunk), l.transform.position, eventGain * m, 0.8f, SoundPool.PrioMid); At(clank, l.transform.position, eventGain * 0.7f * m, 1f, SoundPool.PrioMid); Events++; }
                V.opened = l.Opened;
            }

            for (int i = 0; i < gates.Length; i++)
            {
                var G = gates[i]; var g = G.g; if (!g) continue;
                float a = g.Angle; float rate = Mathf.Abs(a - G.last) / Mathf.Max(Time.unscaledDeltaTime, 1e-3f); G.last = a;
                bool mv = rate > 5f;
                if (mv && !G.moving) { At(creak, g.transform.position, eventGain * m, Random.Range(0.8f, 1.0f), SoundPool.PrioMid); Events++; }
                if (!mv && G.moving) { At(Pick(clunk), g.transform.position, eventGain * 0.8f * m, 1.1f, SoundPool.PrioMid); Events++; }
                G.moving = mv;
            }

            for (int i = 0; i < movers.Length; i++)
            {
                var M = movers[i]; var mo = M.m; if (!mo) continue;
                bool near = cam && (mo.transform.position - cam.position).sqrMagnitude < moverRange * moverRange;
                float k = near ? Mathf.Clamp01(mo.Velocity.magnitude / 0.8f) : 0f;
                M.loop.volume = moverLoopGain * k * m; M.loop.pitch = Mathf.Lerp(0.6f, 0.8f, k);
                bool mv = M.moving ? k > 0.03f : k > 0.10f;                      // гистерезис: дрожь скорости у порога не щёлкает
                if (mv && !M.loop.isPlaying) M.loop.Play(); else if (!mv && k < 0.01f && M.loop.isPlaying) M.loop.Pause();
                if (near && mv != M.moving && now - M.eventAt > 4f)
                {
                    M.eventAt = now; Events++;
                    if (mv) At(rattle, mo.transform.position, eventGain * 0.6f * m, 0.8f, 1);
                    else At(Pick(clunk), mo.transform.position, eventGain * 0.6f * m, 0.9f, 1);
                }
                M.moving = mv;
            }
        }
    }
}
