using Lumen.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_UPSCALER_FRAMEWORK && !UNITY_WEBGL && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
using System;
using System.Collections.Generic;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
#if UNITY_EDITOR
using UnityEditor;
#endif
#endif

namespace Lumen.Graphics
{
    public static class IntelXeSSUpscaler
    {
        public const string Name = "Intel XeSS Super Resolution";

#if ENABLE_UPSCALER_FRAMEWORK && !UNITY_WEBGL && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
        internal static int Quality { get; private set; } = 103;
        public static int ExecutedFrames => XeSSNative.ExecutedFrames;

        public static void SetQuality(UpscalePreset preset) => Quality = preset switch
        {
            UpscalePreset.Balanced => 102,
            UpscalePreset.Performance => 101,
            _ => 103
        };

        public static bool IsAvailable(out string reason)
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12)
            { reason = "Intel XeSS potrebuje Windows a Direct3D 12."; return false; }
            return XeSSNative.IsAvailable(out reason);
        }

#if UNITY_EDITOR
        [InitializeOnLoadMethod]
        private static void RegisterEditor() => Register();
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => UpscalerRegistry.Register<XeSSRenderPass>(Name);
#else
        public static int ExecutedFrames => 0;
        public static void SetQuality(UpscalePreset preset) { }
        public static bool IsAvailable(out string reason)
        { reason = "Intel XeSS je voliteľná funkcia Windows HDRP."; return false; }
#endif
    }

