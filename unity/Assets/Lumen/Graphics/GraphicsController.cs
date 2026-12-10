using System;
using Lumen.Runtime;
using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumen.Graphics
{
    public enum RenderMode { Raster, RayTracing, PathTracing }

    /// <summary>Native HDRP effects. A selected mode is accepted only when its actual runtime prerequisites are present.</summary>
    public sealed class GraphicsController : MonoBehaviour
    {
        public RenderMode Mode { get; private set; } = RenderMode.Raster;
        public bool IsPhotoMode => Mode == RenderMode.PathTracing;
        public event Action<bool> PhotoModeChanged;
        public string LastStatus { get; private set; } = "HDRP · rasterizácia";
        public const int PhotoSamples = 64;
        public RenderUpscaler ActiveUpscaler { get; private set; }
        public string UpscalingStatus { get; private set; } = "Natívne rozlíšenie";

        private Volume volume;
        private VolumeProfile profile;
        private PathTracing pathTracing;
        private ScreenSpaceReflection reflections;
        private GlobalIllumination illumination;
        private HDAdditionalCameraData cameraData;
        private Camera gameCamera;
        private RenderMode previousGameplayMode = RenderMode.Raster;
        private Light sun;
        private RenderUpscaler preferredUpscaler;
        private UpscalePreset preferredPreset;
        private RenderPipeline observedPipeline;
        private bool observedXR;

        public static GraphicsController Create(Camera camera)
        {
            if (!camera) throw new ArgumentNullException(nameof(camera));
            var holder = new GameObject("LUMEN / HDRP graphics");
            var controller = holder.AddComponent<GraphicsController>();
            controller.Initialize(camera);
            return controller;
        }

        private void Initialize(Camera camera)
        {
            gameCamera = camera;
            cameraData = camera.GetComponent<HDAdditionalCameraData>() ?? camera.gameObject.AddComponent<HDAdditionalCameraData>();
            cameraData.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            cameraData.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            cameraData.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            cameraData.dithering = true;
            cameraData.stopNaNs = true;
            cameraData.volumeLayerMask = 1;
            cameraData.customRenderingSettings = true;
            SetCameraFrameFeature(FrameSettingsField.RayTracing, false);
            SetCameraFrameFeature(FrameSettingsField.SSR, true);
            SetCameraFrameFeature(FrameSettingsField.SSGI, false);
            SetCameraFrameFeature(FrameSettingsField.SSAO, true);

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 50; volume.weight = 1;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Lumen runtime HDRP profile";
            volume.sharedProfile = profile;

            var environment = profile.Add<VisualEnvironment>(true);
            environment.skyType.Override(3); // GradientSky's documented SkyUniqueID.
            environment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            var sky = profile.Add<GradientSky>(true);
            sky.top.Override(new Color(0.19f, 0.43f, 0.74f));
            sky.middle.Override(new Color(0.57f, 0.78f, 0.89f));
            sky.bottom.Override(new Color(0.95f, 0.85f, 0.72f));
            sky.gradientDiffusion.Override(1.3f);
            sky.skyIntensityMode.Override(SkyIntensityMode.Lux);
            sky.desiredLuxValue.Override(18000);

            var exposure = profile.Add<Exposure>(true);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(13.2f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.14f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.62f);
            var occlusion = profile.Add<ScreenSpaceAmbientOcclusion>(true);
            occlusion.intensity.Override(0.85f);
            occlusion.radius.Override(1.1f);
            occlusion.directLightingStrength.Override(0.12f);
            occlusion.temporalAccumulation.Override(true);
            occlusion.rayTracing.Override(false);
            var color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(5);
            color.saturation.Override(12);
            var fog = profile.Add<Fog>(true);
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(false);
            fog.meanFreePath.Override(170);
            fog.baseHeight.Override(-18);
            fog.maximumHeight.Override(10);
            fog.maxFogDistance.Override(500);
            fog.tint.Override(new Color(0.70f, 0.83f, 0.91f));

            reflections = profile.Add<ScreenSpaceReflection>(true);
            reflections.enabled.Override(true);
            reflections.tracing.Override(RayCastingMode.RayMarching);
            reflections.reflectSky.Override(true);
            reflections.minSmoothness = 0.55f;
            reflections.smoothnessFadeStart = 0.7f;
            illumination = profile.Add<GlobalIllumination>(true);
            illumination.enable.Override(false);
            illumination.tracing.Override(RayCastingMode.RayMarching);
            pathTracing = profile.Add<PathTracing>(true);
            pathTracing.enable.Override(false);
            pathTracing.maximumSamples.Override(PhotoSamples);
            pathTracing.minimumDepth.Override(1);
            pathTracing.maximumDepth.Override(4);
            pathTracing.maximumIntensity.Override(10);
            pathTracing.layerMask.Override(~0);
            var raySettings = profile.Add<RayTracingSettings>(true);
            raySettings.rayBias.Override(0.001f);
            raySettings.cullingDistance.Override(180);
            raySettings.extendCameraCulling.Override(true);

            var lightObject = new GameObject("Lumen / Afternoon sun");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.rotation = Quaternion.Euler(43, -32, 0);
            sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1, 0.92f, 0.80f);
            sun.lightUnit = LightUnit.Lux;
            sun.intensity = 55000;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.25f;
            lightObject.AddComponent<HDAdditionalLightData>();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1;
            LastStatus = "HDRP · rasterizácia · odrazy v obraze";
            RefreshUpscaling();
        }

        public bool UpscalingAvailable(RenderUpscaler upscaler, out string reason)
        {
            if (upscaler == RenderUpscaler.Native)
            { reason = "Natívne rozlíšenie"; return true; }
            if (upscaler != RenderUpscaler.Dlss && upscaler != RenderUpscaler.Fsr2 && upscaler != RenderUpscaler.XeSS)
            { reason = "Neznáma metóda škálovania."; return false; }
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor)
            { reason = "Toto škálovanie je dostupné vo Windows."; return false; }
            var api = SystemInfo.graphicsDeviceType;
            if (api == GraphicsDeviceType.Null)
            { reason = "Grafické zariadenie nie je dostupné."; return false; }
            if (api != GraphicsDeviceType.Direct3D12 && (upscaler != RenderUpscaler.Dlss || api != GraphicsDeviceType.Direct3D11))
            { reason = "Pre tento režim spusti hru cez DirectX 12."; return false; }

            string feature = upscaler switch
            {
                RenderUpscaler.Dlss => "DLSS",
                RenderUpscaler.Fsr2 => "FSR2",
                _ => IntelXeSSUpscaler.Name
            };
            var asset = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset;
            if (!asset)
            { reason = "Aktívny renderovací pipeline nie je HDRP."; return false; }
            var settings = asset.currentPlatformRenderPipelineSettings.dynamicResolutionSettings;
            if (!settings.enabled || settings.advancedUpscalerNames == null || !settings.advancedUpscalerNames.Contains(feature))
            { reason = feature + " nie je povolené v aktívnom HDRP profile."; return false; }
            if (!(RenderPipelineManager.currentPipeline is HDRenderPipeline))
            { reason = "HDRP sa ešte inicializuje."; return false; }

            if (upscaler == RenderUpscaler.XeSS) return IntelXeSSUpscaler.IsAvailable(out reason);
            bool detected = upscaler == RenderUpscaler.Dlss
                ? HDDynamicResolutionPlatformCapabilities.DLSSDetected
                : HDDynamicResolutionPlatformCapabilities.FSR2Detected;
            reason = detected ? UpscalerName(upscaler) + " · " + SystemInfo.graphicsDeviceName
                : upscaler == RenderUpscaler.Dlss
                    ? "DLSS vyžaduje rozpoznanú kartu GeForce RTX a kompatibilný ovládač."
                    : "HDRP na tomto zariadení nezistil podporu FSR 2.";
            return detected;
        }

        public void SetUpscalingPreference(RenderUpscaler upscaler, UpscalePreset preset)
        {
            if (upscaler == preferredUpscaler && preset == preferredPreset) return;
            preferredUpscaler = upscaler;
            preferredPreset = preset;
            RefreshUpscaling();
        }

        public static string UpscalerName(RenderUpscaler upscaler) => upscaler switch
        {
            RenderUpscaler.Dlss => "NVIDIA DLSS Super Resolution",
            RenderUpscaler.Fsr2 => "AMD FSR 2",
            RenderUpscaler.XeSS => IntelXeSSUpscaler.Name,
            _ => "Natívne rozlíšenie"
        };

        public static string UpscalePresetName(UpscalePreset preset) => preset switch
        {
            UpscalePreset.Balanced => "Vyvážená",
            UpscalePreset.Performance => "Výkon",
            _ => "Kvalita"
        };

        private void LateUpdate()
        {
            if (preferredUpscaler != RenderUpscaler.Native &&
                (observedPipeline != RenderPipelineManager.currentPipeline || observedXR != UnityEngine.XR.XRSettings.isDeviceActive
                    || ActiveUpscaler == RenderUpscaler.XeSS && !IntelXeSSUpscaler.IsAvailable(out _)))
                RefreshUpscaling();
        }

        private void RefreshUpscaling()
        {
            observedPipeline = RenderPipelineManager.currentPipeline;
            observedXR = UnityEngine.XR.XRSettings.isDeviceActive;
            ActiveUpscaler = RenderUpscaler.Native;
            if (preferredUpscaler == RenderUpscaler.Native)
                UpscalingStatus = "Natívne rozlíšenie";
            else if (IsPhotoMode || observedXR)
                UpscalingStatus = IsPhotoMode ? "Natívne rozlíšenie počas fotorežimu" : "Natívne rozlíšenie počas VR";
            else if (!UpscalingAvailable(preferredUpscaler, out string reason))
                UpscalingStatus = "Natívne rozlíšenie · " + reason;
            else
            {
                ActiveUpscaler = preferredUpscaler;
                UpscalingStatus = UpscalerName(ActiveUpscaler) + " · " + UpscalePresetName(preferredPreset);
            }

            bool dlss = ActiveUpscaler == RenderUpscaler.Dlss;
            bool fsr2 = ActiveUpscaler == RenderUpscaler.Fsr2;
            bool xess = ActiveUpscaler == RenderUpscaler.XeSS;
            gameCamera.allowDynamicResolution = cameraData.allowDynamicResolution = dlss || fsr2 || xess;
            cameraData.allowDeepLearningSuperSampling = dlss;
            cameraData.allowFidelityFX2SuperResolution = fsr2;
            if (xess) IntelXeSSUpscaler.SetQuality(preferredPreset);
            if (dlss)
            {
                cameraData.deepLearningSuperSamplingUseCustomQualitySettings = true;
                cameraData.deepLearningSuperSamplingUseCustomAttributes = true;
                cameraData.deepLearningSuperSamplingUseOptimalSettings = true;
                cameraData.deepLearningSuperSamplingQuality = (uint)(preferredPreset switch
                {
                    UpscalePreset.Balanced => UnityEngine.NVIDIA.DLSSQuality.Balanced,
                    UpscalePreset.Performance => UnityEngine.NVIDIA.DLSSQuality.MaximumPerformance,
                    _ => UnityEngine.NVIDIA.DLSSQuality.MaximumQuality
                });
            }
            if (fsr2)
            {
                cameraData.fidelityFX2SuperResolutionUseCustomQualitySettings = true;
                cameraData.fidelityFX2SuperResolutionUseOptimalSettings = true;
                cameraData.fidelityFX2SuperResolutionQuality = (uint)(preferredPreset switch
                {
                    UpscalePreset.Balanced => UnityEngine.AMD.FSR2Quality.Balanced,
                    UpscalePreset.Performance => UnityEngine.AMD.FSR2Quality.Performance,
                    _ => UnityEngine.AMD.FSR2Quality.Quality
                });
            }
        }

        public bool RayTracingAvailable(out string reason)
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive)
            { reason = "VR používa HDRP rasterizáciu. DXR a fotorežim môžeš zapnúť po návrate na monitor."; return false; }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            { reason = "Server bez grafického zariadenia."; return false; }
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor)
            { reason = "Táto HDRP verzia používa ray tracing na Windows s DirectX 12."; return false; }
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12)
            { reason = "Ray tracing vyžaduje DirectX 12. Spusť hru s -force-d3d12."; return false; }
            if (!SystemInfo.supportsRayTracing)
            { reason = "Grafická karta alebo jej ovládač nepodporuje hardvérový ray tracing (DXR)."; return false; }
            var asset = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset;
            if (!asset)
            { reason = "Aktívny renderovací pipeline nie je HDRP."; return false; }
            var settings = asset.currentPlatformRenderPipelineSettings;
            if (!settings.supportRayTracing)
            { reason = "Ray tracing nie je povolený v aktívnom HDRP nastavení projektu."; return false; }
            if (!(RenderPipelineManager.currentPipeline is HDRenderPipeline pipeline))
            { reason = "HDRP sa ešte inicializuje. Skús režim zapnúť po prvom vykreslenom snímku."; return false; }
            if (!pipeline.rayTracingSupported)
            { reason = "HDRP nepovolil ray tracing pre aktuálnu kombináciu grafického zariadenia, ovládača a nastavenia."; return false; }
            reason = "DXR · " + SystemInfo.graphicsDeviceName;
            return true;
        }

        public bool TrySetMode(RenderMode mode, out string message)
        {
            if (!Enum.IsDefined(typeof(RenderMode), mode))
            { message = "Neznámy grafický režim."; return false; }
            if (mode != RenderMode.Raster && !RayTracingAvailable(out message)) return false;
            if (mode == RenderMode.RayTracing)
            {
                var asset = (HDRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
                var settings = asset.currentPlatformRenderPipelineSettings;
                if (!settings.supportSSR || !settings.supportSSGI)
                { message = "Aktívny HDRP profil nemá povolené odrazy a globálne osvetlenie."; return false; }
            }
            bool wasPhoto = IsPhotoMode;
            if (mode == RenderMode.PathTracing && !wasPhoto) previousGameplayMode = Mode;
            Mode = mode;
            pathTracing.enable.Override(mode == RenderMode.PathTracing);
            bool rayGameplay = mode == RenderMode.RayTracing;
            reflections.enabled.Override(mode != RenderMode.PathTracing);
            reflections.tracing.Override(rayGameplay ? RayCastingMode.RayTracing : RayCastingMode.RayMarching);
            illumination.enable.Override(rayGameplay);
            illumination.tracing.Override(rayGameplay ? RayCastingMode.RayTracing : RayCastingMode.RayMarching);
            if (rayGameplay)
            {
                var settings = ((HDRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).currentPlatformRenderPipelineSettings;
                var quality = settings.supportedRayTracingMode == RenderPipelineSettings.SupportedRayTracingMode.Performance
                    ? RayTracingMode.Performance : RayTracingMode.Quality;
                reflections.mode.Override(quality);
                illumination.mode.Override(quality);
                reflections.sampleCount.Override(1);
                illumination.sampleCount.Override(1);
                reflections.rayLength = 80;
                illumination.rayLength = 60;
                reflections.denoise = true;
                illumination.denoise = true;
            }
            SetCameraFrameFeature(FrameSettingsField.RayTracing, mode != RenderMode.Raster);
            SetCameraFrameFeature(FrameSettingsField.SSR, mode != RenderMode.PathTracing);
            SetCameraFrameFeature(FrameSettingsField.SSGI, rayGameplay);
            cameraData.antialiasing = mode == RenderMode.PathTracing
                ? HDAdditionalCameraData.AntialiasingMode.None
                : HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            RefreshUpscaling();
            WorldAnimation.Frozen = IsPhotoMode;
            if (RenderPipelineManager.currentPipeline is HDRenderPipeline pipeline) pipeline.ResetPathTracing();
            if (wasPhoto != IsPhotoMode) PhotoModeChanged?.Invoke(IsPhotoMode);
            message = mode == RenderMode.PathTracing
                ? $"Path tracing · {PhotoSamples} vzoriek · pohyb pozastavený · Esc ukončí fotorežim."
                : rayGameplay ? "DXR aktívny · ray-traced odrazy a globálne osvetlenie."
                : "HDRP · rasterizácia · odrazy v obraze";
            LastStatus = message;
            return true;
        }

        public bool ExitPhotoMode(out string message)
        {
            if (TrySetMode(previousGameplayMode, out message)) return true;
            return TrySetMode(RenderMode.Raster, out message);
        }

        public void ResetPhotoAccumulation()
        { if (RenderPipelineManager.currentPipeline is HDRenderPipeline pipeline) pipeline.ResetPathTracing(); }

        private void SetCameraFrameFeature(FrameSettingsField field, bool enabled)
        {
            cameraData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field] = true;
            cameraData.renderingPathCustomFrameSettings.SetEnabled(field, enabled);
        }

        private void OnDestroy()
        {
            WorldAnimation.Frozen = false;
            if (profile)
            {
                foreach (var component in profile.components) if (component) Destroy(component);
                Destroy(profile);
            }
        }
    }
}
