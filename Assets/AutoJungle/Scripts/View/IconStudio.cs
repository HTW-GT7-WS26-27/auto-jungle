using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AutoJungle
{
    /// <summary>Renders pack models into textures for shop cards, items and relics, on first use.</summary>
    public class IconStudio : MonoBehaviour
    {
        const int Size = 192;
        static readonly Vector3 Spot = new Vector3(0, -400, 0);
        AssetCatalog catalog; Camera cam;
        readonly Dictionary<string, RenderTexture> cache = new Dictionary<string, RenderTexture>();

        public void Init(AssetCatalog c)
        {
            catalog = c;
            cam = new GameObject("Icon Camera").AddComponent<Camera>(); cam.transform.SetParent(transform, false);
            cam.enabled = false; cam.allowHDR = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
            cam.fieldOfView = 20; cam.nearClipPlane = .1f; cam.farClipPlane = 60;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = false;
        }

        public Texture Get(string model)
        {
            if (cache.TryGetValue(model, out var rt)) return rt;
            rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, name = model };
            cache[model] = rt;
            bool animal = model.StartsWith("animal-");
            var go = Instantiate(catalog.Model(model), Spot, Quaternion.Euler(0, animal ? 155 : 205, 0));
            var b = new Bounds(); bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) b = r.bounds; else b.Encapsulate(r.bounds); first = false; }
            var dir = Quaternion.Euler(animal ? 12 : 32, 0, 0) * Vector3.forward;
            cam.transform.position = b.center - dir * (b.extents.magnitude / Mathf.Sin(cam.fieldOfView * .5f * Mathf.Deg2Rad) * (animal ? .86f : .92f));
            cam.transform.rotation = Quaternion.LookRotation(dir);
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            DestroyImmediate(go);
            return rt;
        }

        void OnDestroy() { foreach (var rt in cache.Values) rt.Release(); }
    }
}
