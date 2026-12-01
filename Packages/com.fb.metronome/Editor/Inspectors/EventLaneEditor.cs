using FB.Metronome.Data;
using FB.Metronome.Editor.UI;
using UnityEditor;
using UnityEngine;

namespace FB.Metronome.Editor.Inspectors
{
    [CustomEditor(typeof(EventLane))]
    public class EventLaneEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var lane = (EventLane)target;
            var oldSource = lane.source;
            DrawDefaultInspector();

            if (lane.source != oldSource)
            {
                if (oldSource != null && oldSource.Lanes.Remove(lane))
                    EditorUtility.SetDirty(oldSource);
                if (lane.source != null && !lane.source.Lanes.Contains(lane))
                {
                    lane.source.Lanes.Add(lane);
                    EditorUtility.SetDirty(lane.source);
                }
                EditorUtility.SetDirty(lane);
            }
            else if (lane.source != null && !lane.source.Lanes.Contains(lane))
            {
                // 旧数据只设置了 Lane.source；顺手补进 Source.Lanes。
                lane.source.Lanes.Add(lane);
                EditorUtility.SetDirty(lane.source);
            }

            using (new EditorGUI.DisabledScope(lane.source == null))
            {
                if (GUILayout.Button("Open Metronome Grapher"))
                    MetronomeGrapherWindow.ShowLane(lane);
            }
            if (lane.source == null)
            {
                EditorGUILayout.HelpBox("Assign a MetroSource. The lane timeline is taken from that source.", MessageType.Warning);
            }
        }
    }
}
