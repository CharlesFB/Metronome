using System;
using MagicTavern.FrontEngine.Metronome;
using UnityEngine.UIElements;

public class EventItem : VisualElement
{
    private readonly Label _lbIndex;

    public MetroEvent Event { get; private set; }

    public event Action<EventItem> Clicked;

    public EventItem(VisualTreeAsset uxml)
    {
        var root = uxml.CloneTree();
        Add(root);
        style.flexGrow = 0;
        style.flexShrink = 0;
        style.width = 50;
        style.minWidth = 50;
        style.height = Length.Percent(100);

        root.style.flexGrow = 1;
        root.style.height = Length.Percent(100);

        var column = root.Q<VisualElement>("EventItem");
        column.style.flexGrow = 1;
        column.style.height = Length.Percent(100);

        _lbIndex = root.Q<Label>("lbIndex");
        pickingMode = PickingMode.Position;
        RegisterCallback<ClickEvent>(OnClicked);
    }

    public void Bind(MetroEvent e)
    {
        Event = e;
        _lbIndex.text = e != null ? e.index.ToString() : "-";
        tooltip = e != null ? $"{e.eventId}  {e.time:0.###}s" : "";
    }

    public void SetSelected(bool selected)
    {
        EnableInClassList("event-item--selected", selected);
    }

    private void OnClicked(ClickEvent evt)
    {
        evt.StopPropagation();
        Clicked?.Invoke(this);
    }
}
