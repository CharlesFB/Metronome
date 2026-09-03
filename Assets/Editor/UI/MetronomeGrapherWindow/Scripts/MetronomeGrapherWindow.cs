using System.Collections.Generic;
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
    
    private List<EventLane> _laneSlots = new List<EventLane> { null };
    private ListView _lvLanes;
    private MetroSource _source = null;
    
    private ObjectField _sourceField;
    
    private EventLane _currentLane = null;
    private MetroEvent _selectedEvent = null;
    private double _seekSeconds = 0;

    private AudioClip _clip = null;

    [MenuItem("MetronomeTest/Metronome Grapher")]
    public static void ShowExample()
    {
        MetronomeGrapherWindow wnd = GetWindow<MetronomeGrapherWindow>();
        wnd.titleContent = new GUIContent("MetronomeGrapherWindow");
        wnd.minSize = new Vector2(1000, 600);
    }
    
    public void ShowMetronomeTimeline(MetroSource source)
    {
        MetronomeGrapherWindow wnd = GetWindow<MetronomeGrapherWindow>();
        wnd.titleContent = new GUIContent("MetronomeGrapherWindow");
        wnd.minSize = new Vector2(1000, 600);
        
        _source = source;
        _source.AnalyzeFromClip();
        _clip = source?.clip;
    }

    public void CreateGUI()
    {
        VisualElement rt = rootVisualElement;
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
    }

    private void GenerateSampleTrack(VisualElement root)
    {
        var track = root.Q<SpectrumTrack>("spectrumTrack");
        if (track == null)
        {
            var scrollView = root.Q<ScrollView>("svSpectrumWindow");
            track = new SpectrumTrack();
            scrollView.Add(track);
        }

        track.InitData(CreatePlaceholderSpectrum(PLACEHOLDER_SAMPLE_COUNT), PLACEHOLDER_DURATION_SECONDS);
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
        if (_source != null)
        {
            _sourceField.SetValueWithoutNotify(_source);
            _sourceField.SetEnabled(false);
        }
        else
            _sourceField.RegisterValueChangedCallback(OnFieldChanged);
        sourceContainer.Add(_sourceField);
    }

    private void OnFieldChanged(ChangeEvent<UnityEngine.Object> evt)
    {
        _source = (MetroSource)evt.newValue;
        SetupSpectrum(rootVisualElement);
    }

    private void SetupSpectrum(VisualElement root)
    {
        // 装填频谱
        
        // 计算BPM并填入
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

        bool ok = lane.source == _source && !_laneSlots.Contains(lane);
        if (!ok)
        {
            Debug.LogWarning("[Metronome] Lane 必须引用当前 Source，且不能重复。");
            _lvLanes.RefreshItem(index); // 仍按 slots[index]==null 显示
            return;
        }

        _laneSlots[index] = lane;
        if (_laneSlots[_laneSlots.Count - 1] != null)
            _laneSlots.Add(null);
        _lvLanes.Rebuild();
    }

    private void OnLaneRemoved(int index)
    {
        if (_laneSlots[index] == null) return;
        _laneSlots.RemoveAt(index);
        if (_laneSlots.Count == 0 || _laneSlots[_laneSlots.Count - 1] != null)
            _laneSlots.Add(null);
        _lvLanes.Rebuild();
    }

    private void OnLaneSelectionChanged(IEnumerable<object> selected)
    {
        // ListView 的 selectedIndex 对应 _laneSlots
        int i = _lvLanes.selectedIndex;
        if (i < 0 || _laneSlots[i] == null) return;
        
        _currentLane = _laneSlots[i]; 
    }

    private void RefreshEventInfo()
    {
        if (_currentLane == null) return;
        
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
