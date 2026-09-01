using UnityEditor;

namespace MagicTavern.FrontEngine.Metronome
{
    [CustomEditor(typeof(EventLane))]
    public class EventLaneEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var lane = (EventLane)target;
            if (lane.source == null)
            {
                EditorGUILayout.HelpBox("Assign a MetroSource. The lane timeline is taken from that source.", MessageType.Warning);
            }
        }
    }
}
