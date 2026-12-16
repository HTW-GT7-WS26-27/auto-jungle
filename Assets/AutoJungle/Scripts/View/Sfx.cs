using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Plays the cues in <see cref="Sounds"/>. The music track is the clip on the Music audio source.</summary>
    public class Sfx : MonoBehaviour
    {
        [SerializeField] AssetCatalog catalog;
        [SerializeField] AudioSource music, jingle;
        [Tooltip("Sounds take turns on these, so this many can overlap")] [SerializeField] AudioSource[] voices;
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        int next; float musicVol, sfxVol, duck = 1, jingleVol;

        public float MusicVolume { get => musicVol; set { musicVol = value; PlayerPrefs.SetFloat("aj.music", value); } }
        public float SfxVolume { get => sfxVol; set { sfxVol = value; jingle.volume = jingleVol * value; PlayerPrefs.SetFloat("aj.sfx", value); } }
        public bool Ducked;

        void Awake()
        {
            musicVol = PlayerPrefs.GetFloat("aj.music", .5f); sfxVol = PlayerPrefs.GetFloat("aj.sfx", .8f);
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
