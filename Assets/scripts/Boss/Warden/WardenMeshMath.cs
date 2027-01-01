using System.Collections.Generic;
using UnityEngine;

public static class WardenMeshMath
{
    public static Mesh BuildLoftedCrystal(string name, Vector3[] centers, Vector2[] radii, int sides)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> tris = new List<int>();
        int ringCount = centers.Length;
        Vector3[,] ringPoints = new Vector3[ringCount, sides];

        for (int r = 0; r < ringCount; r++)
        {
            Vector3 tangent;
            if (r == 0) { tangent = (centers[1] - centers[0]).normalized; }
            else if (r == ringCount - 1) { tangent = (centers[r] - centers[r - 1]).normalized; }
            else { tangent = (centers[r + 1] - centers[r - 1]).normalized; }

            if (tangent.sqrMagnitude < 0.0001f) { tangent = Vector3.up; }

            Vector3 refAxis = Vector3.forward;
            if (Mathf.Abs(Vector3.Dot(tangent, refAxis)) > 0.92f) { refAxis = Vector3.right; }

            Vector3 right = Vector3.Cross(refAxis, tangent).normalized;
            Vector3 fwd = Vector3.Cross(tangent, right).normalized;

            for (int s = 0; s < sides; s++)
            {
                float angle = (Mathf.PI * 2f * s) / sides;
                float c = Mathf.Cos(angle) * radii[r].x;
                float sn = Mathf.Sin(angle) * radii[r].y;
                ringPoints[r, s] = centers[r] + (right * c) + (fwd * sn);
            }
        }

        Vector3 botCenter = centers[0];
        for (int s = 0; s < sides; s++)
        {
            int next = (s + 1) % sides;
            AddPerimeterTri(verts, colors, tris, botCenter, ringPoints[0, next], ringPoints[0, s]);
        }

