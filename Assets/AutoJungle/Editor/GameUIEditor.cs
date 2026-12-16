using UnityEditor;
using UnityEngine;

namespace AutoJungle.EditorTools
{
    /// <summary>Adds buttons to the GameUI inspector that show one screen at a time in the Scene view. The game sets this itself on Play, so any choice is safe to save.</summary>
    [CustomEditor(typeof(GameUI))]
    public class GameUIEditor : Editor
    {
        static readonly string[] Pages = { "title", "help", "pause", "result", "draft", "end" };

        public override void OnInspectorGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.LabelField("Show in Scene view", EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("HUD")) Show(null);
                    foreach (var p in Pages) if (GUILayout.Button(ObjectNames.NicifyVariableName(p))) Show(p);
                }
                EditorGUILayout.Space();
            }
            DrawDefaultInspector();
        }

        void Show(string page)
        {
            Set(((GameObject)serializedObject.FindProperty("hudRoot").objectReferenceValue), page != "title");
            foreach (var p in Pages) Set(((Component)serializedObject.FindProperty(p).objectReferenceValue).gameObject, p == page);
        }
        static void Set(GameObject g, bool on) { Undo.RecordObject(g, "Show UI screen"); g.SetActive(on); EditorUtility.SetDirty(g); }
    }
}
