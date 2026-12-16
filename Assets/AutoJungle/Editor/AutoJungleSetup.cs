using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace AutoJungle.EditorTools
{
    /// <summary>Keeps generated assets (catalog, scene) in step with the packs.</summary>
    public static class AutoJungleSetup
    {
        const string Root = "Assets/AutoJungle/", Gen = Root + "Generated/", CatalogPath = Gen + "AssetCatalog.asset", ScenePath = "Assets/Scenes/AutoJungle.unity";
        const string Pets = "Assets/Packs/kenney_cube-pets_1.0/Models/GLB format/", Golf = "Assets/Packs/kenney_minigolf-kit/Models/GLB format/";
        static readonly string[] Props =
        {
            "open", "corner", "side", "straight", "end", "block", "hole-open", "bump", "round-corner-a", "flag-large-blue", "flag-large-red", "flag-large-green",
        };

        static string[] GolfModels => Props.Concat(GameData.Items.Select(i => i.Icon)).Concat(GameData.Relics.Select(r => r.Icon)).Distinct().ToArray();

        /// <summary>The GLBs may have been imported before glTFast was installed; import those again as models.</summary>
        [InitializeOnLoadMethod]
        static void FixImportsOnLoad() => EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) ImportModels(); };

        static string[] Paths() => GameData.Animals.Select(a => Pets + a.Model + ".glb").Concat(GolfModels.Select(g => Golf + g + ".glb")).ToArray();

        static void ImportModels()
        {
            var stale = Paths().Where(p => File.Exists(p) && !AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();
            if (stale.Length == 0) return;
            try { AssetDatabase.StartAssetEditing(); foreach (var p in stale) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"AutoJungle: imported {stale.Length} pack models.");
        }

        static readonly string[] SoundPacks = { "Assets/Packs/kenney_interface-sounds", "Assets/Packs/kenney_impact-sounds", "Assets/Packs/kenney_music-jingles" };
        static System.Collections.Generic.List<AudioClip> FindSounds()
        {
            var byName = AssetDatabase.FindAssets("t:AudioClip", SoundPacks).Select(AssetDatabase.GUIDToAssetPath).ToDictionary(Path.GetFileNameWithoutExtension);
            return Sounds.All.Values.SelectMany(c => c.Clips).Distinct().Where(n => { bool ok = byName.ContainsKey(n); if (!ok) Debug.LogError($"No sound named '{n}' in the packs."); return ok; })
                .Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>(byName[n])).ToList();
        }

        /// <summary>Panoramas need full size and no mipmaps; UI images need their exact size and no compression.</summary>
        static void SetImport(string path, bool sky)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) { Debug.LogError("Missing pack image: " + path); return; }
            var comp = sky ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed; var npot = sky ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None;
            if (t.textureCompression == comp && t.npotScale == npot && t.mipmapEnabled != sky && t.maxTextureSize == 4096) return;
            t.textureCompression = comp; t.npotScale = npot; t.mipmapEnabled = !sky; t.maxTextureSize = 4096; t.alphaIsTransparency = !sky;
            t.wrapModeU = sky ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.wrapModeV = TextureWrapMode.Clamp; t.filterMode = sky ? FilterMode.Bilinear : FilterMode.Trilinear; t.SaveAndReimport();
        }

        [MenuItem("AutoJungle/Rebuild Catalog")]
        public static AssetCatalog RebuildCatalog()
        {
            ImportModels();
            var c = AssetDatabase.LoadAssetAtPath<AssetCatalog>(CatalogPath);
            Directory.CreateDirectory(Gen);
            if (!c) { c = ScriptableObject.CreateInstance<AssetCatalog>(); AssetDatabase.CreateAsset(c, CatalogPath); }
            c.Models = Paths().Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(g => g).ToList();
            var skies = Palette.Skies.Select(s => $"Assets/Packs/kenney_skyboxes/Skyboxes/{s.Name}.png").ToList();
            foreach (var p in skies) SetImport(p, true);
            foreach (var p in Regex.Matches(File.ReadAllText(Root + "UI/Game.uss"), @"/(Assets/Packs/[^""]+\.png)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct()) SetImport(p, false);
            c.Skies = skies.Select(AssetDatabase.LoadAssetAtPath<Texture2D>).ToList(); c.Sounds = FindSounds();
            c.SkyMaterial = Mat("Sky", "AutoJungle/Sky"); c.SkyMaterial.mainTexture = c.Skies[0]; EditorUtility.SetDirty(c.SkyMaterial); c.SpriteMaterial = Mat("Sprite", "Sprites/Default");
            EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); return c;
        }

        static Material Mat(string name, string shader)
        {
            string p = Gen + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); }
            return m;
        }

        [MenuItem("AutoJungle/Rebuild Scene")]
        public static void RebuildScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RebuildCatalog();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene unloads unused assets, so load the catalog afterwards.
            var catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>(CatalogPath);

            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane = 1; cam.farClipPlane = 120; cam.transform.SetPositionAndRotation(new Vector3(0, 20, -24), Quaternion.Euler(42, 0, 0));
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.25f; sun.color = Palette.Sun; sun.shadowStrength = .75f;
            sun.transform.rotation = Quaternion.Euler(46, -38, 0);

            string vp = Gen + "PostProcessing.asset"; var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(vp);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, vp);
                profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
                var b = profile.Add<Bloom>(); b.intensity.Override(.35f); b.threshold.Override(1.1f);
                var v = profile.Add<Vignette>(); v.intensity.Override(.2f); v.color.Override(Palette.Ink);
                var ca = profile.Add<ColorAdjustments>(); ca.saturation.Override(24); ca.contrast.Override(6); ca.postExposure.Override(.28f);
                foreach (var o in profile.components) AssetDatabase.AddObjectToAsset(o, profile);
                EditorUtility.SetDirty(profile);
            }
            var vol = new GameObject("Post Processing").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profile;

            string pp = Gen + "PanelSettings.asset"; var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(pp);
            if (!panel) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, pp); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "UI/Theme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080); panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = 1;
            EditorUtility.SetDirty(panel);
            var doc = new GameObject("UI").AddComponent<UIDocument>(); Set(doc, "m_PanelSettings", panel); Set(doc, "sourceAsset", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "UI/Game.uxml"));

            var game = new GameObject("Game").AddComponent<GameController>();
            Set(game, "catalog", catalog); Set(game, "cam", cam); Set(game, "sun", sun); Set(game, "document", doc);
            RenderSettings.skybox = catalog.SkyMaterial; RenderSettings.fog = false;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
        }

        static void Set(Object o, string field, Object value)
        {
            var s = new SerializedObject(o); s.FindProperty(field).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
