using System;
using System.Collections.Generic;
using System.Globalization;
using MagicTavern.FrontEngine.Metronome;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class MetronomeGrapherWindow : EditorWindow
{
    private const float PLACEHOLDER_DURATION_SECONDS = 20f;
    private const int PLACEHOLDER_SAMPLE_COUNT = 800;

    [SerializeField] private VisualTreeAsset metronomeWindow = default;
    [SerializeField] private VisualTreeAsset laneItemUxml; 
    [SerializeField] private VisualTreeAsset EventItemUxml;

    [SerializeField] private MetroSource _source;
    [SerializeField] private bool _sourceLocked;

    private List<EventLane> _laneSlots = new List<EventLane> { null };
    private ListView _lvLanes;
    private ListView _lvEvents;
    private VisualElement _eventRow;

    private ObjectField _sourceField;
    private SpectrumTrack _track;
    
    private Button _btnDeleteEvent;
    private Button _btnApplyChange;
    private TextField _tfIndex;
    private TextField _tfEventId;
    private TextField _tfTime;
    private TextField _tfPayload;
    
    private TextField _tfSeek;
    private TextField _tfDuration;
    private TextField _tfBpm;
    private TextField _tfOffset;
    private Button _btnAddEvent;

    private EventLane _currentLane = null;
    private MetroEvent _selectedEvent = null;
    private double _seekSeconds = 0;
    private bool _applyingEventInfo;

    private AudioClip _clip = null;

    [MenuItem("MetronomeTest/Metronome Grapher")]
    public static void ShowExample()
    {
        MetronomeGrapherWindow wnd = GetWindow<MetronomeGrapherWindow>();
        wnd.titleContent = new GUIContent("MetronomeGrapherWindow");
        wnd.minSize = new Vector2(1000, 600);
    }
    
    public static void ShowMetronomeTimeline(MetroSource source)
    {
        MetronomeGrapherWindow wnd = GetWindow<MetronomeGrapherWindow>();
        wnd.titleContent = new GUIContent("MetronomeGrapherWindow");
        wnd.minSize = new Vector2(1000, 600);
        wnd.BindSource(source, lockField: true);
    }

    public void CreateGUI()
    {
        VisualElement rt = rootVisualElement;
        rt.Clear();
        var root = metronomeWindow.CloneTree();
        root.StretchToParentSize();
        rt.Add(root);
        
        InitializeWindow();
    }

    private void InitializeWindow()
    {
        GenerateSampleTrack(rootVisualElement);
        SetupSourceField(rootVisualElement);
        SetupSpectrum(rootVisualElement);
        SetupLaneList(rootVisualElement);
        SetupEventList(rootVisualElement);
        ApplySourceToField();
    }

    private void BindSource(MetroSource source, bool lockField)
    {
        bool sourceChanged = _source != source;
        _source = source;
        _sourceLocked = lockField && source != null;

        if (sourceChanged)
            ResetLaneSlots();

        ApplySourceToField();
        if (rootVisualElement != null)
            SetupSpectrum(rootVisualElement);
    }

    private void ApplySourceToField()
    {
        if (_sourceField == null) return;

        _sourceField.SetValueWithoutNotify(_source);
        _sourceField.SetEnabled(!_sourceLocked);
    }

    private void ResetLaneSlots()
    {
        _laneSlots.Clear();
        _laneSlots.Add(null);
        _currentLane = null;
        _selectedEvent = null;
        if (_lvLanes == null) return;

        _lvLanes.itemsSource = _laneSlots;
        _lvLanes.Rebuild();
        _lvLanes.ClearSelection();
        RefreshEventList();
    }

    private void GenerateSampleTrack(VisualElement root)
    {
        _track = root.Q<SpectrumTrack>("spectrumTrack");
        if (_track == null)
        {
            var scrollView = root.Q<ScrollView>("svSpectrumWindow");
            _track = new SpectrumTrack();
            scrollView.Add(_track);
        }

        _track.SeekChanged += OnSpectrumSeek;
        _track.InitData(CreatePlaceholderSpectrum(PLACEHOLDER_SAMPLE_COUNT), PLACEHOLDER_DURATION_SECONDS);
        _track.SetSeekSeconds((float)_seekSeconds);
    }

    private void SetupSourceField(VisualElement root)
    {
        var sourceContainer = root.Q<VisualElement>("SourceContainer");
        _sourceField = new ObjectField
        {
            objectType = typeof(MetroSource),
            allowSceneObjects = false
        };
        _sourceField.style.fontSize = 14;
        _sourceField.style.unityTextAlign = TextAnchor.MiddleCenter;
        _sourceField.style.maxWidth = 200;
        _sourceField.style.overflow = Overflow.Hidden;
        _sourceField.style.textOverflow = TextOverflow.Ellipsis;
        _sourceField.RegisterValueChangedCallback(OnFieldChanged);
        sourceContainer.Add(_sourceField);
    }

    private void OnFieldChanged(ChangeEvent<UnityEngine.Object> evt)
    {
        BindSource(evt.newValue as MetroSource, lockField: false);
    }

    private void SetupSpectrum(VisualElement root)
    {
        if (_tfBpm == null)
        {
            _tfBpm = root.Q<TextField>("tfBpm");
            _tfOffset = root.Q<TextField>("tfOffset");
            _tfDuration = root.Q<TextField>("tfDuration");
        }
        if (_track == null) return;
        if (_source == null)
        {
            _clip = null;
            _track.InitData(Array.Empty<float>(), 0f);
            FillSpectrumInfo(0f, 0f, 0f);
            return;
        }
        _clip = _source.clip;
        if (_clip != null)
        {
            Undo.RecordObject(_source, "Analyze MetroSource");
            _source.AnalyzeFromClip();
            EditorUtility.SetDirty(_source);
            int bins = Mathf.Clamp(Mathf.RoundToInt(_clip.length * 100f), 256, 8192);
            _track.InitData(AudioClipUtils.GetClipEnvelope(_clip, bins), _clip.length);
        }
        else
        {
            float duration = _source.duration > 0f ? _source.duration : 0f;
            _track.InitData(Array.Empty<float>(), duration);
        }
        _track.SetSeekSeconds((float)_seekSeconds);
        FillSpectrumInfo(_source.bpm, _source.beatOffset, _source.duration);
    }
    private void FillSpectrumInfo(float bpm, float offset, float duration)
    {
        _tfBpm?.SetValueWithoutNotify(bpm.ToString("0.##", CultureInfo.InvariantCulture));
        _tfOffset?.SetValueWithoutNotify(offset.ToString("0.###", CultureInfo.InvariantCulture));
        _tfDuration?.SetValueWithoutNotify(FormatDuration(duration));
    }
    private static string FormatDuration(float seconds)
    {
        if (seconds <= 0f)
        {
            return "0:00 (0 ms)";
        }
        int ms = Mathf.RoundToInt(seconds * 1000f);
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60}:{total % 60:D2} ({ms} ms)";
    }

    private void SetupLaneList(VisualElement root)
    {
        _lvLanes = root.Q<ListView>("lvLaneContainer");
        _lvLanes.fixedItemHeight = 30;
        _lvLanes.selectionType = SelectionType.Single;
        _lvLanes.makeItem = () =>
        {
            var item = new LaneItem(laneItemUxml);
            item.LaneAssigned += OnLaneAssigned;
            item.LaneRemoved += OnLaneRemoved;
            return item;
        };
        _lvLanes.bindItem = (ve, i) => ((LaneItem)ve).Bind(_laneSlots[i], i);
        _lvLanes.itemsSource = _laneSlots;
        _lvLanes.selectionChanged += OnLaneSelectionChanged;
    }

    private void OnLaneAssigned(int index, EventLane lane)
    {
        if (lane == null) return;

        if (!_source)
        {
            Debug.LogWarning("[Metronome] 请先指定 MetroSource。");
            _lvLanes.RefreshItem(index);
            return;
        }

        if (lane.source != _source)
        {
            Debug.LogWarning("[Metronome] Lane 必须引用当前 Source。");
            _lvLanes.RefreshItem(index);
            return;
        }

        if (_laneSlots.Contains(lane))
        {
            Debug.LogWarning("[Metronome] 该 Lane 已在列表中。");
            _lvLanes.RefreshItem(index);
            return;
        }

        _laneSlots[index] = lane;
        if (_laneSlots[_laneSlots.Count - 1] != null)
            _laneSlots.Add(null);
        _lvLanes.Rebuild();
        _lvLanes.selectedIndex = index;
        SyncCurrentLaneFromList();
    }

    private void OnLaneRemoved(int index)
    {
        if (_laneSlots[index] == null) return;

        EventLane removed = _laneSlots[index];
        _laneSlots.RemoveAt(index);
        if (_laneSlots.Count == 0 || _laneSlots[_laneSlots.Count - 1] != null)
            _laneSlots.Add(null);

        if (_currentLane == removed)
        {
            _currentLane = null;
            _selectedEvent = null;
        }

        _lvLanes.Rebuild();
        SyncCurrentLaneFromList();
    }

    private void OnLaneSelectionChanged(IEnumerable<object> selected)
    {
        SyncCurrentLaneFromList();
    }

    private void SyncCurrentLaneFromList()
    {
        int i = _lvLanes.selectedIndex;
        if (i < 0 || i >= _laneSlots.Count || _laneSlots[i] == null)
        {
            _currentLane = null;
            _selectedEvent = null;
            RefreshEventList();
            return;
        }

        if (_currentLane != _laneSlots[i])
        {
            _currentLane = _laneSlots[i];
            _selectedEvent = null;
        }

        RefreshEventList();
    }

    private void SetupEventList(VisualElement root)
    {
        _lvEvents = root.Q<ListView>("lvEventContainer");
        _lvEvents.selectionType = SelectionType.None;
        _lvEvents.showBoundCollectionSize = false;

        var scroll = _lvEvents.Q<ScrollView>();
        scroll.mode = ScrollViewMode.Horizontal;
        _eventRow = scroll.contentContainer;
        _eventRow.style.flexDirection = FlexDirection.Row;
        _eventRow.style.flexGrow = 1;
        _eventRow.style.height = Length.Percent(100);
        _eventRow.style.alignItems = Align.Stretch;

        _tfIndex = root.Q<TextField>("tfIndex");
        _tfEventId = root.Q<TextField>("tfEventId");
        _tfTime = root.Q<TextField>("tfTime");
        _tfPayload = root.Q<TextField>("tfPayload");
        _tfSeek = root.Q<TextField>("tfSeek");
        _btnAddEvent = root.Q<Button>("btnAddEvent");
        _btnApplyChange =  root.Q<Button>("btnApply");
        _btnDeleteEvent = root.Q<Button>("btnDeleteEvent");

        _tfEventId.pickingMode = PickingMode.Position;
        _tfTime.pickingMode = PickingMode.Position;
        _tfPayload.pickingMode = PickingMode.Position;
        _tfSeek.pickingMode = PickingMode.Position;

        _tfEventId.RegisterValueChangedCallback(OnEventFieldChanged);
        _tfTime.RegisterValueChangedCallback(OnEventFieldChanged);
        _tfPayload.RegisterValueChangedCallback(OnEventFieldChanged);
        _tfSeek.SetValueWithoutNotify(_seekSeconds.ToString("0.###", CultureInfo.InvariantCulture));
        _tfSeek.RegisterValueChangedCallback(OnSeekFieldChanged);
        _btnAddEvent.clicked += AddEvent;
        _btnApplyChange.clicked += ApplyEventChange;
        _btnApplyChange.SetEnabled(false);
        _btnDeleteEvent.clicked += DeleteEvent;
        RefreshEventList();
    }

    private void RefreshEventList()
    {
        if (_eventRow == null) return;

        _eventRow.Clear();
        if (_currentLane != null && _currentLane.events != null)
        {
            bool stillSelected = false;
            foreach (var metroEvent in _currentLane.events)
            {
                var item = new EventItem(EventItemUxml);
                item.Bind(metroEvent);
                item.SetSelected(metroEvent == _selectedEvent);
                item.Clicked += OnEventItemClicked;
                _eventRow.Add(item);
                if (metroEvent == _selectedEvent)
                    stillSelected = true;
            }

            if (!stillSelected)
                _selectedEvent = null;
        }
        else
        {
            _selectedEvent = null;
        }

        RefreshEventInfo();
        if (_btnAddEvent != null)
            _btnAddEvent.SetEnabled(_currentLane != null);
    }

    private void OnEventItemClicked(EventItem item)
    {
        _selectedEvent = item.Event;
        foreach (var child in _eventRow.Children())
        {
            if (child is EventItem eventItem)
                eventItem.SetSelected(eventItem.Event == _selectedEvent);
        }

        RefreshEventInfo();
    }

    private void AddEvent()
    {
        if (_currentLane == null)
        {
            Debug.LogWarning("[Metronome] 请先选中一条 EventLane。");
            return;
        }

        SyncSeekFromField();
        string eventId = string.IsNullOrWhiteSpace(_currentLane.laneId) ? "event" : _currentLane.laneId;

        Undo.RecordObject(_currentLane, "Add MetroEvent");
        _selectedEvent = _currentLane.AddEvent((float)_seekSeconds, eventId);
        EditorUtility.SetDirty(_currentLane);
        RefreshEventList();
    }

    private void DeleteEvent()
    {
        if (_currentLane == null || _selectedEvent == null)
        {
            Debug.LogWarning("[Metronome] 请先选中一个事件。");
            return;
        }

        Undo.RecordObject(_currentLane, "Delete MetroEvent");
        _currentLane.RemoveEvent(_selectedEvent);
        EditorUtility.SetDirty(_currentLane);
        _selectedEvent = null;
        RefreshEventList();
    }

    private void RefreshEventInfo()
    {
        if (_tfIndex == null) return;

        _applyingEventInfo = true;
        if (_selectedEvent == null)
        {
            _tfIndex.SetValueWithoutNotify(string.Empty);
            _tfEventId.SetValueWithoutNotify(string.Empty);
            _tfTime.SetValueWithoutNotify(string.Empty);
            _tfPayload.SetValueWithoutNotify(string.Empty);
        }
        else
        {
            _tfIndex.SetValueWithoutNotify(_selectedEvent.index.ToString());
            _tfEventId.SetValueWithoutNotify(_selectedEvent.eventId ?? string.Empty);
            _tfTime.SetValueWithoutNotify(_selectedEvent.time.ToString("0.###", CultureInfo.InvariantCulture));
            _tfPayload.SetValueWithoutNotify(_selectedEvent.payload ?? string.Empty);
        }

        _applyingEventInfo = false;
        _btnDeleteEvent?.SetEnabled(_selectedEvent != null && _currentLane != null);
    }

    private void OnEventFieldChanged(ChangeEvent<string> evt)
    {
        if (_applyingEventInfo || _selectedEvent == null || _currentLane == null)
            return;
        if (_btnApplyChange != null)
        {
            _btnApplyChange.SetEnabled(true);   
        }
    }
    
    private void ApplyEventChange()
    {
        if (_applyingEventInfo || _selectedEvent == null || _currentLane == null)
            return;
        _btnApplyChange.SetEnabled(false);
        Undo.RecordObject(_currentLane, "Edit MetroEvent");
        _selectedEvent.eventId = _tfEventId.value;
        _selectedEvent.payload = _tfPayload.value;
        if (float.TryParse(_tfTime.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float time))
            _selectedEvent.time = Mathf.Max(0f, time);

        _currentLane.Renumber();
        EditorUtility.SetDirty(_currentLane);
        RefreshEventList();
    }

    private void OnSeekFieldChanged(ChangeEvent<string> evt)
    {
        if (!float.TryParse(evt.newValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float time))
            return;

        _seekSeconds = Mathf.Max(0f, time);
        _track?.SetSeekSeconds((float)_seekSeconds);
    }

    private void OnSpectrumSeek(float time)
    {
        _seekSeconds = time;
        _tfSeek?.SetValueWithoutNotify(time.ToString("0.###", CultureInfo.InvariantCulture));
    }

    private void SyncSeekFromField()
    {
        if (_tfSeek == null) return;
        if (float.TryParse(_tfSeek.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float time))
            _seekSeconds = Mathf.Max(0f, time);
    }

    private static float[] CreatePlaceholderSpectrum(int sampleCount)
    {
        var data = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleCount;
            float beat = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 16f));
            float envelope = 0.4f + 0.6f * Mathf.Sin(t * Mathf.PI);
            data[i] = beat * envelope;
        }

        return data;
    }
}
