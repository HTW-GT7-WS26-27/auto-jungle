using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>References to the pack models by file name. Rebuilt by the menu AutoJungle > Rebuild Catalog.</summary>
    public class AssetCatalog : ScriptableObject
    {
        public List<GameObject> Models = new List<GameObject>();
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
    }
}
