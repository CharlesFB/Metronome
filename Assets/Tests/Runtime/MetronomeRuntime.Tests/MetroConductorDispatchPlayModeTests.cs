using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using MagicTavern.FrontEngine.Metronome;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace MagicTavern.FrontEngine.Metronome.Tests
{
    public class MetroConductorDispatchPlayModeTests
    {
        private const string ClipPath = "Assets/Runtime/Clips/MusicTest.wav";
        private const float EventTime = 0.4f;

        private GameObject _go;
        private AudioSource _audio;
        private MetroSource _source;
        private EventLane _lane;
        private MetroConductor _conductor;
        private AudioClip _clip;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath);
            Assert.IsNotNull(_clip, $"Missing test clip at {ClipPath}");

            if (!_clip.LoadAudioData())
                Assert.Fail("Failed to start loading MusicTest.wav");

            while (_clip.loadState == AudioDataLoadState.Loading)
                yield return null;

            Assert.AreEqual(AudioDataLoadState.Loaded, _clip.loadState, "MusicTest.wav did not load");

            _go = new GameObject("MetroConductorDispatchTest");
            _audio = _go.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _conductor = _go.AddComponent<MetroConductor>();
            _conductor.ahead = 0.08f;

            _source = ScriptableObject.CreateInstance<MetroSource>();
            _source.clip = _clip;
            _source.duration = _clip.length;

            _lane = ScriptableObject.CreateInstance<EventLane>();
            _lane.laneId = "tap";
            _lane.source = _source;
            _lane.AddEvent(EventTime, "tap", snap: false, payload: "dispatch-test");

            Inject(_conductor, _audio, _source, _lane);
        }

        [TearDown]
        public void TearDown()
        {
            if (_conductor != null && _conductor.IsPlaying)
                _conductor.Stop();

            if (_go != null)
                Object.DestroyImmediate(_go);
            if (_source != null)
                Object.DestroyImmediate(_source);
            if (_lane != null)
                Object.DestroyImmediate(_lane);
        }

        // [UnityTest]
        // public IEnumerator Dispatch_WhenSongTimePassesEvent_FiresOnce()
        // {
        //     int fires = 0;
        //     void OnTap(EventLane lane, MetroEvent e)
        //     {
        //         fires++;
        //         Debug.Log(
        //             $"[MetronomeTest] FIRE #{fires} eventId={e.eventId} eventTime={e.time:F3} " +
        //             $"songTime={_conductor.SongTime:F3} lane={lane.laneId} payload={e.payload}");
        //     }
        //
        //     _conductor.Subscribe("tap", OnTap);
        //     Debug.Log(
        //         $"[MetronomeTest] Play ahead={_conductor.ahead:F3} eventTime={EventTime:F3} " +
        //         $"lanes={_conductor.Lanes.Count} events={_conductor.Lanes[0].events.Count}");
        //     _conductor.Play();
        //
        //     double lastLogged = -1d;
        //     double wait = _conductor.ahead + EventTime + 0.35;
        //     double start = AudioSettings.dspTime;
        //     while (AudioSettings.dspTime - start < wait)
        //     {
        //         double songTime = _conductor.SongTime;
        //         if (songTime - lastLogged >= 0.1)
        //         {
        //             Debug.Log(
        //                 $"[MetronomeTest] progress songTime={songTime:F3} dspWait={AudioSettings.dspTime - start:F3} " +
        //                 $"fires={fires} playing={_conductor.IsPlaying} lanes={_conductor.Lanes.Count}");
        //             lastLogged = songTime;
        //         }
        //
        //         yield return null;
        //     }
        //
        //     Debug.Log($"[MetronomeTest] done songTime={_conductor.SongTime:F3} fires={fires}");
        //     Assert.AreEqual(1, fires, "Event should fire exactly once when SongTime crosses it");
        //     Assert.Greater(_conductor.SongTime, EventTime);
        //     _conductor.Unsubscribe("tap", OnTap);
        // }

        [UnityTest]
        public IEnumerator Dispatch_SeekPastEvent_DoesNotFireThatEvent()
        {
            int fires = 0;
            void OnTap(EventLane lane, MetroEvent e)
            {
                fires++;
                Debug.Log(
                    $"[MetronomeTest] FIRE #{fires} eventTime={e.time:F3} songTime={_conductor.SongTime:F3}");
            }

            _conductor.Subscribe("tap", OnTap);
            Debug.Log("[MetronomeTest] Seek to 1.0 (past 0.4 event) then Play");
            _conductor.Seek(1f);
            _conductor.Play();

            yield return WaitDsp(_conductor.ahead + 0.35);

            Debug.Log($"[MetronomeTest] after seek-play songTime={_conductor.SongTime:F3} fires={fires}");
            Assert.AreEqual(0, fires);
            Assert.Greater(_conductor.SongTime, 0.9);
            _conductor.Unsubscribe("tap", OnTap);
        }

        private static void Inject(
            MetroConductor conductor, AudioSource audio, MetroSource source, EventLane lane)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo audioField = typeof(MetroConductor).GetField("audioSource", flags);
            FieldInfo sourceField = typeof(MetroConductor).GetField("source", flags);
            FieldInfo lanesField = typeof(MetroConductor).GetField("lanes", flags);
            Assert.IsNotNull(audioField);
            Assert.IsNotNull(sourceField);
            Assert.IsNotNull(lanesField);
            audioField.SetValue(conductor, audio);
            sourceField.SetValue(conductor, source);
            lanesField.SetValue(conductor, new List<EventLane> { lane });
        }

        private static IEnumerator WaitDsp(double seconds)
        {
            double start = AudioSettings.dspTime;
            while (AudioSettings.dspTime - start < seconds)
                yield return null;
        }
    }
}
