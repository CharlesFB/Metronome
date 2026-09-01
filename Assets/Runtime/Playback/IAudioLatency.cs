namespace MagicTavern.FrontEngine.Metronome
{
    public readonly struct AudioLatency
    {
        public readonly double OutputMs;
        public readonly double CalibrationMs;

        public AudioLatency(double outputMs, double calibrationMs)
        {
            OutputMs = outputMs;
            CalibrationMs = calibrationMs;
        }

        public double TotalMs => OutputMs + CalibrationMs;
    }

    /// <summary>
    /// 玩家侧延迟查询。P2 由 Conductor 根据 DSP buffer + 校准填充。
    /// </summary>
    public interface IAudioLatency
    {
        AudioLatency GetLatency();
    }
}
