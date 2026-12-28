using System.Collections.Generic;
using UnityEngine;

public static class BossArenaMeshFactory
{
    private const float TwoPi = 6.28318530718f;

    public static Mesh BuildCavernDomeMesh(
        float wallRadius,
        float domeHeight,
        float skylightRadius,
        Vector2 skylightOffsetXZ)
    {
        int radialSegments = 36;
        int heightRings = 11;

        Vector3[,] ringGrid = new Vector3[heightRings + 1, radialSegments];
        Vector3[,] outerGrid = new Vector3[heightRings + 1, radialSegments];
        float rockThickness = 3.2f;

        for (int r = 0; r <= heightRings; r++)
        {
            float v = (float)r / heightRings;
            // Smooth arch: lower 50% rises steeply as rugged cavern cliffs, upper 50% vaults inward to skylight
            float baseRadius;
            float baseY;

            if (v <= 0.45f)
            {
                float wallU = v / 0.45f;
                baseY = Mathf.Lerp(-1.8f, domeHeight * 0.56f, wallU);
                // Slight overhanging bulge halfway up the cliff face
                baseRadius = wallRadius + (Mathf.Sin(wallU * Mathf.PI) * 1.6f) - (wallU * 1.4f);
            }
            else
            {
                float archU = (v - 0.45f) / 0.55f;
                float archEase = Mathf.Sin(archU * Mathf.PI * 0.5f);
                baseY = Mathf.Lerp(domeHeight * 0.56f, domeHeight, archEase);
                float inwardEase = archU * archU;
                baseRadius = Mathf.Lerp(wallRadius - 1.4f, skylightRadius, inwardEase);
            }

            float skylightShiftFactor = Mathf.Clamp01((v - 0.25f) / 0.75f);
            float centerX = skylightOffsetXZ.x * skylightShiftFactor;
            float centerZ = skylightOffsetXZ.y * skylightShiftFactor;
            float roofUpwardLift = Mathf.Clamp01((v - 0.30f) / 0.70f) * rockThickness;

            for (int s = 0; s < radialSegments; s++)
            {
                float angle = ((float)s / radialSegments) * TwoPi;
                float cosA = Mathf.Cos(angle);
                float sinA = Mathf.Sin(angle);

                // Deterministic multi-frequency rock faceting & ledges
                float ridgeA = Mathf.Sin((angle * 5f) + (v * 3.2f)) * 1.55f;
                float ridgeB = Mathf.Cos((angle * 11f) - (v * 6.5f)) * 0.85f;
                float jitterR = HashSigned((r * 73) + (s * 19) + 17) * 1.25f;
                float jitterY = HashSigned((r * 41) + (s * 31) + 53) * 0.75f;

                // Keep base buried cleanly below floor and skylight rim jagged but coherent
                float radialNoiseWeight = 1.0f;
                if (r == 0)
                {
                    radialNoiseWeight = 0.55f;
                    jitterY = 0f;
                }
                else if (r == heightRings)
                {
                    radialNoiseWeight = 0.65f;
                    jitterY = jitterY * 1.15f;
                }

                float finalR = baseRadius + ((ridgeA + ridgeB + jitterR) * radialNoiseWeight);
                float finalY = baseY + jitterY;

                ringGrid[r, s] = new Vector3(
                    centerX + (cosA * finalR),
                    finalY,
                    centerZ + (sinA * finalR)
                );

                // Thick solid outer rock casing (+3.2m radial + upward roof thickness) so zero light ever leaks through seams!
                float outerR = finalR + rockThickness;
                float outerY = finalY + roofUpwardLift;
                if (r == 0)
                {
                    outerY = finalY;
                }
                outerGrid[r, s] = new Vector3(
                    centerX + (cosA * outerR),
                    outerY,
                    centerZ + (sinA * outerR)
                );
            }
        }

        // Build watertight solid manifold: inward cavern surface + outward exterior rock shell + skylight rim cap
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int r = 0; r < heightRings; r++)
        {
            float v0 = (float)r / heightRings;
            float v1 = (float)(r + 1) / heightRings;

            for (int s = 0; s < radialSegments; s++)
            {
                int nextS = (s + 1) % radialSegments;
                float u0 = (float)s / radialSegments;
                float u1 = (float)(s + 1) / radialSegments;

                Vector3 p00 = ringGrid[r, s];
                Vector3 p10 = ringGrid[r, nextS];
                Vector3 p01 = ringGrid[r + 1, s];
                Vector3 p11 = ringGrid[r + 1, nextS];

                // Inner surface faces INWARD toward arena
                AddFlatTriangle(verts, normals, uvs, tris, p00, p10, p11, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1));
                AddFlatTriangle(verts, normals, uvs, tris, p00, p11, p01, new Vector2(u0, v0), new Vector2(u1, v1), new Vector2(u0, v1));

                // Outer shell faces OUTWARD (opposite winding) to create a light-tight 3.2m solid rock volume!
                Vector3 o00 = outerGrid[r, s];
                Vector3 o10 = outerGrid[r, nextS];
                Vector3 o01 = outerGrid[r + 1, s];
                Vector3 o11 = outerGrid[r + 1, nextS];

                AddFlatTriangle(verts, normals, uvs, tris, o00, o01, o11, new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1));
                AddFlatTriangle(verts, normals, uvs, tris, o00, o11, o10, new Vector2(u0, v0), new Vector2(u1, v1), new Vector2(u1, v0));
            }
        }

        // Solid jagged skylight opening collar bridging inner rim up and out to outer roof shell
        for (int s = 0; s < radialSegments; s++)
        {
            int nextS = (s + 1) % radialSegments;
            Vector3 in0 = ringGrid[heightRings, s];
            Vector3 in1 = ringGrid[heightRings, nextS];
            Vector3 rimTop0 = in0 + new Vector3(0f, rockThickness, 0f);
            Vector3 rimTop1 = in1 + new Vector3(0f, rockThickness, 0f);
            Vector3 out0 = outerGrid[heightRings, s];
            Vector3 out1 = outerGrid[heightRings, nextS];

            // Vertical inner skylight cliff face (facing inward)
            AddFlatTriangle(verts, normals, uvs, tris, in0, in1, rimTop1, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTriangle(verts, normals, uvs, tris, in0, rimTop1, rimTop0, Vector2.zero, Vector2.one, Vector2.up);

            // Top cap connecting vertical skylight cliff out to exterior roof shell (facing upward)
            AddFlatTriangle(verts, normals, uvs, tris, rimTop0, rimTop1, out1, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTriangle(verts, normals, uvs, tris, rimTop0, out1, out0, Vector2.zero, Vector2.one, Vector2.up);
        }

        Mesh mesh = new Mesh();
        mesh.name = "CavernArenaDomeMesh";
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh BuildCircularFloorMesh(float radius, int segments)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        verts.Add(Vector3.zero);
        normals.Add(Vector3.up);
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int i = 0; i <= segments; i++)
        {
            float angle = ((float)i / segments) * TwoPi;
            float cosA = Mathf.Cos(angle);
            float sinA = Mathf.Sin(angle);

            verts.Add(new Vector3(cosA * radius, 0f, sinA * radius));
            normals.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f + (cosA * 0.5f), 0.5f + (sinA * 0.5f)));
        }

        for (int i = 1; i <= segments; i++)
        {
            tris.Add(0);
            tris.Add(i + 1);
            tris.Add(i);
        }

        Mesh mesh = new Mesh();
        mesh.name = "CavernFloorDiscMesh";
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh BuildCrackedRitualSlabMesh(float slabRadius, float[] rootAnglesRad)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        // Sort root angles ascending so each stone sector lies cleanly between adjacent root fracture seams
        float[] sorted = CopyAndSortAngles(rootAnglesRad);
        int sectorCount = sorted.Length;
            // Subtly chamfered dark crack floor sits right underneath, so keep narrow clean radial seams
            float crackHalfAngleDeg = 1.15f;
        float topY = 0.016f;
        float bevelDropY = 0.000f;
        float innerStartR = 2.05f;
        float bevelInsetR = slabRadius - 0.30f;

        for (int s = 0; s < sectorCount; s++)
        {
            float startDeg = sorted[s] * Mathf.Rad2Deg;
            float endDeg;
            if (s < sectorCount - 1)
            {
                endDeg = sorted[s + 1] * Mathf.Rad2Deg;
            }
            else
            {
                endDeg = (sorted[0] * Mathf.Rad2Deg) + 360f;
            }

            float aStart = (startDeg + crackHalfAngleDeg) * Mathf.Deg2Rad;
            float aEnd = (endDeg - crackHalfAngleDeg) * Mathf.Deg2Rad;
            if (aEnd <= aStart + 0.04f)
            {
                continue;
            }

            // Slight per-wedge height nuance (1.2cm to 2.0cm) so skylight catches slab facets without any trip step
            float sectorTopY = topY + (HashSigned((s * 29) + 11) * 0.004f);
            int subArcs = 8;

            // Clean flush stone slab top with crisp beveled outer edge at 22.5m (zero interior step aliasing!)
            float[] radii = new float[] { innerStartR, 11.5f, bevelInsetR, slabRadius };
            float[] heights = new float[] { sectorTopY, sectorTopY, sectorTopY, bevelDropY };

            for (int ri = 0; ri < radii.Length - 1; ri++)
            {
                float r0 = radii[ri];
                float r1 = radii[ri + 1];
                float y0 = heights[ri];
                float y1 = heights[ri + 1];

                for (int a = 0; a < subArcs; a++)
                {
                    float u0 = (float)a / subArcs;
                    float u1 = (float)(a + 1) / subArcs;
                    float ang0 = Mathf.Lerp(aStart, aEnd, u0);
                    float ang1 = Mathf.Lerp(aStart, aEnd, u1);

                    // Subtle jagged fracture edge along the 2 outer radial edges of each sector
                    float edgeJitter0 = 0f;
                    if (a == 0)
                    {
                        edgeJitter0 = HashSigned((s * 17) + (ri * 7)) * 0.012f;
                    }

                    float edgeJitter1 = 0f;
                    if (a == subArcs - 1)
                    {
                        edgeJitter1 = HashSigned((s * 19) + (ri * 11)) * 0.012f;
                    }

                    float ja0 = ang0 + edgeJitter0;
                    float ja1 = ang1 + edgeJitter1;

                    Vector3 p00 = new Vector3(Mathf.Cos(ja0) * r0, y0, Mathf.Sin(ja0) * r0);
                    Vector3 p10 = new Vector3(Mathf.Cos(ja1) * r0, y0, Mathf.Sin(ja1) * r0);
                    Vector3 p01 = new Vector3(Mathf.Cos(ja0) * r1, y1, Mathf.Sin(ja0) * r1);
                    Vector3 p11 = new Vector3(Mathf.Cos(ja1) * r1, y1, Mathf.Sin(ja1) * r1);

                    Vector2 uv00 = new Vector2((p00.x / (slabRadius * 2f)) + 0.5f, (p00.z / (slabRadius * 2f)) + 0.5f);
                    Vector2 uv10 = new Vector2((p10.x / (slabRadius * 2f)) + 0.5f, (p10.z / (slabRadius * 2f)) + 0.5f);
                    Vector2 uv01 = new Vector2((p01.x / (slabRadius * 2f)) + 0.5f, (p01.z / (slabRadius * 2f)) + 0.5f);
                    Vector2 uv11 = new Vector2((p11.x / (slabRadius * 2f)) + 0.5f, (p11.z / (slabRadius * 2f)) + 0.5f);

                    // Front-face +Y UP (Cross(p10-p00, p11-p00) = +Y)
                    AddFlatTriangle(verts, normals, uvs, tris, p00, p10, p11, uv00, uv10, uv11);
                    AddFlatTriangle(verts, normals, uvs, tris, p00, p11, p01, uv00, uv11, uv01);
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "CrackedRitualSlabMesh";
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh BuildSlabBorderRingMesh(float innerRadius, float outerRadius, float height, int segments)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int i = 0; i < segments; i++)
        {
            float a0 = ((float)i / segments) * TwoPi;
            float a1 = ((float)(i + 1) / segments) * TwoPi;

            // Subtle weathered stone variation along the outer seal rim
            float h0 = height + (HashSigned(i * 13 + 3) * 0.008f);
            float h1 = height + (HashSigned(((i + 1) % segments) * 13 + 3) * 0.008f);

            Vector3 in0 = new Vector3(Mathf.Cos(a0) * innerRadius, h0, Mathf.Sin(a0) * innerRadius);
            Vector3 in1 = new Vector3(Mathf.Cos(a1) * innerRadius, h1, Mathf.Sin(a1) * innerRadius);
            Vector3 out0 = new Vector3(Mathf.Cos(a0) * outerRadius, h0, Mathf.Sin(a0) * outerRadius);
            Vector3 out1 = new Vector3(Mathf.Cos(a1) * outerRadius, h1, Mathf.Sin(a1) * outerRadius);
            Vector3 baseOut0 = new Vector3(Mathf.Cos(a0) * (outerRadius + 0.25f), 0f, Mathf.Sin(a0) * (outerRadius + 0.25f));
            Vector3 baseOut1 = new Vector3(Mathf.Cos(a1) * (outerRadius + 0.25f), 0f, Mathf.Sin(a1) * (outerRadius + 0.25f));

            // Top band (+Y UP)
            AddFlatTriangle(verts, normals, uvs, tris, in0, in1, out1, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTriangle(verts, normals, uvs, tris, in0, out1, out0, Vector2.zero, Vector2.one, Vector2.up);

            // Outer chamfer down to dirt floor (outward + upward)
            AddFlatTriangle(verts, normals, uvs, tris, out0, out1, baseOut1, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTriangle(verts, normals, uvs, tris, out0, baseOut1, baseOut0, Vector2.zero, Vector2.one, Vector2.up);
        }

        Mesh mesh = new Mesh();
        mesh.name = "RitualSlabBorderMesh";
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh BuildFacetedRockMesh(int seed)
    {
        // Stylized faceted low-poly boulder (subdivided octahedron-like rock with deterministic crags)
        int rings = 4;
        int slices = 7;
        Vector3[,] pts = new Vector3[rings + 1, slices];

        for (int r = 0; r <= rings; r++)
        {
            float v = (float)r / rings;
            float phi = v * Mathf.PI;
            float sinP = Mathf.Sin(phi);
            float cosP = Mathf.Cos(phi);

            for (int s = 0; s < slices; s++)
            {
                float theta = ((float)s / slices) * TwoPi;
                float n = 0.78f + (Hash01((seed * 97) + (r * 23) + (s * 11)) * 0.44f);
                if (r == 0 || r == rings)
                {
                    n = 0.85f + (Hash01((seed * 53) + r) * 0.25f);
                }

                float x = Mathf.Cos(theta) * sinP * n;
                float y = cosP * n * 0.85f;
                float z = Mathf.Sin(theta) * sinP * n;
                pts[r, s] = new Vector3(x, y, z);
            }
        }

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < slices; s++)
            {
                int nextS = (s + 1) % slices;
                Vector3 p00 = pts[r, s];
                Vector3 p10 = pts[r, nextS];
                Vector3 p01 = pts[r + 1, s];
                Vector3 p11 = pts[r + 1, nextS];

                if (r > 0)
                {
                    AddFlatTriangle(verts, normals, uvs, tris, p00, p10, p11, Vector2.zero, Vector2.right, Vector2.one);
                }
                if (r < rings - 1)
                {
                    AddFlatTriangle(verts, normals, uvs, tris, p00, p11, p01, Vector2.zero, Vector2.one, Vector2.up);
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "StylizedBoulderMesh_" + seed.ToString();
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh BuildFloorQuadMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "ArenaPermanentSigilQuadMesh";

        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-1f, 0f, -1f),
            new Vector3(-1f, 0f, 1f),
            new Vector3(1f, 0f, 1f),
            new Vector3(1f, 0f, -1f)
        };
        Vector3[] normals = new Vector3[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        Vector2[] uvs = new Vector2[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        int[] tris = new int[] { 0, 1, 2, 0, 2, 3 };

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    public static float EvaluateDomeWallRadiusAtHeight(float y, float wallRadius, float domeHeight, float skylightRadius)
    {
        float midHeight = domeHeight * 0.56f;
        if (y <= midHeight)
        {
            float wallU = Mathf.Clamp01((y + 1.8f) / Mathf.Max(0.1f, midHeight + 1.8f));
            return wallRadius + (Mathf.Sin(wallU * Mathf.PI) * 1.6f) - (wallU * 1.4f);
        }

        float archSin = Mathf.Clamp01((y - midHeight) / Mathf.Max(0.1f, domeHeight - midHeight));
        float archU = Mathf.Asin(archSin) / (Mathf.PI * 0.5f);
        float inwardEase = archU * archU;
        return Mathf.Lerp(wallRadius - 1.4f, skylightRadius, inwardEase);
    }

    private static float[] CopyAndSortAngles(float[] rawAngles)
    {
        if (rawAngles == null || rawAngles.Length == 0)
        {
            float[] fallback = new float[6];
            for (int i = 0; i < 6; i++)
            {
                fallback[i] = ((float)i / 6f) * TwoPi;
            }
            return fallback;
        }

        float[] copy = new float[rawAngles.Length];
        for (int i = 0; i < rawAngles.Length; i++)
        {
            float a = rawAngles[i] % TwoPi;
            if (a < 0f)
            {
                a = a + TwoPi;
            }
            copy[i] = a;
        }

        // Insertion sort
        for (int i = 1; i < copy.Length; i++)
        {
            float key = copy[i];
            int j = i - 1;
            while (j >= 0 && copy[j] > key)
            {
                copy[j + 1] = copy[j];
                j = j - 1;
            }
            copy[j + 1] = key;
        }

        return copy;
    }

    private static void AddFlatTriangle(
        List<Vector3> verts,
        List<Vector3> normals,
        List<Vector2> uvs,
        List<int> tris,
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector2 uvA,
        Vector2 uvB,
        Vector2 uvC)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a);
        if (normal.sqrMagnitude > 0.000001f)
        {
            normal.Normalize();
        }
        else
        {
            normal = Vector3.up;
        }

        int baseIndex = verts.Count;
        verts.Add(a);
        verts.Add(b);
        verts.Add(c);

        normals.Add(normal);
        normals.Add(normal);
        normals.Add(normal);

        uvs.Add(uvA);
        uvs.Add(uvB);
        uvs.Add(uvC);

        tris.Add(baseIndex);
        tris.Add(baseIndex + 1);
        tris.Add(baseIndex + 2);
    }

    public static float Hash01(int seed)
    {
        float val = Mathf.Sin((seed * 127.1f) + 311.7f) * 43758.5453f;
        return val - Mathf.Floor(val);
    }

    public static float HashSigned(int seed)
    {
        return (Hash01(seed) * 2.0f) - 1.0f;
    }
}
