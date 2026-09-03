using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace MagicTavern.FrontEngine.Metronome
{
    public class SpectrumTrack : VisualElement
    {
        public new class UxmlFactory : UxmlFactory<SpectrumTrack, UxmlTraits> { }

        public event Action<float> SeekChanged;

        // 频谱数据 (0.0 到 1.0 的归一化浮点数组)
        private float[] _spectrumData;
        
        // 播放进度 (0.0 到 1.0)
        private float _playbackProgress = 0f;
        
        // 缩放系数（每秒对应多少像素）
        private float _pixelsPerSecond = 100f;
        private float _totalDuration = 0f;

        public SpectrumTrack()
        {
            AddToClassList("spectrum-track");
            
            pickingMode = PickingMode.Position;
            generateVisualContent += OnGenerateVisualContent;
            
            RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            RegisterCallback<ClickEvent>(OnClicked);
        }

        public void InitData(float[] data, float duration)
        {
            _spectrumData = data;
            _totalDuration = duration;
            style.flexShrink = 0;
            style.width = _totalDuration * _pixelsPerSecond;
            MarkDirtyRepaint();
        }

        public void UpdateProgress(float progress)
        {
            _playbackProgress = progress;
            MarkDirtyRepaint();
        }

        public void SetSeekSeconds(float time)
        {
            if (_totalDuration <= 0f)
            {
                UpdateProgress(0f);
                return;
            }

            time = Mathf.Clamp(time, 0f, _totalDuration);
            UpdateProgress(time / _totalDuration);
        }

        private void OnClicked(ClickEvent evt)
        {
            MoveProgressLine(evt);
        }

        private void MoveProgressLine(ClickEvent evt)
        {
            if (evt.target != this) return;
            
            float time = evt.localPosition.x / _pixelsPerSecond;
            time = Mathf.Clamp(time, 0f, _totalDuration);
            UpdateProgress(_totalDuration > 0f ? time / _totalDuration : 0f);
            SeekChanged?.Invoke(time);
        }

        private void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            if (_spectrumData == null || _spectrumData.Length == 0) return;

            var painter = mgc.painter2D;
            float width = resolvedStyle.width;
            float height = resolvedStyle.height;
            if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f || height <= 0f)
            {
                return;
            }
            float centerY = height / 2f; // 垂直居中基准线

            // 1. 绘制频谱 (上下对称)
            painter.strokeColor = new Color(0.2f, 0.6f, 1.0f, 0.8f);
            painter.lineWidth = 2f;
            painter.BeginPath();
            
            float stepX = width / _spectrumData.Length;
            for (int i = 0; i < _spectrumData.Length; i++)
            {
                float x = i * stepX;
                // 振幅映射到高度
                float amplitude = _spectrumData[i] * (height / 2f); 
                
                // 上半部分和下半部分
                painter.MoveTo(new Vector2(x, centerY - amplitude));
                painter.LineTo(new Vector2(x, centerY + amplitude));
            }
            painter.Stroke();

            // 2. 绘制小节线 (假设每 4 秒一个小节)
            painter.strokeColor = new Color(1f, 1f, 1f, 0.2f);
            painter.lineWidth = 1f;
            painter.BeginPath();
            int measures = Mathf.FloorToInt(_totalDuration / 4f);
            for (int i = 0; i <= measures; i++)
            {
                float x = i * 4f * _pixelsPerSecond;
                painter.MoveTo(new Vector2(x, 0));
                painter.LineTo(new Vector2(x, height));
            }
            painter.Stroke();

            // 3. 绘制播放进度竖线
            float progressX = width * _playbackProgress;
            painter.strokeColor = Color.red;
            painter.lineWidth = 2f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(progressX, 0));
            painter.LineTo(new Vector2(progressX, height));
            painter.Stroke();
        }

        // 4. 动态添加可携带 Action 的控件
        public void AddActionControl(float timeInSeconds, System.Action onClick)
        {
            Button actionBtn = new Button(onClick);
            actionBtn.AddToClassList("action-marker");
            
            // 将时间转换为 X 轴像素坐标并绝对定位
            float xPos = timeInSeconds * _pixelsPerSecond;
            actionBtn.style.left = xPos - 10; // 减去控件宽度的一半以居中对齐
            
            this.Add(actionBtn); // 作为子节点添加
        }
    }
}