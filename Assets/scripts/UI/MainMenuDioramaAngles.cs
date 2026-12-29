using UnityEngine;

public struct MainMenuDioramaShot
{
    public float StartYawDeg;
    public float EndYawDeg;
    public float StartRadius;
    public float EndRadius;
    public float StartHeight;
    public float EndHeight;
    public float LookHeight;
    public float LateralLookOffset;
    public float FieldOfView;
    public bool TriggerEclipsePhase;
    public bool ExposeCoreDuringShot;
}

public static class MainMenuDioramaAngles
{
    public static MainMenuDioramaShot[] CreateDefaultShots()
    {
        MainMenuDioramaShot[] shots = new MainMenuDioramaShot[5];

        // 1: Low heroic glide — tree & skylight framed clearly to the RIGHT of the centered menu
        shots[0] = new MainMenuDioramaShot
        {
            StartYawDeg = -32f,
            EndYawDeg = 14f,
            StartRadius = 17.5f,
            EndRadius = 15.5f,
            StartHeight = 2.4f,
            EndHeight = 3.8f,
            LookHeight = 4.2f,
            LateralLookOffset = -4.6f,
            FieldOfView = 58f,
            TriggerEclipsePhase = false,
            ExposeCoreDuringShot = false
        };

        // 2: High sanctum overlook — tree & cracked slab framed to the LEFT of the centered menu
        shots[1] = new MainMenuDioramaShot
        {
            StartYawDeg = 52f,
            EndYawDeg = 98f,
            StartRadius = 18.8f,
            EndRadius = 17.0f,
            StartHeight = 9.2f,
            EndHeight = 7.4f,
            LookHeight = 3.4f,
            LateralLookOffset = 5.0f,
            FieldOfView = 60f,
            TriggerEclipsePhase = false,
            ExposeCoreDuringShot = false
        };

        // 3: Corrupting awakening core arc — blazing crimson core & bark slabs on the RIGHT
        shots[2] = new MainMenuDioramaShot
        {
            StartYawDeg = 132f,
            EndYawDeg = 176f,
            StartRadius = 13.5f,
            EndRadius = 15.2f,
            StartHeight = 4.4f,
            EndHeight = 5.8f,
            LookHeight = 4.8f,
            LateralLookOffset = -4.2f,
            FieldOfView = 56f,
            TriggerEclipsePhase = true,
            ExposeCoreDuringShot = true
        };

        // 4: Wide full-eclipse rim pan — eclipse tree & crimson roots framed to the LEFT
        shots[3] = new MainMenuDioramaShot
        {
            StartYawDeg = 210f,
            EndYawDeg = 258f,
            StartRadius = 18.0f,
            EndRadius = 16.0f,
            StartHeight = 5.6f,
            EndHeight = 3.2f,
            LookHeight = 3.8f,
            LateralLookOffset = 4.8f,
            FieldOfView = 60f,
            TriggerEclipsePhase = true,
            ExposeCoreDuringShot = false
        };

        // 5: Broad return sweep — tree returning to daylight on the RIGHT
        shots[4] = new MainMenuDioramaShot
        {
            StartYawDeg = 288f,
            EndYawDeg = 330f,
            StartRadius = 18.5f,
            EndRadius = 15.8f,
            StartHeight = 7.6f,
            EndHeight = 4.4f,
            LookHeight = 3.8f,
            LateralLookOffset = -4.6f,
            FieldOfView = 58f,
            TriggerEclipsePhase = false,
            ExposeCoreDuringShot = false
        };

        return shots;
    }

    public static void EvaluatePose(
        MainMenuDioramaShot shot,
        Vector3 arenaOrigin,
        float normalizedTime,
        out Vector3 camPos,
        out Vector3 lookTarget)
    {
        float t = Mathf.Clamp01(normalizedTime);
        float smooth = t * t * (3f - (2f * t));
        float blend = Mathf.Lerp(t, smooth, 0.45f);

        float yawDeg = Mathf.Lerp(shot.StartYawDeg, shot.EndYawDeg, blend);
        float radius = Mathf.Lerp(shot.StartRadius, shot.EndRadius, blend);
        float height = Mathf.Lerp(shot.StartHeight, shot.EndHeight, blend);

        float yawRad = yawDeg * Mathf.Deg2Rad;
        float bob = Mathf.Sin(t * Mathf.PI) * 0.22f;

        camPos = arenaOrigin + new Vector3(
            Mathf.Sin(yawRad) * radius,
            height + bob,
            Mathf.Cos(yawRad) * radius
        );

        Vector3 flatToCenter = new Vector3(arenaOrigin.x - camPos.x, 0f, arenaOrigin.z - camPos.z);
        Vector3 camRight = Vector3.Cross(Vector3.up, flatToCenter.normalized);
        lookTarget = arenaOrigin + new Vector3(0f, shot.LookHeight, 0f) + (camRight * shot.LateralLookOffset);
    }
}
