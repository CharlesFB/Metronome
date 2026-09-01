using MagicTavern.FrontEngine.Metronome;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class MetronomeGrapherWindow : EditorWindow
{
    private const float PlaceholderDurationSeconds = 20f;
    private const int PlaceholderSampleCount = 800;

    [SerializeField]
    private VisualTreeAsset metronomeWindow = default;

    [MenuItem("MetronomeTest/Metronome Grapher")]
    public static void ShowExample()
    {
        MetronomeGrapherWindow wnd = GetWindow<MetronomeGrapherWindow>();
        wnd.titleContent = new GUIContent("MetronomeGrapherWindow");
        wnd.minSize = new Vector2(800, 600);
    }

    public void CreateGUI()
    {
        VisualElement rt = rootVisualElement;
        var root = metronomeWindow.CloneTree();
        root.StretchToParentSize();
        rt.Add(root);

        var track = root.Q<SpectrumTrack>("spectrumTrack");
        if (track == null)
        {
            var scrollView = root.Q<ScrollView>("svSpectrumWindow");
            track = new SpectrumTrack();
            scrollView.Add(track);
        }

        track.InitData(CreatePlaceholderSpectrum(PlaceholderSampleCount), PlaceholderDurationSeconds);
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
