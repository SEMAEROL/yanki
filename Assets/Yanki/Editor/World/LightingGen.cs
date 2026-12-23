using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki.EditorTools
{
    /// <summary>Gökyüzü, ay, sis, su ve görüntü işleme (post-process) profilleri.</summary>
    public static class LightingGen
    {
        public const float NightEV = 3.0f;

        static VolumeProfile Profile(string name)
        {
            string path = $"Assets/Yanki/Settings/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            return p;
        }

        static T Add<T>(VolumeProfile p) where T : VolumeComponent
        {
            var c = p.Add<T>();
            c.name = typeof(T).Name;
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }

        static Volume MakeVolume(Transform parent, string name, VolumeProfile p, float priority, float weight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true; v.priority = priority; v.weight = weight; v.sharedProfile = p;
            return v;
        }

        public class Rig { public Light moon, sun; public Volume night, dawn, danger, hurt, water, memory; public VolumeProfile nightProfile; public WaterSurface lake; }

        public static Rig Build(Transform parent)
        {
            var rig = new Rig();
            var night = rig.nightProfile = Profile("Gece");
            var env = Add<VisualEnvironment>(night);
            env.skyType.Override((int)SkyType.HDRI);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            var sky = Add<HDRISky>(night);
            sky.hdriSky.Override(AssetDatabase.LoadAssetAtPath<Cubemap>(Mats.Art + "Sky/qwantani_moonrise_puresky.exr"));
            sky.skyIntensityMode.Override(SkyIntensityMode.Lux);
            sky.desiredLuxValue.Override(5f);
            sky.rotation.Override(150f);
            var exp = Add<Exposure>(night);
            exp.mode.Override(ExposureMode.Fixed);
            exp.fixedExposure.Override(NightEV);
            var fog = Add<Fog>(night);
            fog.enabled.Override(true);
            fog.meanFreePath.Override(46f);
            fog.baseHeight.Override(-1.5f);
            fog.maximumHeight.Override(55f);
            fog.enableVolumetricFog.Override(true);
            fog.albedo.Override(new Color(0.72f, 0.82f, 0.95f));
            fog.anisotropy.Override(0.55f);
            fog.depthExtent.Override(70f);
            fog.quality.Override(1);
            fog.globalLightProbeDimmer.Override(1f);
            var shadows = Add<HDShadowSettings>(night);
            shadows.maxShadowDistance.Override(95f);
            shadows.cascadeShadowSplitCount.Override(3);
            var ao = Add<ScreenSpaceAmbientOcclusion>(night);
            ao.intensity.Override(1.6f); ao.radius.Override(1.6f); ao.directLightingStrength.Override(0.25f);
            var ssr = Add<ScreenSpaceReflection>(night);
            ssr.enabled.Override(true); ssr.minSmoothness = 0.62f; ssr.smoothnessFadeStart = 0.72f; ssr.quality.Override(0);
            var contact = Add<ContactShadows>(night);
            contact.enable.Override(true); contact.length.Override(0.12f); contact.maxDistance.Override(18f); contact.fadeDistance.Override(4f);
            var tone = Add<Tonemapping>(night); tone.mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(night); bloom.intensity.Override(0.22f); bloom.scatter.Override(0.72f); bloom.threshold.Override(0f); bloom.quality.Override(1);
            var color = Add<ColorAdjustments>(night); color.saturation.Override(-6f); color.contrast.Override(10f); color.postExposure.Override(0f);
            var smh = Add<ShadowsMidtonesHighlights>(night);
            smh.shadows.Override(new Vector4(0.92f, 1.0f, 1.12f, 0.0f)); smh.highlights.Override(new Vector4(1.05f, 1.0f, 0.93f, 0f));
            var vig = Add<Vignette>(night); vig.intensity.Override(0.27f); vig.smoothness.Override(0.45f);
            var grain = Add<FilmGrain>(night); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.22f); grain.response.Override(0.8f);
            var ca = Add<ChromaticAberration>(night); ca.intensity.Override(0.05f); ca.quality.Override(0);
            var mb = Add<MotionBlur>(night); mb.intensity.Override(0.25f); mb.quality.Override(0);
            var water = Add<WaterRendering>(night); water.enable.Override(true);
            rig.night = MakeVolume(parent, "Gece", night, 0, 1);

            var memory = Profile("Hatira");
            var mc = Add<ColorAdjustments>(memory); mc.saturation.Override(9f); mc.contrast.Override(6f); mc.colorFilter.Override(new Color(1f, 0.965f, 0.9f));
            var mbm = Add<Bloom>(memory); mbm.intensity.Override(0.3f);
            var mg = Add<FilmGrain>(memory); mg.intensity.Override(0.38f);
            rig.memory = MakeVolume(parent, "Hatira", memory, 5, 0);

            var danger = Profile("Tehlike");
            var dv = Add<Vignette>(danger); dv.intensity.Override(0.42f); dv.color.Override(new Color(0.05f, 0f, 0f));
            var dc = Add<ColorAdjustments>(danger); dc.saturation.Override(-28f); dc.contrast.Override(20f);
            var da = Add<ChromaticAberration>(danger); da.intensity.Override(0.28f);
            rig.danger = MakeVolume(parent, "Tehlike", danger, 10, 0);

            var hurt = Profile("Yara");
            var hv = Add<Vignette>(hurt); hv.intensity.Override(0.55f); hv.color.Override(new Color(0.35f, 0.0f, 0.0f)); hv.smoothness.Override(0.7f);
            var hc = Add<ChromaticAberration>(hurt); hc.intensity.Override(0.8f);
            rig.hurt = MakeVolume(parent, "Yara", hurt, 20, 0);

            var under = Profile("SuAlti");
            var uf = Add<Fog>(under); uf.meanFreePath.Override(5f); uf.maximumHeight.Override(60f); uf.albedo.Override(new Color(0.10f, 0.32f, 0.27f));
            var uc = Add<ColorAdjustments>(under); uc.colorFilter.Override(new Color(0.45f, 0.9f, 0.8f));
            var ul = Add<LensDistortion>(under); ul.intensity.Override(-0.25f);
            rig.water = MakeVolume(parent, "Su alti", under, 30, 0);

            var dawn = Profile("Safak");
            var ds = Add<HDRISky>(dawn);
            ds.desiredLuxValue.Override(17f);
            var df = Add<Fog>(dawn); df.meanFreePath.Override(170f); df.albedo.Override(new Color(1f, 0.86f, 0.74f)); df.maximumHeight.Override(40f);
            var dcg = Add<ColorAdjustments>(dawn); dcg.saturation.Override(8f); dcg.colorFilter.Override(new Color(1f, 0.93f, 0.85f)); dcg.contrast.Override(4f);
            rig.dawn = MakeVolume(parent, "Safak", dawn, 8, 0);

            rig.moon = Directional(parent, "Ay", new Color(0.62f, 0.76f, 1f), 17f, new Vector3(33f, 38f, 0f));
            rig.sun = Directional(parent, "Safak gunesi", new Color(1f, 0.68f, 0.42f), 34f, new Vector3(6f, 188f, 0f));
            rig.sun.enabled = false;
            rig.lake = Lake(parent);
            EditorUtility.SetDirty(night);
            return rig;
        }

        static Light Directional(Transform parent, string name, Color c, float lux, Vector3 euler)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            var hd = go.AddComponent<HDAdditionalLightData>();
            l.lightUnit = LightUnit.Lux;
            l.intensity = lux; l.color = c;
            l.shadows = LightShadows.Soft;
            hd.SetShadowResolutionOverride(true); hd.SetShadowResolution(2048);
            hd.angularDiameter = 0.9f;
            hd.affectsVolumetric = true; hd.volumetricDimmer = 1f;
            hd.useContactShadow.useOverride = true; hd.useContactShadow.@override = true;
            return l;
        }

        static WaterSurface Lake(Transform parent)
        {
            var go = new GameObject("Gol");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0, TerrainGen.LakeLevel, 0);
            var w = go.AddComponent<WaterSurface>();
            w.surfaceType = WaterSurfaceType.OceanSeaLake;
            w.geometryType = WaterGeometryType.Infinite;
            w.repetitionSize = 90f; w.largeWindSpeed = 9f; w.largeChaos = 0.9f; w.largeBand0Multiplier = 0.35f; w.largeBand1Multiplier = 0.55f;
            w.ripples = true; w.ripplesWindSpeed = 4.5f;
            w.refractionColor = new Color(0.05f, 0.16f, 0.13f); w.absorptionDistance = 1.1f; w.maxRefractionDistance = 0.4f;
            w.scatteringColor = new Color(0.012f, 0.035f, 0.028f);
            w.ambientScattering = 0.25f; w.directLightBodyScattering = 0.3f; w.directLightTipScattering = 0.25f;
            w.startSmoothness = 0.95f; w.endSmoothness = 0.86f;
            w.caustics = false; w.foam = false; w.underWater = false; w.tessellation = true; w.maxTessellationFactor = 2f;
            return w;
        }

        /// <summary>Noktasal veya spot ışık; şiddet kandela cinsindendir.</summary>
        public static Light Punctual(Transform parent, string name, Vector3 local, Color c, float candela, float range, bool shadow, float spotAngle = 0f, int shadowRes = 512, float volumetric = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var l = go.AddComponent<Light>();
            l.type = spotAngle > 0 ? LightType.Spot : LightType.Point;
            var hd = go.AddComponent<HDAdditionalLightData>();
            l.lightUnit = LightUnit.Candela;
            l.intensity = candela; l.color = c; l.range = range;
            if (spotAngle > 0) { l.spotAngle = spotAngle; l.innerSpotAngle = spotAngle * 0.6f; }
            l.shadows = shadow ? LightShadows.Soft : LightShadows.None;
            if (shadow) { hd.SetShadowResolutionOverride(true); hd.SetShadowResolution(shadowRes); hd.shadowNearPlane = 0.08f; hd.SetShadowFadeDistance(45f); }
            hd.affectsVolumetric = volumetric > 0; hd.volumetricDimmer = volumetric;
            hd.shapeRadius = 0.04f;
            hd.fadeDistance = 90f;
            return l;
        }
    }
}
