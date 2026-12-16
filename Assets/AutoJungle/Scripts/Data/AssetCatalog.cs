using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Finds prefabs, pictures, skies and sounds by file name. Kept up to date by the menu AutoJungle > Update Content.</summary>
    public class AssetCatalog : ScriptableObject
    {
        public List<AnimalView> Animals = new List<AnimalView>();
        public List<Sprite> Icons = new List<Sprite>();
        public List<AudioClip> Sounds = new List<AudioClip>();
        [Tooltip("In the order of Palette.Skies")] public List<Texture2D> Skies = new List<Texture2D>();

        readonly Dictionary<string, AnimalView> animals = new Dictionary<string, AnimalView>();
        readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();

        void OnValidate() { animals.Clear(); icons.Clear(); sounds.Clear(); }

        public AnimalView Animal(string name) => Find(Animals, animals, name);
        public Sprite Icon(string name) => Find(Icons, icons, name);
        public AudioClip Sound(string name) => Find(Sounds, sounds, name);

        static T Find<T>(List<T> list, Dictionary<string, T> map, string name) where T : Object
        {
            if (map.Count == 0) foreach (var x in list) if (x) map[x.name] = x;
            if (map.TryGetValue(name, out var found)) return found;
            Debug.LogError($"{typeof(T).Name} '{name}' is missing from the asset catalog. Run AutoJungle > Update Content."); return null;
        }
    }
}
