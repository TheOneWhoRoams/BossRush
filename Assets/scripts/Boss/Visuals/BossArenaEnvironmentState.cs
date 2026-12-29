using UnityEngine;
using UnityEngine.Rendering;

public class BossArenaEnvironmentState
{
    private const float EnvUpdateStep = 0.015f;

    private static readonly int PropSkyTint = Shader.PropertyToID("_SkyTint");
    private static readonly int PropExposure = Shader.PropertyToID("_Exposure");
    private static readonly int PropGroundColor = Shader.PropertyToID("_GroundColor");

    private bool _hasInitialEnv;
    private bool _hasProceduralSkybox;
    private bool _skyHasGroundColor;
    private float _lastEnvEclipse = -1f;

    private AmbientMode _initAmbientMode;
    private Color _initAmbientSky;
    private Color _initAmbientEquator;
    private Color _initAmbientGround;
    private float _initAmbientIntensity;
    private bool _initFogEnabled;
    private FogMode _initFogMode;
    private Color _initFogColor;
    private float _initFogDensity;
    private Material _initSkyboxMat;
    private Color _initSkyTint = new Color(0.5f, 0.5f, 0.5f, 1f);
    private float _initSkyExposure = 1.3f;
    private Color _initSkyGround = new Color(0.369f, 0.349f, 0.341f, 1f);
    private Color _initLightColor = new Color(1.00f, 0.97f, 0.90f, 1f);
    private float _initLightIntensity = 2.65f;

    private Material _skyboxMat;

    public void CaptureInitialEnvironment(Light directionalLight)
    {
        if (_hasInitialEnv == true)
        {
            return;
        }

        _initAmbientMode = RenderSettings.ambientMode;
        _initAmbientSky = RenderSettings.ambientSkyColor;
        _initAmbientEquator = RenderSettings.ambientEquatorColor;
        _initAmbientGround = RenderSettings.ambientGroundColor;
        _initAmbientIntensity = RenderSettings.ambientIntensity;
        _initFogEnabled = RenderSettings.fog;
        _initFogMode = RenderSettings.fogMode;
        _initFogColor = RenderSettings.fogColor;
        _initFogDensity = RenderSettings.fogDensity;
        _initSkyboxMat = RenderSettings.skybox;

        if (directionalLight != null)
        {
            _initLightColor = directionalLight.color;
            _initLightIntensity = directionalLight.intensity;
        }

        _hasInitialEnv = true;
    }

    public void RestoreInitialEnvironment(Light directionalLight)
    {
        if (_hasInitialEnv == false)
        {
            return;
        }

        RenderSettings.ambientMode = _initAmbientMode;
        RenderSettings.ambientSkyColor = _initAmbientSky;
        RenderSettings.ambientEquatorColor = _initAmbientEquator;
        RenderSettings.ambientGroundColor = _initAmbientGround;
        RenderSettings.ambientIntensity = _initAmbientIntensity;
        RenderSettings.fog = _initFogEnabled;
        RenderSettings.fogMode = _initFogMode;
        RenderSettings.fogColor = _initFogColor;
        RenderSettings.fogDensity = _initFogDensity;
        RenderSettings.skybox = _initSkyboxMat;

        if (directionalLight != null)
        {
            directionalLight.color = _initLightColor;
            directionalLight.intensity = _initLightIntensity;
        }

        _lastEnvEclipse = -1f;
    }

    public void InitializeSkyboxMaterial()
    {
        if (_initSkyboxMat == null)
        {
            return;
        }
        if (_initSkyboxMat.HasProperty(PropSkyTint) == false || _initSkyboxMat.HasProperty(PropExposure) == false)
        {
            return;
        }

        _skyboxMat = new Material(_initSkyboxMat);
        _skyboxMat.name = _initSkyboxMat.name + "_RuntimeEclipse";
        _initSkyTint = _skyboxMat.GetColor(PropSkyTint);
        _initSkyExposure = _skyboxMat.GetFloat(PropExposure);
        _skyHasGroundColor = _skyboxMat.HasProperty(PropGroundColor);
        if (_skyHasGroundColor == true)
        {
            _initSkyGround = _skyboxMat.GetColor(PropGroundColor);
        }

        _hasProceduralSkybox = true;
        RenderSettings.skybox = _skyboxMat;
    }

    public void ApplyRuntimeSkybox()
    {
        if (_skyboxMat != null)
        {
            RenderSettings.skybox = _skyboxMat;
        }
    }

    public void ApplyLightingIfChanged(float eclipseProgress, float eased, bool forceEnv, Light directionalLight)
    {
        if (directionalLight != null)
        {
            directionalLight.color = Color.Lerp(new Color(1.00f, 0.97f, 0.90f, 1f), new Color(0.70f, 0.46f, 0.84f, 1f), eased);
            directionalLight.intensity = Mathf.Lerp(2.65f, 0.55f, eased);
        }

        if (forceEnv == false && Mathf.Abs(eclipseProgress - _lastEnvEclipse) < EnvUpdateStep)
        {
            return;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.46f, 0.54f, 0.66f, 1f), new Color(0.055f, 0.030f, 0.075f, 1f), eased);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.28f, 0.32f, 0.40f, 1f), new Color(0.032f, 0.018f, 0.042f, 1f), eased);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.15f, 0.16f, 0.20f, 1f), new Color(0.014f, 0.010f, 0.020f, 1f), eased);
        RenderSettings.ambientIntensity = 1.0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(new Color(0.14f, 0.17f, 0.24f, 1f), new Color(0.025f, 0.014f, 0.038f, 1f), eased);
        RenderSettings.fogDensity = Mathf.Lerp(0.0068f, 0.0072f, eased);

        if (_hasProceduralSkybox == true && _skyboxMat != null)
        {
            _skyboxMat.SetColor(PropSkyTint, Color.Lerp(_initSkyTint, new Color(0.06f, 0.025f, 0.09f, 1f), eased));
            _skyboxMat.SetFloat(PropExposure, Mathf.Lerp(_initSkyExposure, 0.25f, eased));
            if (_skyHasGroundColor == true)
            {
                _skyboxMat.SetColor(PropGroundColor, Color.Lerp(_initSkyGround, new Color(0.02f, 0.01f, 0.035f, 1f), eased));
            }
        }

        _lastEnvEclipse = eclipseProgress;
    }

    public void Dispose()
    {
        BossVfxMaterialUtility.DestroyMaterial(ref _skyboxMat);
        _hasProceduralSkybox = false;
        _lastEnvEclipse = -1f;
    }
}
