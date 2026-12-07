using System.Collections.Generic;
using AlgoXR.Algorithms;
using AlgoXR.Core;
using TMPro;
using UnityEngine;

namespace AlgoXR.Rendering
{
    /// <summary>
    /// Draws continuous geometry on top of the voxels: ideal lines, clipping windows
    /// and text labels (region codes). Uses small pools of LineRenderers / TextMeshPro
    /// objects that are reused, never destroyed, while stepping.
    /// </summary>
    public sealed class GridOverlay
    {
        private const float LineLift = 1.1f;   // in cell widths above the board
        private const float LabelLift = 1.8f;
        private const float LabelOffset = 0.9f;

        private readonly Transform _root;
        private readonly AppConfig _config;
        private readonly List<LineRenderer> _lines = new List<LineRenderer>();
        private readonly List<TextMeshPro> _labels = new List<TextMeshPro>();
        private List<OverlayLine> _currentLines;
        private List<OverlayLabel> _currentLabels;
        private int _size = 1;

        public GridOverlay(Transform gridTransform, AppConfig config)
        {
            _config = config;
            _root = new GameObject("Overlay").transform;
            _root.SetParent(gridTransform, false);
        }

        public void Show(List<OverlayLine> lines, List<OverlayLabel> labels, int gridSize)
        {
            _currentLines = lines;
            _currentLabels = labels;
            _size = gridSize;
            Refresh();
        }

        /// <summary>Re-applies widths (needed when the board is rescaled, e.g. AR pinch).</summary>
        public void Refresh()
        {
            float cell = 1f / _size;
            float worldScale = _root.lossyScale.x;
            int lineCount = _currentLines?.Count ?? 0;
            for (int i = 0; i < lineCount; i++)
            {
                LineRenderer lr = GetLine(i);
                OverlayLine line = _currentLines[i];
                Color color = _config.StyleFor(line.tag).color;
                lr.startColor = color;
                lr.endColor = color;
                lr.widthMultiplier = _config.overlayLineWidth * cell * worldScale;
                lr.SetPosition(0, ToLocal(line.from, LineLift * cell));
                lr.SetPosition(1, ToLocal(line.to, LineLift * cell));
                lr.gameObject.SetActive(true);
            }
            for (int i = lineCount; i < _lines.Count; i++)
            {
                _lines[i].gameObject.SetActive(false);
            }

            int labelCount = _currentLabels?.Count ?? 0;
            for (int i = 0; i < labelCount; i++)
            {
                TextMeshPro t = GetLabel(i);
                OverlayLabel label = _currentLabels[i];
                t.text = label.text;
                t.color = _config.StyleFor(label.tag).color;
                // TextMeshPro: font size 10 ≈ 1 unit tall in local space.
                t.fontSize = _config.labelSize * cell * 10f;
                t.transform.localPosition = ToLocal(label.position + new Vector2(0f, LabelOffset), LabelLift * cell);
                t.gameObject.SetActive(true);
            }
            for (int i = labelCount; i < _labels.Count; i++)
            {
                _labels[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Turns labels to face the viewer (call from LateUpdate).</summary>
        public void Billboard(Camera viewer)
        {
            if (viewer == null) return;
            foreach (TextMeshPro t in _labels)
            {
                if (t.gameObject.activeSelf)
                {
                    t.transform.rotation = Quaternion.LookRotation(t.transform.position - viewer.transform.position, viewer.transform.up);
                }
            }
        }

        private Vector3 ToLocal(Vector2 gridPoint, float lift)
        {
            float cell = 1f / _size;
            return new Vector3((gridPoint.x + 0.5f) * cell - 0.5f, lift, (gridPoint.y + 0.5f) * cell - 0.5f);
        }

        private LineRenderer GetLine(int i)
        {
            while (_lines.Count <= i)
            {
                var go = new GameObject("Line " + _lines.Count);
                go.transform.SetParent(_root, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.positionCount = 2;
                lr.numCapVertices = 2;
                lr.sharedMaterial = _config.overlayMaterial;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.alignment = LineAlignment.View;
                _lines.Add(lr);
            }
            return _lines[i];
        }

        private TextMeshPro GetLabel(int i)
        {
            while (_labels.Count <= i)
            {
                var go = new GameObject("Label " + _labels.Count);
                go.transform.SetParent(_root, false);
                var t = go.AddComponent<TextMeshPro>();
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.fontStyle = FontStyles.Bold;
                t.outlineWidth = 0.2f;
                t.rectTransform.sizeDelta = new Vector2(4f, 1f);
                _labels.Add(t);
            }
            return _labels[i];
        }
    }
}
