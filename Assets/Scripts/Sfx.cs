using UnityEngine;

namespace Jelly
{
    /// Every sound effect is synthesised at start: no audio files except the music track.
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        AudioClip blip, whoosh, pop, squish, capture, lost, clear, fail, start, select, grow;
        AudioSource[] pool;
        AudioSource musicSrc;
        int next;
        float lastBlip, lastPop, lastSquish, lastGrow;

        public void Init(AudioClip music)
        {
            blip = Make("blip", 0.08f, Blip);
            whoosh = Make("whoosh", 0.45f, Whoosh);
            pop = Make("pop", 0.12f, Pop);
            squish = Make("squish", 0.16f, Squish);
            capture = Make("capture", 0.7f, Capture);
            lost = Make("lost", 0.6f, Lost);
            clear = Make("clear", 1.4f, Clear);
            fail = Make("fail", 1.0f, Fail);
            start = Make("start", 0.55f, StartJ);
            select = Make("select", 0.12f, Select);
            grow = Make("grow", 0.06f, t => Mathf.Sin(2 * Mathf.PI * 1900f * t) * Env(t, 0.002f, 0.015f) * 0.25f);
            pool = new AudioSource[20];
            for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.clip = music; musicSrc.loop = true; musicSrc.volume = 0.4f; musicSrc.playOnAwake = false;
        }

        public void Music(bool on)
        {
            if (musicSrc == null || musicSrc.clip == null) return;
            if (on && !musicSrc.isPlaying) musicSrc.Play(); else if (!on) musicSrc.Stop();
        }

        void Play(AudioClip c, float vol, float pitch)
        {
            var s = pool[next]; next = (next + 1) % pool.Length;
            s.clip = c; s.volume = vol; s.pitch = pitch; s.Play();
        }

        public void Blip(int team)
        {
            if (Game.clock - lastBlip < 0.05f) return;
            lastBlip = Game.clock;
            Play(blip, team == 0 ? 0.22f : 0.1f, Random.Range(0.9f, 1.25f));
        }
        public void Whoosh() => Play(whoosh, 0.5f, Random.Range(0.9f, 1.1f));
        public void Pop()
        {
            if (Game.clock - lastPop < 0.04f) return;
            lastPop = Game.clock;
            Play(pop, 0.32f, Random.Range(0.8f, 1.4f));
        }
        public void Squish(bool mine)
        {
            if (Game.clock - lastSquish < 0.06f) return;
            lastSquish = Game.clock;
            Play(squish, mine ? 0.35f : 0.22f, Random.Range(0.85f, 1.2f));
        }
        public void Capture(bool mine) => Play(mine ? capture : lost, mine ? 0.65f : 0.5f, mine ? Random.Range(0.97f, 1.05f) : 1f);
        public void Grow()
        {
            if (Game.clock - lastGrow < 0.12f) return;
            lastGrow = Game.clock;
            Play(grow, 0.06f, Random.Range(0.9f, 1.1f));
        }
        public void Clear() => Play(clear, 0.75f, 1f);
        public void Fail() => Play(fail, 0.6f, 1f);
        public void StartJingle() => Play(start, 0.55f, 1f);
        public void Select() => Play(select, 0.4f, Random.Range(0.95f, 1.08f));

        delegate float Wave(float t);
        static AudioClip Make(string name, float seconds, Wave w)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var d = new float[n];
            lp = 0;
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(w(i / (float)Rate), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static float Env(float t, float a, float r) => t < a ? t / a : Mathf.Exp(-(t - a) / r * 3f);
        static float Sq(float ph) => Mathf.Sin(ph) > 0 ? 1f : -1f;
        static float Tri(float ph) { float x = ph / (2 * Mathf.PI); x -= Mathf.Floor(x); return 4f * Mathf.Abs(x - 0.5f) - 1f; }
        static float Hash(float t) { float x = Mathf.Sin(t * 12345.678f) * 43758.5453f; return x - Mathf.Floor(x); }
        static float lp;
        static float LpNoise(float t, float k) { lp += ((Hash(t) - 0.5f) * 2f - lp) * k; return lp; }

        // a wet little bubble: pitch slides up fast
        static float Blip(float t) => Mathf.Sin(2 * Mathf.PI * (520f * t + 4200f * t * t)) * Env(t, 0.003f, 0.03f) * 0.5f;

        static float Whoosh(float t)
        {
            float n = LpNoise(t, 0.08f + 0.25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.45f)));
            float bub = Mathf.Sin(2 * Mathf.PI * (300f * t + 700f * t * t)) * Env(t, 0.01f, 0.1f) * 0.2f;
            return n * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.45f)) * 1.6f + bub;
        }

        static float Pop(float t)
        {
            float f = 900f * Mathf.Exp(-t * 18f) + 300f;
            return (Mathf.Sin(2 * Mathf.PI * f * t) * 0.7f + (Hash(t) - 0.5f) * Env(t, 0.0005f, 0.006f)) * Env(t, 0.001f, 0.03f) * 0.8f;
        }

        static float Squish(float t)
        {
            float f = 220f + 260f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.16f));
            float body = Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, 0.004f, 0.05f) * 0.6f;
            return body + LpNoise(t, 0.3f) * Env(t, 0.002f, 0.04f) * 0.5f;
        }

        static float Chord(float t, float[] notes, float[] starts, float rel, float vol)
        {
            float s = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                if (t < starts[i]) continue; float u = t - starts[i];
                float ph = 2 * Mathf.PI * notes[i] * u;
                s += (Tri(ph) * 0.4f + Sq(ph) * 0.07f + Mathf.Sin(ph * 2f) * 0.1f) * Env(u, 0.004f, i == notes.Length - 1 ? rel * 3f : rel);
            }
            return s * vol;
        }

        static float Capture(float t)
        {
            float c = Chord(t, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, new[] { 0f, 0.05f, 0.1f, 0.15f }, 0.12f, 0.55f);
            float splash = LpNoise(t, 0.4f) * Env(t, 0.002f, 0.08f) * 0.5f;
            return c + splash;
        }

        static float Lost(float t)
        {
            float f = 160f * (1f + 0.6f * Mathf.Exp(-t * 10f));
            return Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, 0.004f, 0.18f) * 0.7f + Chord(t, new[] { 311.1f, 233.1f }, new[] { 0f, 0.12f }, 0.12f, 0.4f);
        }

        static float Clear(float t) => Chord(t, new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f, 1318.5f }, new[] { 0f, 0.1f, 0.2f, 0.3f, 0.45f, 0.55f, 0.65f }, 0.12f, 0.6f);
        static float Fail(float t) => Chord(t, new[] { 392f, 349.2f, 311.1f, 233.1f }, new[] { 0f, 0.15f, 0.3f, 0.45f }, 0.12f, 0.8f);
        static float StartJ(float t) => Chord(t, new[] { 392f, 587.3f, 784f }, new[] { 0f, 0.1f, 0.2f }, 0.2f, 0.8f);
        static float Select(float t) => Mathf.Sin(2 * Mathf.PI * (700f + 500f * t / 0.12f) * t) * Env(t, 0.002f, 0.04f) * 0.45f;
    }
}