        for (int r = 0; r < ringCount - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                AddFlatQuad(
                    verts,
                    colors,
                    tris,
                    ringPoints[r, s],
                    ringPoints[r, next],
                    ringPoints[r + 1, next],
                    ringPoints[r + 1, s]
                );
            }
        }

        Vector3 topCenter = centers[ringCount - 1];
        for (int s = 0; s < sides; s++)
        {
            int next = (s + 1) % sides;
            AddPerimeterTri(verts, colors, tris, topCenter, ringPoints[ringCount - 1, s], ringPoints[ringCount - 1, next]);
        }

        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = verts.ToArray();
        mesh.colors = colors.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh BuildTaperedSpike(string name, float widthX, float depthZ, float length, float leanX)
    {
        float half = length * 0.5f;
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -half, 0.00f),
            new Vector3(leanX * 0.25f, -half * 0.28f, 0.00f),
            new Vector3(leanX * 0.65f, half * 0.36f, 0.00f),
            new Vector3(leanX, half, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(widthX * 0.45f, depthZ * 0.45f),
            new Vector2(widthX, depthZ),
            new Vector2(widthX * 0.55f, depthZ * 0.55f),
            new Vector2(0.02f, 0.02f)
        };
        return BuildLoftedCrystal(name, centers, radii, 4);
    }

    public static Mesh BuildBeveledSlab(string name, float widthX, float heightY, float depthZ, float bevel)
    {
        float hx = Mathf.Max(0.04f, widthX * 0.5f);
        float hy = Mathf.Max(0.04f, heightY * 0.5f);
        float hz = Mathf.Max(0.04f, depthZ * 0.5f);
        float b = Mathf.Clamp(bevel, 0.01f, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.45f);

        float[] ys = new float[] { -hy, -hy + b, hy - b, hy };
        float[] sx = new float[] { hx - b, hx, hx, hx - b };
        float[] sz = new float[] { hz - b, hz, hz, hz - b };

        Vector3[,] ring = new Vector3[4, 8];
        for (int r = 0; r < 4; r++)
        {
            float rx = sx[r];
            float rz = sz[r];
            float c = Mathf.Min(b * 0.92f, Mathf.Min(rx, rz) * 0.35f);
            float y = ys[r];

            ring[r, 0] = new Vector3(rx - c, y, rz);
            ring[r, 1] = new Vector3(rx, y, rz - c);
            ring[r, 2] = new Vector3(rx, y, -rz + c);
            ring[r, 3] = new Vector3(rx - c, y, -rz);
            ring[r, 4] = new Vector3(-rx + c, y, -rz);
            ring[r, 5] = new Vector3(-rx, y, -rz + c);
            ring[r, 6] = new Vector3(-rx, y, rz - c);
            ring[r, 7] = new Vector3(-rx + c, y, rz);
        }

        List<Vector3> verts = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> tris = new List<int>();

        Vector3 bot = new Vector3(0f, -hy, 0f);
        Vector3 top = new Vector3(0f, hy, 0f);

        for (int s = 0; s < 8; s++)
        {
            int next = (s + 1) % 8;
            AddPerimeterTri(verts, colors, tris, bot, ring[0, next], ring[0, s]);
            AddPerimeterTri(verts, colors, tris, top, ring[3, s], ring[3, next]);
        }

        for (int r = 0; r < 3; r++)
        {
            for (int s = 0; s < 8; s++)
            {
                int next = (s + 1) % 8;
                AddFlatQuad(verts, colors, tris, ring[r, s], ring[r, next], ring[r + 1, next], ring[r + 1, s]);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = verts.ToArray();
        mesh.colors = colors.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh CombineSubMeshes(string name, Mesh[] parts, Matrix4x4[] transforms)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> tris = new List<int>();

        for (int p = 0; p < parts.Length; p++)
        {
            Vector3[] pv = parts[p].vertices;
            Color[] pc = parts[p].colors;
            int[] pt = parts[p].triangles;
            Matrix4x4 m = transforms[p];
            int offset = verts.Count;

            bool hasColors = pc != null && pc.Length == pv.Length;
            for (int i = 0; i < pv.Length; i++)
            {
                verts.Add(m.MultiplyPoint3x4(pv[i]));
                if (hasColors == true) { colors.Add(pc[i]); }
                else { colors.Add(Color.white); }
            }

            for (int i = 0; i < pt.Length; i++)
            {
                tris.Add(pt[i] + offset);
            }
        }

        Mesh result = new Mesh();
        result.name = name;
        result.vertices = verts.ToArray();
        result.colors = colors.ToArray();
        result.triangles = tris.ToArray();
        result.RecalculateNormals();
        result.RecalculateBounds();
        return result;
    }

    public static Mesh SliceAndCapMesh(string name, Mesh source, Vector3 planePoint, Vector3 planeNormal, bool keepPositiveSide)
    {
        Vector3[] srcVerts = source.vertices;
        Color[] srcColors = source.colors;
        int[] srcTris = source.triangles;
        bool hasColors = srcColors != null && srcColors.Length == srcVerts.Length;

        List<Vector3> outVerts = new List<Vector3>();
        List<Color> outColors = new List<Color>();
        List<int> outTris = new List<int>();
        List<Vector3> cutEdgePoints = new List<Vector3>();

        float sign = 1f;
        if (keepPositiveSide == false) { sign = -1f; }
        Vector3 n = planeNormal * sign;

        for (int i = 0; i < srcTris.Length; i += 3)
        {
            int i0 = srcTris[i];
            int i1 = srcTris[i + 1];
            int i2 = srcTris[i + 2];

            Vector3 v0 = srcVerts[i0];
            Vector3 v1 = srcVerts[i1];
            Vector3 v2 = srcVerts[i2];

            Color c0 = Color.white;
            Color c1 = Color.white;
            Color c2 = Color.white;
            if (hasColors == true) { c0 = srcColors[i0]; c1 = srcColors[i1]; c2 = srcColors[i2]; }

            float d0 = Vector3.Dot(v0 - planePoint, n);
            float d1 = Vector3.Dot(v1 - planePoint, n);
            float d2 = Vector3.Dot(v2 - planePoint, n);

            bool in0 = d0 >= 0f;
            bool in1 = d1 >= 0f;
            bool in2 = d2 >= 0f;
            int inCount = 0;
            if (in0 == true) { inCount = inCount + 1; }
            if (in1 == true) { inCount = inCount + 1; }
            if (in2 == true) { inCount = inCount + 1; }

            if (inCount == 3)
            {
                AddColoredTri(outVerts, outColors, outTris, v0, v1, v2, c0, c1, c2);
            }
            else if (inCount == 1)
            {
                ClipOneInside(v0, v1, v2, c0, c1, c2, d0, d1, d2, in0, in1, outVerts, outColors, outTris, cutEdgePoints);
            }
            else if (inCount == 2)
            {
                ClipTwoInside(v0, v1, v2, c0, c1, c2, d0, d1, d2, in0, in1, outVerts, outColors, outTris, cutEdgePoints);
            }
        }

        CapCutPlane(outVerts, outColors, outTris, cutEdgePoints, -n);

        Mesh sliced = new Mesh();
        sliced.name = name;
        sliced.vertices = outVerts.ToArray();
        sliced.colors = outColors.ToArray();
        sliced.triangles = outTris.ToArray();
        sliced.RecalculateNormals();
        sliced.RecalculateBounds();
        return sliced;
    }

    private static void AddFlatQuad(List<Vector3> verts, List<Color> colors, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        // Quad-aware barycentric masks: hide internal diagonal a-c so only true outer crystal edges catch bevel light!
        AddColoredTri(verts, colors, tris, a, b, c, new Color(1f, 1f, 0f, 1f), new Color(0f, 1f, 0f, 1f), new Color(0f, 1f, 1f, 1f));
        AddColoredTri(verts, colors, tris, a, c, d, new Color(1f, 0f, 1f, 1f), new Color(0f, 1f, 1f, 1f), new Color(0f, 0f, 1f, 1f));
    }

    private static void AddPerimeterTri(List<Vector3> verts, List<Color> colors, List<int> tris, Vector3 center, Vector3 p0, Vector3 p1)
    {
        // Lights only outer perimeter edge p0-p1 (x=0); hides internal radial cap spokes from center
        AddColoredTri(verts, colors, tris, center, p0, p1, new Color(1f, 1f, 1f, 1f), new Color(0f, 1f, 1f, 1f), new Color(0f, 1f, 1f, 1f));
    }

    private static void AddColoredTri(
        List<Vector3> verts, List<Color> colors, List<int> tris,
        Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        int start = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        colors.Add(ca); colors.Add(cb); colors.Add(cc);
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
    }

    private static void ClipOneInside(
        Vector3 v0, Vector3 v1, Vector3 v2, Color c0, Color c1, Color c2,
        float d0, float d1, float d2, bool in0, bool in1,
        List<Vector3> outVerts, List<Color> outColors, List<int> outTris, List<Vector3> cutPoints)
    {
        Vector3 a; Vector3 b; Vector3 c; float da; float db; float dc;
        if (in0 == true) { a = v0; b = v1; c = v2; da = d0; db = d1; dc = d2; }
        else if (in1 == true) { a = v1; b = v2; c = v0; da = d1; db = d2; dc = d0; }
        else { a = v2; b = v0; c = v1; da = d2; db = d0; dc = d1; }

        Vector3 ab = Vector3.Lerp(a, b, da / (da - db));
        Vector3 ac = Vector3.Lerp(a, c, da / (da - dc));
        AddColoredTri(outVerts, outColors, outTris, a, ab, ac, new Color(1f, 0f, 0f, 1f), new Color(0f, 1f, 0f, 1f), new Color(0f, 0f, 1f, 1f));
        cutPoints.Add(ab);
        cutPoints.Add(ac);
    }

    private static void ClipTwoInside(
        Vector3 v0, Vector3 v1, Vector3 v2, Color c0, Color c1, Color c2,
        float d0, float d1, float d2, bool in0, bool in1,
        List<Vector3> outVerts, List<Color> outColors, List<int> outTris, List<Vector3> cutPoints)
    {
        Vector3 a; Vector3 b; Vector3 c; float da; float db; float dc;
        if (in0 == false) { a = v1; b = v2; c = v0; da = d1; db = d2; dc = d0; }
        else if (in1 == false) { a = v2; b = v0; c = v1; da = d2; db = d0; dc = d1; }
        else { a = v0; b = v1; c = v2; da = d0; db = d1; dc = d2; }

        Vector3 ac = Vector3.Lerp(a, c, da / (da - dc));
        Vector3 bc = Vector3.Lerp(b, c, db / (db - dc));
        AddFlatQuad(outVerts, outColors, outTris, a, b, bc, ac);
        cutPoints.Add(bc);
        cutPoints.Add(ac);
    }

    private static void CapCutPlane(List<Vector3> outVerts, List<Color> outColors, List<int> outTris, List<Vector3> cutPoints, Vector3 capNormal)
    {
        if (cutPoints.Count < 4) { return; }

        Vector3 center = Vector3.zero;
        for (int i = 0; i < cutPoints.Count; i++) { center = center + cutPoints[i]; }
        center = center / cutPoints.Count;

        for (int i = 0; i + 1 < cutPoints.Count; i += 2)
        {
            Vector3 p0 = cutPoints[i];
            Vector3 p1 = cutPoints[i + 1];
            Vector3 triNorm = Vector3.Cross(p1 - center, p0 - center);
            if (Vector3.Dot(triNorm, capNormal) >= 0f)
            {
                AddPerimeterTri(outVerts, outColors, outTris, center, p1, p0);
            }
            else
            {
                AddPerimeterTri(outVerts, outColors, outTris, center, p0, p1);
            }
        }
    }
}
