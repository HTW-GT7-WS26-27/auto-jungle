using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AutoJungle.EditorTools
{
    /// <summary>Run after adding an animal, item (food kit), relic (mini-golf kit) or sound in code: makes the missing prefabs and icons, then refreshes the asset catalog.
    /// Existing prefabs and icons are left alone, so edits to them are safe.</summary>
    public static class ContentTools
    {
        const string Root = "Assets/AutoJungle/", AnimalPrefabs = Root + "Prefabs/Animals/", IconFolder = Root + "Art/Icons/";
        const string Pets = "Assets/Packs/kenney_cube-pets_1.0/Models/GLB format/", Golf = "Assets/Packs/kenney_minigolf-kit/Models/GLB format/",
            Food = "Assets/Packs/kenney_food-kit/Models/GLB format/";
        static readonly string[] SoundPacks = { "Assets/Packs/kenney_interface-sounds", "Assets/Packs/kenney_impact-sounds", "Assets/Packs/kenney_music-jingles" };

        [MenuItem("AutoJungle/Update Content")]
        public static void UpdateContent()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>(Root + "Data/AssetCatalog.asset");
            catalog.Animals = GameData.Animals.Select(a => AnimalPrefab(a.Model))
                .Concat(Summons.Select(s => SummonPrefab(s.Key, s.Value))).Where(v => v).ToList();
            // Items are food, relics are mini-golf pieces.
            catalog.Icons = GameData.Animals.Select(a => Icon(a.Model, Pets, true))
                .Concat(GameData.Items.Select(i => i.Icon).Distinct().Select(i => Icon(i, Food, false)))
                .Concat(GameData.Relics.Select(r => r.Icon).Distinct().Select(i => Icon(i, Golf, false))).Where(s => s).ToList();
            catalog.Skies = Palette.Skies.Select(s => Load<Texture2D>($"Assets/Packs/kenney_skyboxes/Skyboxes/{s.Name}.png")).Where(t => t).ToList();
            var clips = AssetDatabase.FindAssets("t:AudioClip", SoundPacks).Select(AssetDatabase.GUIDToAssetPath).ToDictionary(Path.GetFileNameWithoutExtension);
            catalog.Sounds = Sounds.All.Values.SelectMany(c => c.Clips).Distinct().Where(n => { if (!clips.ContainsKey(n)) Debug.LogError($"No sound named '{n}' in the packs."); return clips.ContainsKey(n); }).Select(n => Load<AudioClip>(clips[n])).ToList();
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            Debug.Log($"AutoJungle: {catalog.Animals.Count} animals, {catalog.Icons.Count} icons, {catalog.Sounds.Count} sounds, {catalog.Skies.Count} skies.");
        }

        /// <summary>Models for summons that are not animals: name in the catalog, then the food-kit model it is made from.</summary>
        static readonly Dictionary<string, string> Summons = new Dictionary<string, string> { ["summon-egg"] = "egg", ["summon-dam"] = "barrel" };

        /// <summary>A summon is an AnimalView with a still model: no clips, so it only bobs, flashes and pops.</summary>
        static AnimalView SummonPrefab(string name, string food)
        {
            string path = AnimalPrefabs + name + ".prefab"; var done = AssetDatabase.LoadAssetAtPath<AnimalView>(path); if (done) return done;
            var source = Load<GameObject>(Food + food + ".glb"); if (!source) return null;
            var root = new GameObject(name); var view = root.AddComponent<AnimalView>();
            // The view sets the scale of "Model" itself, so the food model sits inside it, sized to about a pet's height.
            var body = new GameObject("Model"); body.transform.SetParent(root.transform, false);
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(source, body.transform);
            var bounds = piece.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            piece.transform.localScale = Vector3.one * (1.1f / Mathf.Max(.01f, bounds.size.y));
            var shield = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Root + "Prefabs/Effects/Ring.prefab"), root.transform);
            shield.name = "Shield"; shield.GetComponent<SpriteRenderer>().color = Palette.Shield; shield.SetActive(false);
            var so = new SerializedObject(view); so.FindProperty("model").objectReferenceValue = body.transform; so.FindProperty("bubble").objectReferenceValue = shield;
            var renderers = body.GetComponentsInChildren<Renderer>(); var list = so.FindProperty("renderers"); list.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); return prefab.GetComponent<AnimalView>();
        }

        static T Load<T>(string path) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) Debug.LogError("Missing asset: " + path); return a; }

        static AnimalView AnimalPrefab(string model)
        {
            string path = AnimalPrefabs + model + ".prefab"; var done = AssetDatabase.LoadAssetAtPath<AnimalView>(path); if (done) return RefreshRenderers(done, path);
            var source = Load<GameObject>(Pets + model + ".glb"); if (!source) return null;
            var root = new GameObject(model); var view = root.AddComponent<AnimalView>();
            var body = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform); body.name = "Model"; body.transform.localScale = Vector3.one * .78f;
            var anim = body.GetComponentInChildren<Animation>(); anim.cullingType = AnimationCullingType.AlwaysAnimate;
            var shield = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Root + "Prefabs/Effects/Ring.prefab"), root.transform);
            shield.name = "Shield"; shield.GetComponent<SpriteRenderer>().color = Palette.Shield; shield.SetActive(false);

            var so = new SerializedObject(view); so.FindProperty("model").objectReferenceValue = body.transform; so.FindProperty("anim").objectReferenceValue = anim; so.FindProperty("bubble").objectReferenceValue = shield;
            var renderers = body.GetComponentsInChildren<Renderer>(); var list = so.FindProperty("renderers"); list.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Directory.CreateDirectory(AnimalPrefabs); var prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); return prefab.GetComponent<AnimalView>();
        }

        /// <summary>Points an existing prefab at the renderers its model has now: a pack update can replace them and leave dead references behind.</summary>
        static AnimalView RefreshRenderers(AnimalView done, string path)
        {
            var model = new SerializedObject(done).FindProperty("model").objectReferenceValue as Transform; if (!model) return done;
            var now = model.GetComponentsInChildren<Renderer>(); var list = new SerializedObject(done).FindProperty("renderers");
            bool same = list.arraySize == now.Length && Enumerable.Range(0, now.Length).All(i => list.GetArrayElementAtIndex(i).objectReferenceValue == now[i]);
            if (same) return done;
            var root = PrefabUtility.LoadPrefabContents(path);
            var so = new SerializedObject(root.GetComponent<AnimalView>()); var body = (Transform)so.FindProperty("model").objectReferenceValue;
            var renderers = body.GetComponentsInChildren<Renderer>(); var fresh = so.FindProperty("renderers"); fresh.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) fresh.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path); PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"AutoJungle: refreshed the renderer list of {Path.GetFileNameWithoutExtension(path)}.");
            return AssetDatabase.LoadAssetAtPath<AnimalView>(path);
        }

        /// <summary>Photographs a model into a transparent PNG. Delete an icon and run Update Content to take it again.</summary>
        static Sprite Icon(string model, string pack, bool animal)
        {
            const int size = 256; string path = IconFolder + model + ".png"; var done = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (done) return done;
            var source = Load<GameObject>(pack + model + ".glb"); if (!source) return null;
            var scene = EditorSceneManager.NewPreviewScene(); var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source, scene); go.transform.rotation = Quaternion.Euler(0, animal ? 155 : 205, 0);
                var sun = new GameObject("Sun").AddComponent<Light>(); EditorSceneManager.MoveGameObjectToScene(sun.gameObject, scene); sun.type = LightType.Directional; sun.intensity = 1.25f; sun.color = Palette.Sun; sun.transform.rotation = Quaternion.Euler(46, -38, 0);
                var cam = new GameObject("Camera").AddComponent<Camera>(); EditorSceneManager.MoveGameObjectToScene(cam.gameObject, scene); cam.scene = scene; cam.enabled = false;
                cam.allowHDR = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.fieldOfView = 20; cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;

                var all = go.GetComponentsInChildren<Renderer>(); var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds);
                var dir = Quaternion.Euler(animal ? 12 : 32, 0, 0) * Vector3.forward;
                cam.transform.SetPositionAndRotation(b.center - dir * (b.extents.magnitude / Mathf.Sin(cam.fieldOfView * .5f * Mathf.Deg2Rad) * (animal ? .86f : .92f)), Quaternion.LookRotation(dir));
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;

                RenderTexture.active = rt; var image = new Texture2D(size, size, TextureFormat.RGBA32, false); image.ReadPixels(new Rect(0, 0, size, size), 0, 0); RenderTexture.active = null;
                Directory.CreateDirectory(IconFolder); File.WriteAllBytes(path, image.EncodeToPNG()); Object.DestroyImmediate(image);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); rt.Release(); }
            AssetDatabase.ImportAsset(path); var t = (TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
