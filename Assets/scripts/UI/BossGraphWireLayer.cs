using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public struct BossGraphWireVisual
{
    public Vector2 Start;
    public Vector2 End;
    public Color WireColor;
    public float Thickness;
}

[RequireComponent(typeof(CanvasRenderer))]
public class BossGraphWireLayer : MaskableGraphic
{
    private const int CurveSegments = 20;
    private const float ArrowLength = 12f;
    private const float ArrowHalfWidth = 6.5f;
    private const float PositionEpsilonSq = 0.04f;

    private Texture _wireTexture;
    private readonly List<BossGraphWireVisual> _wires = new List<BossGraphWireVisual>();
    private bool _hasPreviewWire;
    private BossGraphWireVisual _previewWire;

    public int WireCount
    {
        get { return _wires.Count; }
    }

    public override Texture mainTexture
    {
        get
        {
            if (_wireTexture != null)
            {
                return _wireTexture;
            }
            return base.mainTexture;
        }
    }

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    public void SetWireTexture(Texture wireTexture)
    {
        if (_wireTexture == wireTexture)
        {
            return;
        }
        _wireTexture = wireTexture;
        SetMaterialDirty();
    }

    public bool TryGetWire(int index, out BossGraphWireVisual wire)
    {
        if (index >= 0 && index < _wires.Count)
        {
            wire = _wires[index];
            return true;
        }
        wire = default(BossGraphWireVisual);
        return false;
    }

    public void ClearWires()
    {
        _wires.Clear();
    }

    public void AddWire(Vector2 start, Vector2 end, Color wireColor, float thickness)
    {
        BossGraphWireVisual wire;
        wire.Start = start;
        wire.End = end;
        wire.WireColor = wireColor;
        wire.Thickness = thickness;
        _wires.Add(wire);
    }

    public void SetPreviewWire(Vector2 start, Vector2 end, Color wireColor)
    {
        if (_hasPreviewWire == true
            && (_previewWire.Start - start).sqrMagnitude <= PositionEpsilonSq
            && (_previewWire.End - end).sqrMagnitude <= PositionEpsilonSq
            && _previewWire.WireColor == wireColor)
        {
            return;
        }

        _hasPreviewWire = true;
        _previewWire.Start = start;
        _previewWire.End = end;
        _previewWire.WireColor = wireColor;
        _previewWire.Thickness = 3.5f;
        SetVerticesDirty();
    }

    public void ClearPreviewWire()
    {
        if (_hasPreviewWire == true)
        {
            _hasPreviewWire = false;
            SetVerticesDirty();
        }
    }

    public void CommitChanges()
    {
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        for (int i = 0; i < _wires.Count; i++)
        {
            DrawBezierWire(vh, _wires[i]);
        }

        if (_hasPreviewWire == true)
        {
            DrawBezierWire(vh, _previewWire);
        }
    }

    private void DrawBezierWire(VertexHelper vh, BossGraphWireVisual wire)
    {
        Vector2 p0 = wire.Start;
        Vector2 p3 = wire.End;
        float horizontalSpan = Mathf.Abs(p3.x - p0.x);
        float tangent = Mathf.Clamp(horizontalSpan * 0.45f, 36f, 150f);

        Vector2 p1 = new Vector2(p0.x + tangent, p0.y);
        Vector2 p2 = new Vector2(p3.x - tangent, p3.y);

        Color glowColor = new Color(wire.WireColor.r, wire.WireColor.g, wire.WireColor.b, wire.WireColor.a * 0.34f);
        DrawBezierRibbon(vh, p0, p1, p2, p3, glowColor, wire.Thickness * 2.5f);
        DrawBezierRibbon(vh, p0, p1, p2, p3, wire.WireColor, wire.Thickness);
        DrawEndArrow(vh, p0, p1, p2, p3, wire.WireColor);
    }

    private void DrawBezierRibbon(
        VertexHelper vh,
        Vector2 p0,
        Vector2 p1,
        Vector2 p2,
        Vector2 p3,
        Color ribbonColor,
        float thickness)
    {
        float halfThickness = thickness * 0.5f;
        int startVertex = vh.currentVertCount;

        for (int i = 0; i <= CurveSegments; i++)
        {
            float t = (float)i / (float)CurveSegments;
            Vector2 pos = EvaluateCubicBezier(p0, p1, p2, p3, t);
            Vector2 dir = EvaluateCubicBezierTangent(p0, p1, p2, p3, t);

            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.right;
            }
            else
            {
                dir.Normalize();
            }

            Vector2 normal = new Vector2(-dir.y, dir.x) * halfThickness;
            AddVertex(vh, pos - normal, ribbonColor);
            AddVertex(vh, pos + normal, ribbonColor);
        }

        for (int i = 0; i < CurveSegments; i++)
        {
            int idx = startVertex + (i * 2);
            vh.AddTriangle(idx, idx + 1, idx + 3);
            vh.AddTriangle(idx, idx + 3, idx + 2);
        }
    }

    private void DrawEndArrow(
        VertexHelper vh,
        Vector2 p0,
        Vector2 p1,
        Vector2 p2,
        Vector2 p3,
        Color arrowColor)
    {
        Vector2 tip = EvaluateCubicBezier(p0, p1, p2, p3, 0.96f);
        Vector2 dir = EvaluateCubicBezierTangent(p0, p1, p2, p3, 0.96f);
        if (dir.sqrMagnitude < 0.0001f)
        {
            dir = Vector2.right;
        }
        else
        {
            dir.Normalize();
        }

        Vector2 normal = new Vector2(-dir.y, dir.x);
        Vector2 baseCenter = tip - (dir * ArrowLength);
        Vector2 leftWing = baseCenter + (normal * ArrowHalfWidth);
        Vector2 rightWing = baseCenter - (normal * ArrowHalfWidth);

        int idx = vh.currentVertCount;
        AddVertex(vh, tip, arrowColor);
        AddVertex(vh, leftWing, arrowColor);
        AddVertex(vh, rightWing, arrowColor);
        vh.AddTriangle(idx, idx + 1, idx + 2);
    }

    private void AddVertex(VertexHelper vh, Vector2 position, Color vertexColor)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = new Vector3(position.x, position.y, 0f);
        vertex.color = vertexColor;
        vh.AddVert(vertex);
    }

    private Vector2 EvaluateCubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        Vector2 result = uuu * p0;
        result = result + (3f * uu * t * p1);
        result = result + (3f * u * tt * p2);
        result = result + (ttt * p3);
        return result;
    }

    private Vector2 EvaluateCubicBezierTangent(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1f - t;
        Vector2 term1 = 3f * u * u * (p1 - p0);
        Vector2 term2 = 6f * u * t * (p2 - p1);
        Vector2 term3 = 3f * t * t * (p3 - p2);
        return term1 + term2 + term3;
    }
}
