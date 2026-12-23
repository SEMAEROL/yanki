using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki
{
    /// <summary>Çözünürlük ölçeği (DLSS / TAAU ile büyütülür) ve ağır efektleri seçilen kaliteye göre ayarlar.</summary>
    public class QualityController : MonoBehaviour
    {
        [SerializeField] HDAdditionalCameraData cameraData;
        [SerializeField] VolumeProfile profile;
        [SerializeField] float[] renderScale = { 50f, 62f, 77f };
        float scale = 62f;

        public void Apply(int level)
        {
            scale = renderScale[level];
            DynamicResolutionHandler.SetDynamicResScaler(() => scale, DynamicResScalePolicyType.ReturnsPercentage);
            cameraData.allowDynamicResolution = true;
            if (profile.TryGet(out Fog fog)) fog.quality.value = Mathf.Min(level, 1);
            if (profile.TryGet(out ScreenSpaceAmbientOcclusion ao)) ao.quality.value = level;
            QualitySettings.lodBias = level == 0 ? 0.8f : 1.3f;
        }
    }
}
