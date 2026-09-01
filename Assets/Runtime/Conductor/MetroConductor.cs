using System.Collections.Generic;
using UnityEngine;

namespace MagicTavern.FrontEngine.Metronome
{
    /// <summary>
    /// 场景里的运行时入口：绑 AudioSource、MetroSource 和要激活的 EventLane。
    /// 播放 / 时钟 / 分发在 P2、P3 实现。
    /// </summary>
    public class MetroConductor : MonoBehaviour
    {
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private MetroSource source;
        [SerializeField] private List<EventLane> lanes = new List<EventLane>();

        public AudioSource AudioSource => audioSource;
        public MetroSource Source => source;
        public IReadOnlyList<EventLane> Lanes => lanes;

        private void OnValidate()
        {
            if (source == null || lanes == null)
            {
                return;
            }

            for (int i = 0; i < lanes.Count; i++)
            {
                EventLane lane = lanes[i];
                if (lane != null && lane.source != null && lane.source != source)
                {
                    Debug.LogWarning(
                        $"[Metronome] EventLane '{lane.name}' references a different MetroSource than this Conductor.",
                        this);
                }
            }
        }
    }
}
