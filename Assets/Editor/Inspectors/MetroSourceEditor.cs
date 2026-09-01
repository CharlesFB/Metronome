using UnityEditor;
using UnityEngine;

namespace MagicTavern.FrontEngine.Metronome
{
    [CustomEditor(typeof(MetroSource))]
    public class MetroSourceEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var source = (MetroSource)target;
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(source.clip == null))
            {
                if (GUILayout.Button("Analyze From Clip"))
                {
                    Undo.RecordObject(source, "Analyze MetroSource");
                    source.AnalyzeFromClip();
                    EditorUtility.SetDirty(source);
                }
            }
        }
    }
}
