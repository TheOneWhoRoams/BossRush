using System.Collections.Generic;
using UnityEngine;

public static class BossArenaSlabMeshBuilder
{
    private const float TwoPi = 6.28318530718f;
    public const float SlabTopHeight = 0.052f;

    public static Mesh BuildMonolithicCrackedSlabMesh(SlabFractureData data)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        if (data != null && data.CraterRimRadii != null && data.OuterRimRadii != null)
        {
            int angularSteps = data.RimSegments;
            int radialRings = 14;
            float invDiam = 1.0f / Mathf.Max(1f, data.SlabRadius * 2.0f);

            // Top monolithic surface grid: clean smooth +Y normals so UV-mapped normal map renders crisply without polygon seams
            int baseTopIndex = verts.Count;
            for (int r = 0; r <= radialRings; r++)
            {
                float uRadial = (float)r / radialRings;
                for (int s = 0; s < angularSteps; s++)
                {
                    float ang = ((float)s / angularSteps) * TwoPi;
                    float innerR = data.CraterRimRadii[s];
                    float outerR = data.OuterRimRadii[s];
                    float dist = Mathf.Lerp(innerR, outerR, uRadial);

                    float x = Mathf.Cos(ang) * dist;
                    float z = Mathf.Sin(ang) * dist;

                    // Keep top razor-flat (+-3mm nuance) so permanent & active runes stay 100% flush without clipping or floating
                    float microRipple = Mathf.Sin((x * 0.42f) + (z * 0.37f)) * 0.0025f;
                    float y = SlabTopHeight + microRipple;

                    verts.Add(new Vector3(x, y, z));
                    normals.Add(Vector3.up);
                    uvs.Add(new Vector2((x * invDiam) + 0.5f, (z * invDiam) + 0.5f));
                }
            }

            // Connect radial quads with +Y UP winding: Cross(c - a, b - a) = +Y
            for (int r = 0; r < radialRings; r++)
            {
                int rowA = baseTopIndex + (r * angularSteps);
                int rowB = baseTopIndex + ((r + 1) * angularSteps);

                for (int s = 0; s < angularSteps; s++)
                {
                    int sNext = (s + 1) % angularSteps;
                    int a = rowA + s;
                    int b = rowB + s;
                    int c = rowA + sNext;
                    int d = rowB + sNext;

                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);

                    tris.Add(c);
                    tris.Add(d);
                    tris.Add(b);
                }
            }

            // 1. Sharp beveled jagged 3D stone cliff wall around the torn central blowout crater
            for (int s = 0; s < angularSteps; s++)
            {
                int sNext = (s + 1) % angularSteps;
                float ang0 = ((float)s / angularSteps) * TwoPi;
                float ang1 = ((float)sNext / angularSteps) * TwoPi;

                float r0 = data.CraterRimRadii[s];
                float r1 = data.CraterRimRadii[sNext];
                float x0 = Mathf.Cos(ang0) * r0;
                float z0 = Mathf.Sin(ang0) * r0;
                float x1 = Mathf.Cos(ang1) * r1;
                float z1 = Mathf.Sin(ang1) * r1;

                // Slight inward foot flare at soil base so cliff catches grazing light cleanly
                float botR0 = Mathf.Max(1.0f, r0 - 0.08f);
                float botR1 = Mathf.Max(1.0f, r1 - 0.08f);
                Vector3 top0 = new Vector3(x0, SlabTopHeight, z0);
                Vector3 top1 = new Vector3(x1, SlabTopHeight, z1);
                Vector3 bot0 = new Vector3(Mathf.Cos(ang0) * botR0, -0.02f, Mathf.Sin(ang0) * botR0);
                Vector3 bot1 = new Vector3(Mathf.Cos(ang1) * botR1, -0.02f, Mathf.Sin(ang1) * botR1);

                Vector2 uv0 = new Vector2((x0 * invDiam) + 0.5f, (z0 * invDiam) + 0.5f);
                Vector2 uv1 = new Vector2((x1 * invDiam) + 0.5f, (z1 * invDiam) + 0.5f);

                // Inward crater-facing normal: (top0, bot0, top1) faces toward (0, 0) + slight upward bevel
                AddFlatTri(verts, normals, uvs, tris, top0, bot0, top1, uv0, uv0, uv1);
                AddFlatTri(verts, normals, uvs, tris, top1, bot0, bot1, uv1, uv0, uv1);
            }

