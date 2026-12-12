using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 모든 씬의 Main Camera에 URP Bloom·인디고 비네팅·색감 보정을 적용한다.
// Canvas가 ScreenSpaceCamera일 때 픽셀아트 광원(가로등·유령 영기·달빛·기억 해금)에 부드러운 발광을 더한다.
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class AtmosphereVolume : MonoBehaviour
{
    [SerializeField] float baseBloomIntensity = 0.24f;
    [SerializeField] float bloomThreshold = 0.96f;
    [SerializeField] float bloomScatter = 0.60f;
    [SerializeField] float vignetteIntensity = 0.17f;

    static AtmosphereVolume active;

    Volume volume;
    VolumeProfile runtimeProfile;
    Bloom bloom;
    float pulseBoost;
    float pulseTimer;
    float pulseDuration;

    public static void PulseBloom(float boost, float duration = 0.45f)
    {
        if (active == null) return;
        active.pulseBoost = Mathf.Max(active.pulseBoost, boost);
        active.pulseDuration = Mathf.Max(0.05f, duration);
        active.pulseTimer = active.pulseDuration;
    }

    void OnEnable()
    {
        active = this;
        var cam = GetComponent<Camera>();
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }

        volume = GetComponent<Volume>();
        if (volume == null) volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;

        if (runtimeProfile == null)
        {
            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.name = "MuudangRuntimePostProcess";
            runtimeProfile.hideFlags = HideFlags.DontSave;

            bloom = runtimeProfile.Add<Bloom>(true);
            bloom.threshold.Override(bloomThreshold);
            bloom.intensity.Override(baseBloomIntensity);
            bloom.scatter.Override(bloomScatter);
            bloom.tint.Override(new Color(1f, 0.96f, 0.92f, 1f));

            var vignette = runtimeProfile.Add<Vignette>(true);
            vignette.color.Override(new Color32(26, 18, 42, 255));
            vignette.intensity.Override(vignetteIntensity);
            vignette.smoothness.Override(0.48f);

            var color = runtimeProfile.Add<ColorAdjustments>(true);
            color.contrast.Override(0f);
            color.saturation.Override(3f);
        }
        volume.sharedProfile = runtimeProfile;
    }

    void Update()
    {
        if (bloom == null) return;
        if (pulseTimer > 0f)
        {
            pulseTimer = Mathf.Max(0f, pulseTimer - Time.deltaTime);
            float t = pulseDuration > 0f ? pulseTimer / pulseDuration : 0f;
            bloom.intensity.Override(baseBloomIntensity + pulseBoost * t * t);
            if (pulseTimer <= 0f) pulseBoost = 0f;
        }
        else if (!Mathf.Approximately(bloom.intensity.value, baseBloomIntensity))
        {
            bloom.intensity.Override(baseBloomIntensity);
        }
    }

    void OnDisable()
    {
        if (active == this) active = null;
        if (volume != null && volume.sharedProfile == runtimeProfile) volume.sharedProfile = null;
        if (runtimeProfile != null)
        {
            if (Application.isPlaying) Destroy(runtimeProfile);
            else DestroyImmediate(runtimeProfile);
            runtimeProfile = null;
            bloom = null;
        }
    }
}
