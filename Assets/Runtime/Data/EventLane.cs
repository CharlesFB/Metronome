using System.Collections.Generic;
using UnityEngine;

namespace MagicTavern.FrontEngine.Metronome
{
    /// <summary>
    /// 控制器资产：引用同一个 MetroSource，持有一类事件。一音源可建多条 Lane。
    /// </summary>
    [CreateAssetMenu(fileName = "EventLane", menuName = "Metronome/Event Lane")]
    public class EventLane : ScriptableObject
    {
        public MetroSource source;
        public string laneId = "default";
        public int snapSubdivision = 4;
        public List<MetroEvent> events = new List<MetroEvent>();

        public MetroEvent AddEvent(float time, string eventId, bool snap = true, string payload = "")
        {
            if (events == null)
            {
                events = new List<MetroEvent>();
            }
            float t = time;
            if (snap && source != null)
            {
                t = source.Snap(time, snapSubdivision);
            }

            var metroEvent = new MetroEvent
            {
                time = t,
                eventId = eventId,
                payload = payload
            };
            events.Add(metroEvent);
            Renumber();
            return metroEvent;
        }

        public bool RemoveEvent(MetroEvent metroEvent)
        {
            if (events == null || metroEvent == null)
            {
                return false;
            }

            bool removed = events.Remove(metroEvent);
            if (removed)
            {
                Renumber();
            }

            return removed;
        }

        public void Renumber()
        {
            if (events == null)
            {
                return;
            }

            events.Sort((a, b) => a.time.CompareTo(b.time));
            for (int i = 0; i < events.Count; i++)
            {
                events[i].index = i;
            }
        }
    }
}
