using System;

namespace MagicTavern.FrontEngine.Metronome
{
    /// <summary>
    /// 一条事件轨上的单个时间点。面板按钮只是它的视图，运行时按 eventId 分发。
    /// </summary>
    [Serializable]
    public class MetroEvent
    {
        public int index;
        public float time;
        public string eventId;
        public string payload;
    }
}
