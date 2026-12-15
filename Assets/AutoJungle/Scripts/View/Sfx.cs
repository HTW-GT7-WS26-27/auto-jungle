using System;
using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Synthesised placeholder audio. Swap clips in <see cref="Init"/> when real sounds exist.</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly AudioSource[] voices = new AudioSource[12];
        AudioSource music; int next; float musicVol, sfxVol, duck = 1;

        public float MusicVolume { get => musicVol; set { musicVol = value; PlayerPrefs.SetFloat("aj.music", value); } }
        public float SfxVolume { get => sfxVol; set { sfxVol = value; PlayerPrefs.SetFloat("aj.sfx", value); } }
        public bool Ducked;

        public void Init()
        {
            musicVol = PlayerPrefs.GetFloat("aj.music", .5f); sfxVol = PlayerPrefs.GetFloat("aj.sfx", .8f);
            for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>(); music.loop = true;

            Make("click", .05f, t => Sine(700, t) * Decay(t, 60));
            Make("buy", .22f, t => (Sine(t < .07f ? 660 : 990, t) + .3f * Sine(t < .07f ? 1320 : 1980, t)) * Decay(t < .07f ? t : t - .07f, 16));
            Make("sell", .22f, t => Sine(t < .07f ? 880 : 587, t) * Decay(t < .07f ? t : t - .07f, 16));
            Make("deny", .2f, t => Square(150 - 200 * t, t) * .4f * Decay(t, 12));
            Make("place", .1f, t => Sine(260 - 900 * t, t) * Decay(t, 35));
            Make("hit", .11f, t => (Noise() * .5f + Sine(190 - 700 * t, t)) * Decay(t, 38));
            Make("crit", .2f, t => (Noise() * .5f + Sine(150 - 400 * t, t) + .4f * Square(600, t) * Decay(t, 40)) * Decay(t, 20));
            Make("shoot", .12f, t => Sine(900 - 4200 * t, t) * .6f * Decay(t, 28));
            Make("cast", .38f, t => (Sine(440 + 900 * t, t) + .5f * Sine(660 + 1350 * t, t)) * .6f * Decay(t, 7));
            Make("heal", .35f, t => (Sine(784, t) + Sine(1175, t) * Mathf.Clamp01(t * 12 - 1)) * .4f * Decay(t, 8));
            Make("death", .35f, t => Sine(420 - 900 * t, t) * .8f * Decay(t, 9));
            Make("merge", .7f, t => Arp(t, .11f, 523, 659, 784, 1047));
            Make("win", 1.3f, t => Arp(t, .15f, 523, 659, 784, 1047, 784, 1047));
            Make("lose", 1.2f, t => Arp(t, .22f, 440, 392, 330, 262));
            Make("horn", .7f, t => (Square(196, t) + Square(294, t)) * .22f * Mathf.Min(1, t * 20) * Decay(t, 3));
            music.clip = Song(); music.Play();
            foreach (var s in voices) s.playOnAwake = false;
        }

        readonly System.Random rng = new System.Random(7);
        float Noise() => (float)rng.NextDouble() * 2 - 1;
        static float Sine(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);
        static float Square(float hz, float t) => Mathf.Clamp(Sine(hz, t) * 4, -1, 1);
        static float Decay(float t, float k) => Mathf.Exp(-k * t);
        static float Arp(float t, float step, params float[] notes)
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++) { float u = t - i * step; if (u >= 0) v += (Sine(notes[i], u) + .3f * Sine(notes[i] * 2, u)) * Decay(u, 7) * Mathf.Min(1, u * 200); }
            return v * .5f;
        }

        void Make(string name, float len, Func<float, float> f)
        {
            var d = new float[(int)(len * Rate)];
            const int edge = Rate / 250;
            for (int i = 0; i < d.Length; i++)
                d[i] = Mathf.Clamp(f(i / (float)Rate) * .5f, -1, 1) * Mathf.Min(1, Mathf.Min(i, d.Length - 1 - i) / (float)edge);
            var c = AudioClip.Create(name, d.Length, 1, Rate, false); c.SetData(d, 0); clips[name] = c;
        }

        /// <summary>A 16-bar marimba loop over I-vi-IV-V with bass and shaker.</summary>
        AudioClip Song()
        {
            const float bpm = 104, beat = 60 / bpm; const int bars = 16;
            int total = (int)(bars * 4 * beat * Rate); var d = new float[total];
            float[] roots = { 261.6f, 220f, 174.6f, 196f };
            int[] penta = { 0, 2, 4, 7, 9, 12, 14, 16 };
            var r = new System.Random(42);
            void Note(float at, float hz, float vol, float k, float over)
            {
                int s = (int)(at * Rate), n = (int)(1.2f * Rate);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    d[(s + i) % total] += (Sine(hz, t) + over * Sine(hz * 4, t) * Decay(t, 18)) * Decay(t, k) * vol * Mathf.Min(1, t * 300);
                }
            }
            int idx = 3;
            for (int b = 0; b < bars; b++)
            {
                float root = roots[b % 4], at = b * 4 * beat;
                Note(at, root / 2, .30f, 3, 0); Note(at + 1.5f * beat, root / 2, .2f, 4, 0); Note(at + 2.5f * beat, root * .75f, .2f, 4, 0);
                for (int e = 0; e < 8; e++)
                {
                    if (e % 2 == 1) Note(at + e * .5f * beat, root * (e % 4 == 1 ? 1.5f : 2f), .05f, 9, .2f);
                    int s = (int)((at + e * .5f * beat) * Rate);
                    for (int i = 0; i < 1800; i++) d[(s + i) % total] += (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-i / 350f) * (e % 2 == 0 ? .018f : .035f);
                    if (r.NextDouble() < (e % 2 == 0 ? .72 : .35))
                    {
                        idx = Mathf.Clamp(idx + r.Next(-2, 3), 0, penta.Length - 1);
                        Note(at + e * .5f * beat, 523.2f * Mathf.Pow(2, penta[idx] / 12f), .13f, 7, .35f);
                    }
                }
            }
            for (int i = 0; i < total; i++) d[i] = Mathf.Clamp(d[i], -1, 1);
            var c = AudioClip.Create("song", total, 1, Rate, false); c.SetData(d, 0); return c;
        }

        public void Play(string name, float volume = 1, float vary = .08f)
        {
            // Many animals can hit on the same frame; let one of each sound through every 45 ms.
            if (last.TryGetValue(name, out float t) && Time.unscaledTime - t < .045f) return;
            last[name] = Time.unscaledTime;
            var s = voices[next++ % voices.Length];
            s.clip = clips[name]; s.volume = volume * sfxVol; s.pitch = 1 + UnityEngine.Random.Range(-vary, vary); s.Play();
        }

        void Update()
        {
            duck = Mathf.MoveTowards(duck, Ducked ? .4f : 1, Time.unscaledDeltaTime * 3);
            music.volume = musicVol * duck * .55f;
        }
    }
}