            // 2. Outer slab rim drop bevel down into the dark cavern earth
            for (int s = 0; s < angularSteps; s++)
            {
                int sNext = (s + 1) % angularSteps;
                float ang0 = ((float)s / angularSteps) * TwoPi;
                float ang1 = ((float)sNext / angularSteps) * TwoPi;

                float r0 = data.OuterRimRadii[s];
                float r1 = data.OuterRimRadii[sNext];
                float x0 = Mathf.Cos(ang0) * r0;
                float z0 = Mathf.Sin(ang0) * r0;
                float x1 = Mathf.Cos(ang1) * r1;
                float z1 = Mathf.Sin(ang1) * r1;

                Vector3 top0 = new Vector3(x0, SlabTopHeight, z0);
                Vector3 top1 = new Vector3(x1, SlabTopHeight, z1);
                Vector3 bot0 = new Vector3(Mathf.Cos(ang0) * (r0 + 0.06f), -0.02f, Mathf.Sin(ang0) * (r0 + 0.06f));
                Vector3 bot1 = new Vector3(Mathf.Cos(ang1) * (r1 + 0.06f), -0.02f, Mathf.Sin(ang1) * (r1 + 0.06f));

                Vector2 uv0 = new Vector2((x0 * invDiam) + 0.5f, (z0 * invDiam) + 0.5f);
                Vector2 uv1 = new Vector2((x1 * invDiam) + 0.5f, (z1 * invDiam) + 0.5f);

                // Outward-facing normal + slight upward bevel
                AddFlatTri(verts, normals, uvs, tris, top0, top1, bot0, uv0, uv1, uv0);
                AddFlatTri(verts, normals, uvs, tris, top1, bot1, bot0, uv1, uv1, uv0);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "CrackedRitualSlabMesh";
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    public static Mesh BuildBrokenSlabBorderRingMesh(
        float innerRadius,
        float outerRadius,
        float height,
        int segments,
        SlabFractureData data)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        float notchCutoff = data.SlabRadius - 0.12f;

        for (int i = 0; i < segments; i++)
        {
            float a0 = ((float)i / segments) * TwoPi;
            float a1 = ((float)(i + 1) / segments) * TwoPi;
            float aMid = (a0 + a1) * 0.5f;

            // Omit broken curb chunks cleanly wherever a root erupted through the outer 22.5m rim
            float outerAtMid = ArenaSlabFractureLayout.EvaluateOuterRimRadiusAtAngle(data, aMid);
            if (outerAtMid < notchCutoff)
            {
                continue;
            }

            float h0 = height + (BossArenaMeshFactory.HashSigned((i * 13) + 3) * 0.008f);
            float h1 = height + (BossArenaMeshFactory.HashSigned((((i + 1) % segments) * 13) + 3) * 0.008f);

            Vector3 in0 = new Vector3(Mathf.Cos(a0) * innerRadius, h0, Mathf.Sin(a0) * innerRadius);
            Vector3 in1 = new Vector3(Mathf.Cos(a1) * innerRadius, h1, Mathf.Sin(a1) * innerRadius);
            Vector3 out0 = new Vector3(Mathf.Cos(a0) * outerRadius, h0, Mathf.Sin(a0) * outerRadius);
            Vector3 out1 = new Vector3(Mathf.Cos(a1) * outerRadius, h1, Mathf.Sin(a1) * outerRadius);
            Vector3 baseOut0 = new Vector3(Mathf.Cos(a0) * (outerRadius + 0.28f), -0.02f, Mathf.Sin(a0) * (outerRadius + 0.28f));
            Vector3 baseOut1 = new Vector3(Mathf.Cos(a1) * (outerRadius + 0.28f), -0.02f, Mathf.Sin(a1) * (outerRadius + 0.28f));
            Vector3 baseIn0 = new Vector3(Mathf.Cos(a0) * innerRadius, -0.02f, Mathf.Sin(a0) * innerRadius);
            Vector3 baseIn1 = new Vector3(Mathf.Cos(a1) * innerRadius, -0.02f, Mathf.Sin(a1) * innerRadius);

            // Top band (+Y UP)
            AddFlatTri(verts, normals, uvs, tris, in0, in1, out1, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTri(verts, normals, uvs, tris, in0, out1, out0, Vector2.zero, Vector2.one, Vector2.up);

            // Outer chamfer down to dirt floor
            AddFlatTri(verts, normals, uvs, tris, out0, out1, baseOut1, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTri(verts, normals, uvs, tris, out0, baseOut1, baseOut0, Vector2.zero, Vector2.one, Vector2.up);

            // Broken curb end caps
            AddFlatTri(verts, normals, uvs, tris, in0, out0, baseOut0, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTri(verts, normals, uvs, tris, in0, baseOut0, baseIn0, Vector2.zero, Vector2.one, Vector2.up);

            AddFlatTri(verts, normals, uvs, tris, out1, in1, baseIn1, Vector2.zero, Vector2.right, Vector2.one);
            AddFlatTri(verts, normals, uvs, tris, out1, baseIn1, baseOut1, Vector2.zero, Vector2.one, Vector2.up);
        }

        Mesh mesh = new Mesh();
        mesh.name = "BrokenRitualSlabBorderMesh";
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh BuildCraterBrokenChunksMesh(SlabFractureData data)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        if (data != null && data.CraterRimRadii != null)
        {
            // 1. 16 jagged broken slab wedges heaved/tilted right along the torn crater cliff
            int rimWedgeCount = 16;
            for (int i = 0; i < rimWedgeCount; i++)
            {
                float ang = (((float)i / rimWedgeCount) * TwoPi) + (BossArenaMeshFactory.HashSigned((i * 37) + 5) * 0.11f);
                float craterR = ArenaSlabFractureLayout.EvaluateCraterRimRadiusAtAngle(data, ang);
                float placeR = Mathf.Max(4.35f, craterR - 0.30f - (BossArenaMeshFactory.Hash01((i * 19) + 3) * 0.95f));

                float radiusXZ = 0.68f + (BossArenaMeshFactory.Hash01((i * 23) + 11) * 0.68f);
                float thickness = 0.095f + (BossArenaMeshFactory.Hash01((i * 17) + 7) * 0.075f);
                float tiltTowardTrunk = 11f + (BossArenaMeshFactory.Hash01((i * 41) + 2) * 17f);
                float roll = BossArenaMeshFactory.HashSigned((i * 29) + 9) * 10f;

                Vector3 center = new Vector3(Mathf.Cos(ang) * placeR, thickness * 0.25f, Mathf.Sin(ang) * placeR);
                Vector3 outward = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Quaternion rot = Quaternion.LookRotation(outward, Vector3.up) * Quaternion.Euler(tiltTowardTrunk, BossArenaMeshFactory.HashSigned(i * 13) * 38f, roll);

                EmitJaggedStoneChunk(verts, normals, uvs, tris, center, rot, radiusXZ, thickness, 5 + (i % 2), (i * 53) + 17);
            }

            // 2. 14 smaller shattered jagged stone fragments resting in the exposed dirt crater (clear of 3.2m Core bounce!)
            int innerChipCount = 14;
            for (int i = 0; i < innerChipCount; i++)
            {
                float ang = (((float)i + 0.5f) / innerChipCount) * TwoPi + (BossArenaMeshFactory.HashSigned((i * 47) + 3) * 0.16f);
                float craterR = ArenaSlabFractureLayout.EvaluateCraterRimRadiusAtAngle(data, ang);
                float minR = 4.15f;
                float maxR = Mathf.Max(minR + 0.35f, craterR - 1.15f);
                float placeR = Mathf.Lerp(minR, maxR, BossArenaMeshFactory.Hash01((i * 31) + 13));

                float radiusXZ = 0.30f + (BossArenaMeshFactory.Hash01((i * 19) + 5) * 0.42f);
                float thickness = 0.055f + (BossArenaMeshFactory.Hash01((i * 23) + 9) * 0.055f);
                Vector3 center = new Vector3(Mathf.Cos(ang) * placeR, thickness * 0.22f, Mathf.Sin(ang) * placeR);
                Quaternion rot = Quaternion.Euler(
                    BossArenaMeshFactory.HashSigned((i * 11) + 4) * 12f,
                    BossArenaMeshFactory.Hash01((i * 17) + 2) * 360f,
                    BossArenaMeshFactory.HashSigned((i * 29) + 8) * 12f
                );

                EmitJaggedStoneChunk(verts, normals, uvs, tris, center, rot, radiusXZ, thickness, 5, (i * 71) + 29);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "CraterBrokenChunksMesh";
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    private static void EmitJaggedStoneChunk(
        List<Vector3> verts,
        List<Vector3> normals,
        List<Vector2> uvs,
        List<int> tris,
        Vector3 worldCenter,
        Quaternion rot,
        float avgRadius,
        float thickness,
        int sides,
        int seed)
    {
        Vector3[] topPts = new Vector3[sides];
        Vector3[] botPts = new Vector3[sides];
        Vector2[] topUvs = new Vector2[sides];

        // Sample soot-weathered stone right near the dark outer rim/crater margin so torn chunks match the shattered cliff tone
        float uvBaseU = 0.08f + (BossArenaMeshFactory.Hash01(seed + 1) * 0.10f);
        float uvBaseV = 0.42f + (BossArenaMeshFactory.Hash01(seed + 2) * 0.14f);

        for (int i = 0; i < sides; i++)
        {
            // Clockwise in local XZ viewed from +Y
            float ang = TwoPi * (1.0f - ((float)i / sides));
            ang = ang + (BossArenaMeshFactory.HashSigned((seed * 7) + (i * 13)) * 0.24f);
            float r = avgRadius * (0.62f + (BossArenaMeshFactory.Hash01((seed * 11) + (i * 17)) * 0.65f));
            float lx = Mathf.Cos(ang) * r;
            float lz = Mathf.Sin(ang) * r;
            float topJitter = BossArenaMeshFactory.HashSigned((seed * 19) + (i * 23)) * (thickness * 0.16f);

            topPts[i] = worldCenter + (rot * new Vector3(lx, thickness + topJitter, lz));
            botPts[i] = worldCenter + (rot * new Vector3(lx * 1.07f, -0.04f, lz * 1.07f));
            topUvs[i] = new Vector2(uvBaseU + (lx * 0.04f), uvBaseV + (lz * 0.04f));
        }

        Vector3 centerTop = worldCenter + (rot * new Vector3(0f, thickness, 0f));
        Vector2 centerUv = new Vector2(uvBaseU, uvBaseV);

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            // Top face (+Y local UP)
            AddFlatTri(verts, normals, uvs, tris, centerTop, topPts[i], topPts[next], centerUv, topUvs[i], topUvs[next]);
            // Fractured side faces
            AddFlatTri(verts, normals, uvs, tris, topPts[i], botPts[i], topPts[next], topUvs[i], topUvs[i], topUvs[next]);
            AddFlatTri(verts, normals, uvs, tris, topPts[next], botPts[i], botPts[next], topUvs[next], topUvs[i], topUvs[next]);
        }
    }

    private static void AddFlatTri(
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
        if (normal.sqrMagnitude > 0.0000001f)
        {
            normal.Normalize();
        }
        else
        {
            normal = Vector3.up;
        }

        int idx = verts.Count;
        verts.Add(a);
        verts.Add(b);
        verts.Add(c);
        normals.Add(normal);
        normals.Add(normal);
        normals.Add(normal);
        uvs.Add(uvA);
        uvs.Add(uvB);
        uvs.Add(uvC);
        tris.Add(idx);
        tris.Add(idx + 1);
        tris.Add(idx + 2);
    }
}
