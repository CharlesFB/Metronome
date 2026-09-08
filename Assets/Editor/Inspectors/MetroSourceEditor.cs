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
            using (new EditorGUI.DisabledScope(!source.clip))
            {
                if (GUILayout.Button("Open Metronome Grapher"))
                {
                    source.AnalyzeFromClip();
                    MetronomeGrapherWindow.ShowMetronomeTimeline(source);
                }
            }
        }
    }
}
