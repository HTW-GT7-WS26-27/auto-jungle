using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Plays the cues in <see cref="Sounds"/>. Only the looping music is synthesised, because the packs have no long track.</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        AssetCatalog catalog;
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly AudioSource[] voices = new AudioSource[16];
        AudioSource music, jingle; int next; float musicVol, sfxVol, duck = 1, jingleVol;

        public float MusicVolume { get => musicVol; set { musicVol = value; PlayerPrefs.SetFloat("aj.music", value); } }
        public float SfxVolume { get => sfxVol; set { sfxVol = value; jingle.volume = jingleVol * value; PlayerPrefs.SetFloat("aj.sfx", value); } }
        public bool Ducked;

        public void Init(AssetCatalog c)
        {
            catalog = c; musicVol = PlayerPrefs.GetFloat("aj.music", .5f); sfxVol = PlayerPrefs.GetFloat("aj.sfx", .8f);
            for (int i = 0; i < voices.Length; i++) voices[i] = Source();
            jingle = Source(); music = Source(); music.loop = true; music.volume = 0; music.clip = Song(); music.Play();
        }

        AudioSource Source() { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }

        static float Sine(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);
        static float Decay(float t, float k) => Mathf.Exp(-k * t);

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

        /// <param name="gap">Seconds before the same cue may sound again. Many animals can hit on the same frame.</param>
        public void Play(string name, float gap = .045f)
        {
            if (last.TryGetValue(name, out float t) && Time.unscaledTime - t < gap) return;
            last[name] = Time.unscaledTime;
            var cue = Sounds.All[name]; var clip = catalog.Sound(cue.Clips[Random.Range(0, cue.Clips.Length)]); if (!clip) return;
            // A new jingle replaces the one playing, so two tunes never overlap.
            var s = cue.Jingle ? jingle : voices[next++ % voices.Length]; if (cue.Jingle) jingleVol = cue.Volume;
            s.clip = clip; s.volume = cue.Volume * sfxVol; s.pitch = 1 + Random.Range(-cue.Vary, cue.Vary); s.Play();
        }

        void Update()
        {
            duck = Mathf.MoveTowards(duck, jingle.isPlaying ? .2f : Ducked ? .4f : 1, Time.unscaledDeltaTime * 4);
            music.volume = musicVol * duck * .55f;
        }
    }
}