#if ENABLE_UPSCALER_FRAMEWORK && !UNITY_WEBGL && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
    [UnityEngine.Scripting.Preserve]
    public sealed class XeSSRenderPass : AbstractUpscaler
    {
        private const uint InvertedDepth = 1u << 1;
        private const uint LdrColor = 1u << 6;
        private const uint AutoExposure = 1u << 8;
        private static readonly ProfilingSampler Profile = new ProfilingSampler("Numerion Intel XeSS");
        private readonly Dictionary<(int Width, int Height, int Quality), Vector2Int> resolutions = new();

        public override string name => IntelXeSSUpscaler.Name;
        public override bool isTemporal => true;
        public override bool supportsSharpening => false;
        public override bool hasQualityMode => true;

        public override IUpscalerContext CreateContext(UpscalerOptions options, Vector2Int displayResolution) =>
            new CameraContext(displayResolution, IntelXeSSUpscaler.Quality);

        public override UpscalerResolutionInfo GetResolutionInfo(Vector2Int displayResolution, UpscalerOptions options)
        {
            if (displayResolution.x < 1 || displayResolution.y < 1 || !IntelXeSSUpscaler.IsAvailable(out _))
                return UpscalerResolutionInfo.Fixed(displayResolution);
            var key = (displayResolution.x, displayResolution.y, IntelXeSSUpscaler.Quality);
            if (!resolutions.TryGetValue(key, out var renderSize))
            {
                if (!XeSSNative.TryGetOptimalSize(displayResolution, key.Quality, out renderSize))
                    return UpscalerResolutionInfo.Fixed(displayResolution);
                if (resolutions.Count >= 32) resolutions.Clear();
                resolutions.Add(key, renderSize);
            }
            return UpscalerResolutionInfo.Fixed(renderSize);
        }

        public override void CalculateJitter(int frameIndex, float upscaleRatio, out Vector2 jitter, out bool allowScaling)
        {
            int phases = Mathf.Max(8, Mathf.RoundToInt(8f * upscaleRatio * upscaleRatio));
            int index = frameIndex % phases + 1;
            jitter = new Vector2(Halton(index, 2) - .5f, Halton(index, 3) - .5f);
            allowScaling = false;
        }

        private static float Halton(int index, int radix)
        {
            float fraction = 1f, value = 0f;
            for (; index > 0; index /= radix)
            {
                fraction /= radix;
                value += fraction * (index % radix);
            }
            return value;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var io = frameData.Get<UpscalingIO>();
            if (!io.cameraColor.IsValid() || io.postUpscaleResolution.x < 1 || io.postUpscaleResolution.y < 1) return;

            var desc = io.cameraColor.GetDescriptor(renderGraph);
            desc.sizeMode = TextureSizeMode.Explicit;
            desc.width = io.postUpscaleResolution.x;
            desc.height = io.postUpscaleResolution.y;
            desc.format = GraphicsFormat.R16G16B16A16_SFloat;
            desc.msaaSamples = MSAASamples.None;
            desc.useMipMap = false;
            desc.autoGenerateMips = false;
            desc.useDynamicScale = false;
            desc.enableRandomWrite = true;
            desc.clearBuffer = false;
            desc.name = "Numerion XeSS output";
            var output = renderGraph.CreateTexture(desc);

            using (var builder = renderGraph.AddUnsafePass<PassData>(IntelXeSSUpscaler.Name, out var data, Profile))
            {
                data.Color = io.cameraColor;
                data.Output = output;
                data.Depth = io.cameraDepth;
                data.Motion = io.motionVectorColor;
                data.Context = io.context as CameraContext;
                data.InputSize = io.preUpscaleResolution;
                data.Jitter = io.subpixelJitter;
                data.Flags = (io.invertedDepth ? InvertedDepth : 0) | (io.hdrInput ? AutoExposure : LdrColor);
                data.Reset = io.resetHistory;
                data.CanExecute = io.numActiveViews == 1 && data.Context != null && data.InputSize.x > 0 && data.InputSize.y > 0
                    && io.cameraDepth.IsValid() && io.motionVectorColor.IsValid();
                float sign = io.motionVectorDirection == UpscalingIO.MotionVectorDirection.PreviousFrameToCurrentFrame ? -1f : 1f;
                data.MotionScale = io.motionVectorDomain == UpscalingIO.MotionVectorDomain.NDC
                    ? sign * new Vector2(io.motionVectorTextureSize.x, io.motionVectorTextureSize.y)
                    : sign * Vector2.one;

                builder.UseTexture(data.Color);
                if (data.CanExecute)
                {
                    builder.UseTexture(data.Depth);
                    builder.UseTexture(data.Motion);
                }
                builder.UseTexture(output, AccessFlags.Write);
                builder.SetRenderFunc(static (PassData pass, UnsafeGraphContext context) => Execute(pass, context));
            }
            io.cameraColor = output;
        }

        private static void Execute(PassData pass, UnsafeGraphContext context)
        {
            CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            // Supply a valid output even when the render-thread plug-in rejects a frame.
            Blitter.BlitCameraTexture(cmd, (RTHandle)pass.Color, (RTHandle)pass.Output, 0f, true);
            if (!pass.CanExecute || !IntelXeSSUpscaler.IsAvailable(out _)) return;

            IntPtr color = ((Texture)pass.Color).GetNativeTexturePtr();
            IntPtr depth = ((Texture)pass.Depth).GetNativeTexturePtr();
            IntPtr motion = ((Texture)pass.Motion).GetNativeTexturePtr();
            IntPtr output = ((Texture)pass.Output).GetNativeTexturePtr();
            if (color == IntPtr.Zero || depth == IntPtr.Zero || motion == IntPtr.Zero || output == IntPtr.Zero) return;

            if (!pass.Context.EnsureInitialized(cmd, pass.Flags, out bool created)) return;
            XeSSNative.Execute(cmd, pass.Context.Native, new XeSSNative.ExecuteData
            {
                Color = color, Depth = depth, Velocity = motion, Output = output,
                JitterX = pass.Jitter.x, JitterY = pass.Jitter.y, Exposure = 1f,
                Reset = created || pass.Reset ? 1u : 0u,
                InputWidth = (uint)pass.InputSize.x, InputHeight = (uint)pass.InputSize.y
            }, pass.MotionScale);
        }

        private sealed class PassData
        {
            public CameraContext Context;
            public TextureHandle Color, Depth, Motion, Output;
            public Vector2Int InputSize;
            public Vector2 Jitter, MotionScale;
            public uint Flags;
            public bool Reset, CanExecute;
        }

        private sealed class CameraContext : IUpscalerContext
        {
            public Vector2Int createdForDisplayResolution { get; }
            public int lastUsedFrame { get; set; }
            public IntPtr Native { get; private set; }
            private readonly int quality;
            private uint flags;

            public CameraContext(Vector2Int displayResolution, int quality)
            { createdForDisplayResolution = displayResolution; this.quality = quality; }

            public bool IsValidForOptions(UpscalerOptions options) => quality == IntelXeSSUpscaler.Quality;

            public bool EnsureInitialized(CommandBuffer cmd, uint requestedFlags, out bool created)
            {
                created = false;
                if (Native != IntPtr.Zero && flags == requestedFlags) return true;
                Cleanup(cmd);
                if (!XeSSNative.TryCreate(out IntPtr handle)) return false;
                Native = handle;
                flags = requestedFlags;
                XeSSNative.Initialize(cmd, Native, createdForDisplayResolution, quality, flags);
                created = true;
                return true;
            }

            public void Cleanup(CommandBuffer cmd)
            {
                if (Native == IntPtr.Zero) return;
                XeSSNative.Destroy(cmd, Native);
                Native = IntPtr.Zero;
            }
        }
    }
#endif
}
