using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicTavern.FrontEngine.Metronome
{
    /// <summary>
    /// 场景里的运行时入口：绑 AudioSource、MetroSource 和要激活的 EventLane。
    /// 播放 / 时钟 / 分发在 P2、P3 实现。
    /// </summary>
    public class MetroConductor : MonoBehaviour, 
        IAudioClock, 
        IAudioLatency, 
        IMusicPlayer
    {
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private MetroSource source;
        [SerializeField] private List<EventLane> lanes = new List<EventLane>();
        
        public AudioSource AudioSource => audioSource;
        public MetroSource Source => source;
        public IReadOnlyList<EventLane> Lanes => lanes;

        private double _clipOffset; // 记录播放起点，初始为0，Seek后应变更（考虑中途暂停/挪动播放条）
        private double _dspStart; // Dsp时钟标定的起点，用于确定音乐计时的起始位置
        private double _nextClockCheckDsp; // 对表时间节点
        
        // ================ 需要后期根据感官体验调整这些阈值 ================
        public float ahead = 0.2f; //留给程序启动准备的播放延迟
        public long latencyTolerance = 200; // 对表时容忍的最大延迟采样数量
        public double clockCheckInterval = 1.0; // 对表定时器步长
        // ==============================================================

        #region AudioClock
        
        public double SongTime
        {
            get
            {
                // 未在播 / 未到预约开声点，只返回冻结的谱面位置，禁止用 dspTime 推演
                if (!IsPlaying || DspTime < _dspStart || !audioSource)
                    return _clipOffset;
                // return _clipOffset + (DspTime - _dspStart) * audioSource.pitch;
                return _clipOffset + (DspTime - _dspStart);
            }
        }

        public long SongTimeSamples
        {
            get
            {
                if (!audioSource || !audioSource.clip)
                    return 0;
                if (!IsPlaying || DspTime < _dspStart)
                    return (long)(_clipOffset * audioSource.clip.frequency);
                return (long)(SongTime * audioSource.clip.frequency);
            }
        }

        public double DspTime
        {
            get
            {
                return AudioSettings.dspTime;
            }
        }
        
        #endregion AudioClock
        
        #region MusicPlayer
        public bool IsPlaying { get; private set; }

        /// <summary>
        /// 播放，含暂停后恢复播放的语义
        /// </summary>
        public void Play() 
        {
            if (!audioSource || !source || !source.clip)
            {
                Debug.LogWarning("[Metronome] Conductor 检测到脚本存在未装载资源，请仔细检查 Inspector 中的配置。");
                return;
            }
            
            // 忽略重复播放
            if (IsPlaying)
                return;

            HaltAudio(); // 停止播放器
            IsPlaying = true;
            _dspStart = DspTime + ahead;
            _nextClockCheckDsp = _dspStart + clockCheckInterval;
            EnsureLaneTrackCount();
            
            audioSource.playOnAwake = false;
            audioSource.clip = source.clip;
            audioSource.time = (float)_clipOffset; // 存在一点点折损精度
            audioSource.PlayScheduled(_dspStart);
        }

        public void Stop()
        {
            _lastCheckedTime = 0; // 滑动检查窗口对齐音乐起点 offset = 0
            RelocateLaneTracks(0);
            _clipOffset = 0;
            IsPlaying = false;
            HaltAudio();
        }

        public void Pause()
        {
            if (!IsPlaying)
                return;

            _clipOffset = SongTime; // 记录暂停时的offset
            IsPlaying = false; // 标记未在播，必须在 Halt 前取 SongTime
            HaltAudio();
        }

        public void Seek(float timeSeconds)
        {
            if (!audioSource)
                return;
            
            //Seek 钳制到 clip 长度
            float duration = GetClipDuration();
            if (duration > 0f)
                timeSeconds = Mathf.Clamp(timeSeconds, 0f, duration);

            _lastCheckedTime = timeSeconds;
            RelocateLaneTracks(timeSeconds);

            _clipOffset = timeSeconds;
            HaltAudio();
            if (source != null && source.clip != null)
                audioSource.clip = source.clip;
            audioSource.time = timeSeconds;

            if (IsPlaying)
            {
                _dspStart = DspTime + ahead;
                _nextClockCheckDsp = _dspStart + clockCheckInterval;
                audioSource.PlayScheduled(_dspStart);
            }
        }
        
        #endregion MusicPlayer
        
        #region AudioLatency
        public double calibrationMs = 0; // 外部延迟，后续手动调整
        public AudioLatency GetLatency()
        {
            AudioSettings.GetDSPBufferSize(out var length, out var count);
            int outputRate = AudioSettings.outputSampleRate;
            double dspBufferLatency = outputRate > 0
                ? (double)1000 * length * count / outputRate
                : 0.0;
            AudioLatency latency = new(dspBufferLatency, calibrationMs);
            return latency;
        }
        
        #endregion AudioLatency

        private void Start()
        {
            EnsureLaneTrackCount();
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            // 尾停
            float duration = GetClipDuration();
            if (duration > 0f && DspTime >= _dspStart && SongTime >= duration)
            {
                Stop();
                return;
            }

            // 对表定时器
            if (DspTime >= _dspStart && DspTime >= _nextClockCheckDsp)
            {
                ClockCheck();
                _nextClockCheckDsp = DspTime + clockCheckInterval;
            }
            
            // 按时间激活事件
            ActivateOnLaneEvent();
        }

        private void OnValidate()
        {
            if (audioSource)
                audioSource.playOnAwake = false;

            if (!source || lanes == null)
            {
                return;
            }

            for (int i = 0; i < lanes.Count; i++)
            {
                EventLane lane = lanes[i];
                if (lane && lane.source && !Equals(lane.source, source))
                {
                    Debug.LogWarning(
                        $"[Metronome] EventLane '{lane.name}' references a different MetroSource than this Conductor.",
                        this);
                }
            }
        }

        /// <summary>
        /// 对表调整播放跟踪延迟
        /// </summary>
        public void ClockCheck()
        {
            // 未开声 / 未在播 / 无 clip 时 timeSamples 不可信，禁止对表
            if (!IsPlaying || DspTime < _dspStart || !audioSource || !audioSource.clip || !audioSource.isPlaying)
                return;

            int curSamples = audioSource.timeSamples;
            long drift = Math.Abs(curSamples - SongTimeSamples);
            if (drift > latencyTolerance)
            {
                // 校准播放跟踪（timeSamples 已含 pitch，此处不必再乘）
                double realTime = (double)curSamples / audioSource.clip.frequency;
                _clipOffset = realTime;
                _dspStart = DspTime;
            }
        }
        
        /// <summary>
        /// 只停 audioSource 出声音
        /// </summary>
        private void HaltAudio()
        {
            if (audioSource)
                audioSource.Stop();
        }

        private float GetClipDuration()
        {
            if (audioSource && audioSource.clip)
                return audioSource.clip.length;
            if (source && source.clip)
                return source.clip.length;
            return source ? source.duration : 0f;
        }

        #region SubscribeDelegate

        public delegate void MetroEventHandler(EventLane lane, MetroEvent e);
        
        private Dictionary<string, MetroEventHandler> _byEventId = new Dictionary<string, MetroEventHandler>();
        private Dictionary<string, MetroEventHandler> _byLane = new Dictionary<string, MetroEventHandler>();
        private Dictionary<(string laneId, string eventId), MetroEventHandler> _byLaneEvent = new Dictionary<(string laneId, string eventId), MetroEventHandler>();

        private double _lastCheckedTime;
        private List<int> _laneTracks = new List<int>();
        /// <summary>
        /// 在 Update 内检查 (_lastCheckedTime, currentCheckedTime]，将命中的所有在 Lane 的事件全部 Invoke。
        /// last 只增不减：对表把 SongTime 拽回时本帧空窗口，避免同一事件启动多次。
        /// </summary>
        private void ActivateOnLaneEvent()
        {
            if (lanes == null || lanes.Count == 0)
                return;

            EnsureLaneTrackCount();

            double now = SongTime;
            if (now <= _lastCheckedTime)
                return;

            for (int i = 0; i < lanes.Count; i++)
            {
                EventLane lane = lanes[i];
                if (!lane || lane.events == null)
                    continue;

                int cursor = _laneTracks[i];
                while (cursor < lane.events.Count)
                {
                    MetroEvent e = lane.events[cursor];
                    if (e == null)
                    {
                        cursor++;
                        continue;
                    }

                    if (e.time > now)
                        break;

                    // last < time ≤ now；time ≤ last 的视为已过线（Seek 后跳过）
                    if (e.time > _lastCheckedTime)
                        InvokeLaneEvent(lane, e);

                    cursor++;
                }

                _laneTracks[i] = cursor;
            }

            _lastCheckedTime = now;
        }

        private void InvokeLaneEvent(EventLane lane, MetroEvent e)
        {
            if (_byEventId.TryGetValue(e.eventId, out var byEvent))
                InvokeCopied(byEvent, lane, e);

            if (!string.IsNullOrEmpty(lane.laneId) &&
                _byLane.TryGetValue(lane.laneId, out var byLane))
                InvokeCopied(byLane, lane, e);

            if (!string.IsNullOrEmpty(lane.laneId) &&
                _byLaneEvent.TryGetValue((lane.laneId, e.eventId), out var byLaneEvent))
                InvokeCopied(byLaneEvent, lane, e);
        }

        private static void InvokeCopied(MetroEventHandler handler, EventLane lane, MetroEvent e)
        {
            if (handler == null)
                return;

            MetroEventHandler copy = handler;
            copy(lane, e);
        }

        private void EnsureLaneTrackCount()
        {
            if (lanes == null)
            {
                _laneTracks.Clear();
                return;
            }

            while (_laneTracks.Count < lanes.Count)
                _laneTracks.Add(0);

            if (_laneTracks.Count > lanes.Count)
                _laneTracks.RemoveRange(lanes.Count, _laneTracks.Count - lanes.Count);
        }

        /// <summary>
        /// 将每条 Lane 游标放到第一条 time &gt; t 的事件上（t 上那条不重复火）。
        /// </summary>
        private void RelocateLaneTracks(double t)
        {
            EnsureLaneTrackCount();
            if (lanes == null)
                return;

            for (int i = 0; i < lanes.Count; i++)
            {
                EventLane lane = lanes[i];
                if (!lane || lane.events == null)
                {
                    _laneTracks[i] = 0;
                    continue;
                }

                int cursor = 0;
                while (cursor < lane.events.Count)
                {
                    MetroEvent e = lane.events[cursor];
                    if (e != null && e.time > t)
                        break;
                    cursor++;
                }

                _laneTracks[i] = cursor;
            }
        }
        
        public void Subscribe(string eventId, MetroEventHandler handler)
        {
            if (string.IsNullOrEmpty(eventId) || handler == null) return;
            if (_byEventId.TryGetValue(eventId, out var existing))
                _byEventId[eventId] = existing + handler;
            else
                _byEventId[eventId] = handler;
        }

        public void Unsubscribe(string eventId, MetroEventHandler handler)
        {
            if (string.IsNullOrEmpty(eventId) || handler == null) return;
            if (!_byEventId.TryGetValue(eventId, out var existing)) return;
            existing -= handler;
            if (existing == null) _byEventId.Remove(eventId);
            else _byEventId[eventId] = existing;
        }

        public void Subscribe(string laneId, string eventId, MetroEventHandler handler)
        {
            if (string.IsNullOrEmpty(laneId) || string.IsNullOrEmpty(eventId) || handler == null) return;
            if (_byLaneEvent.TryGetValue((laneId, eventId), out var existing))
                _byLaneEvent[(laneId, eventId)] = existing + handler;
            else 
                _byLaneEvent[(laneId, eventId)] = handler;
        }

        public void Unsubscribe(string laneId, string eventId, MetroEventHandler handler)
        {
            if (string.IsNullOrEmpty(laneId) || string.IsNullOrEmpty(eventId) || handler == null) return;
            if (!_byLaneEvent.TryGetValue((laneId, eventId), out var existing)) return;
            existing -= handler;
            if (existing == null) _byLaneEvent.Remove((laneId, eventId));
            else _byLaneEvent[(laneId, eventId)] = existing;
        }

        public void SubscribeLane(string laneId, MetroEventHandler handler)
        {
            if (string.IsNullOrEmpty(laneId) || handler == null) return;
            if (_byLane.TryGetValue(laneId, out var existing))
                _byLane[laneId] = existing + handler;
            else
                _byLane[laneId] = handler;
        }

        public void UnsubscribeLane(string laneId, MetroEventHandler handler)
        {
            if (string.IsNullOrEmpty(laneId) || handler == null) return;
            if (!_byLane.TryGetValue(laneId, out var existing)) return;
            existing -= handler;
            if (existing == null) _byLane.Remove(laneId);
            else _byLane[laneId] = existing;
        }

        #endregion SubscribeDelegate
    }
}
