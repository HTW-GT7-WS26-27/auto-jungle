using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>References to the pack models, skies and sounds by file name. Rebuilt by the menu AutoJungle > Rebuild Catalog.</summary>
    public class AssetCatalog : ScriptableObject
    {
        public List<GameObject> Models = new List<GameObject>();
        public List<AudioClip> Sounds = new List<AudioClip>();
        [Tooltip("In the order of Palette.Skies")] public List<Texture2D> Skies = new List<Texture2D>();
        public Material SkyMaterial, SpriteMaterial;

        Dictionary<string, GameObject> map;
        public GameObject Model(string name)
        {
            if (map == null)
            {
                map = new Dictionary<string, GameObject>();
                foreach (var m in Models) if (m) map[m.name] = m;
            }
            if (map.TryGetValue(name, out var go)) return go;
            Debug.LogError($"Model '{name}' is missing from the asset catalog. Run AutoJungle > Rebuild Catalog.");
            return null;
        }

        Dictionary<string, AudioClip> sounds;
        public AudioClip Sound(string name)
        {
            if (sounds == null)
            {
                sounds = new Dictionary<string, AudioClip>();
                foreach (var s in Sounds) if (s) sounds[s.name] = s;
            }
            if (sounds.TryGetValue(name, out var clip)) return clip;
            Debug.LogError($"Sound '{name}' is missing from the asset catalog. Run AutoJungle > Rebuild Catalog.");
            return null;
        }
    }
}
