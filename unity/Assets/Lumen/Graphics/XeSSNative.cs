#if ENABLE_UPSCALER_FRAMEWORK && !UNITY_WEBGL && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Graphics
{
    // Interop layouts follow the Intel XeSS Unity v2.0.5 D3D12 wrapper and its XeSS 2.0.1 SDK.
    // https://github.com/GameTechDev/XeSSUnityPlugin/releases/tag/v2.0.5
    internal static class XeSSNative
    {
        private const string UnityPlugin = "XeSSRenderingPlugin";
        private const string Sdk = "libxess";
        private const int PluginEvent = 1;
        private const int NoResult = -1000;
        private const int ManagedError = -1001;
        private static readonly RenderCallback Dispatch = HandleRenderEvent;
        private static readonly IntPtr DispatchPointer = Marshal.GetFunctionPointerForDelegate(Dispatch);
        private static RenderCallback initCallback, executeCallback;
        private static IntPtr destroyCallback;
        private static bool probed, supported;
        private static string supportMessage;
        private static int renderFailure, frames;

        internal static int ExecutedFrames => Volatile.Read(ref frames);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            probed = supported = false;
            supportMessage = null;
            Volatile.Write(ref frames, 0);
            Volatile.Write(ref renderFailure, 0);
        }

        internal static bool IsAvailable(out string reason)
        {
            int failed = Volatile.Read(ref renderFailure);
            if (failed < 0)
            {
                reason = $"XeSS prestalo vykresľovať (chyba {failed}).";
                return false;
            }
            if (!probed) Probe();
            reason = supportMessage;
            return supported;
        }

        private static void Probe()
        {
            probed = true;
            try
            {
                if (IntPtr.Size != 8 || !UnityPluginLoaded())
                {
                    supportMessage = "Chýba načítaný doplnok Intel XeSS pre Windows x64.";
                    return;
                }
                if (GetVersion(out var version) < 0 || version.Major != 2 || version.Minor != 0 || version.Patch != 1)
                {
                    supportMessage = "Intel XeSS vyžaduje runtime SDK 2.0.1 z overeného balíka.";
                    return;
                }

                int result = CreateContext(out IntPtr context);
                if (result < 0 || context == IntPtr.Zero)
                {
                    supportMessage = $"Zariadenie alebo ovládač odmietli Intel XeSS (chyba {result}).";
                    return;
                }
                DestroyContext(context);

                initCallback = Marshal.GetDelegateForFunctionPointer<RenderCallback>(GetInitEvent());
                executeCallback = Marshal.GetDelegateForFunctionPointer<RenderCallback>(GetExecuteEvent());
                destroyCallback = GetDestroyEvent();
                supported = destroyCallback != IntPtr.Zero;
                supportMessage = supported ? "Intel XeSS 2.0.1 · " + SystemInfo.graphicsDeviceName : "Doplnok Intel XeSS nemá požadované funkcie.";
            }
            catch (DllNotFoundException) { supportMessage = "Intel XeSS vyžaduje nainštalovaný voliteľný doplnok."; }
            catch (EntryPointNotFoundException) { supportMessage = "Nainštalovaný doplnok Intel XeSS má nekompatibilné rozhranie."; }
            catch (BadImageFormatException) { supportMessage = "Intel XeSS vyžaduje 64-bitový doplnok pre Windows."; }
            catch (ArgumentException) { supportMessage = "Doplnok Intel XeSS nemá platné vykresľovacie funkcie."; }
        }

        internal static bool TryCreate(out IntPtr context)
        {
            int result = CreateContext(out context);
            if (result >= 0 && context != IntPtr.Zero) return true;
            Volatile.Write(ref renderFailure, result < 0 ? result : ManagedError);
            return false;
        }

        internal static bool TryGetOptimalSize(Vector2Int display, int quality, out Vector2Int renderSize)
        {
            renderSize = display;
            if (!TryCreate(out IntPtr context)) return false;
            try
            {
                var output = new Dimensions(display);
                int result = GetOptimalInputResolution(context, ref output, quality, out var optimal, out _, out _);
                if (result < 0 || optimal.Width == 0 || optimal.Height == 0)
                {
                    Volatile.Write(ref renderFailure, result < 0 ? result : ManagedError);
                    return false;
                }
                renderSize = new Vector2Int((int)optimal.Width, (int)optimal.Height);
                return true;
            }
            finally { DestroyContext(context); }
        }

        internal static void Initialize(CommandBuffer cmd, IntPtr context, Vector2Int output, int quality, uint flags) =>
            Queue(cmd, context, new InitData { Output = new Dimensions(output), Quality = quality, Flags = flags }, true, Vector2.zero);

        internal static void Execute(CommandBuffer cmd, IntPtr context, ExecuteData settings, Vector2 motionScale) =>
            Queue(cmd, context, settings, false, motionScale);

        internal static void Destroy(CommandBuffer cmd, IntPtr context) =>
            cmd.IssuePluginEventAndData(destroyCallback, PluginEvent, context);

        private static void Queue<T>(CommandBuffer cmd, IntPtr context, T settings, bool initialize, Vector2 motionScale) where T : struct
        {
            int packetSize = Marshal.SizeOf<RenderPacket>();
            // The command queue can consume this after several later frames. Give each event
            // a separate payload, released by its render-thread callback.
            IntPtr payload = Marshal.AllocHGlobal(packetSize + Marshal.SizeOf<T>());
            try
            {
                IntPtr arguments = IntPtr.Add(payload, packetSize);
                Marshal.StructureToPtr(settings, arguments, false);
                Marshal.StructureToPtr(new RenderPacket
                {
                    Header = new EventHeader { Context = context, Result = NoResult, Arguments = arguments },
                    Initialize = initialize ? 1 : 0, MotionX = motionScale.x, MotionY = motionScale.y
                }, payload, false);
                cmd.IssuePluginEventAndData(DispatchPointer, PluginEvent, payload);
            }
            catch
            {
                Marshal.FreeHGlobal(payload);
                throw;
            }
        }

        [AOT.MonoPInvokeCallback(typeof(RenderCallback))]
        private static void HandleRenderEvent(int eventId, IntPtr payload)
        {
            try
            {
                var packet = Marshal.PtrToStructure<RenderPacket>(payload);
                if (packet.Initialize != 0) initCallback(eventId, payload);
                else
                {
                    if (Volatile.Read(ref renderFailure) < 0) return;
                    int scaleResult = SetVelocityScale(packet.Header.Context, packet.MotionX, packet.MotionY);
                    if (scaleResult < 0) { Volatile.Write(ref renderFailure, scaleResult); return; }
                    executeCallback(eventId, payload);
                }

                int result = Marshal.PtrToStructure<EventHeader>(payload).Result;
                if (result < 0) Volatile.Write(ref renderFailure, result);
                else if (packet.Initialize == 0) Interlocked.Increment(ref frames);
            }
            catch (Exception) { Volatile.Write(ref renderFailure, ManagedError); }
            finally { Marshal.FreeHGlobal(payload); }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct EventHeader { public IntPtr Context; public int Result; public IntPtr Arguments; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RenderPacket { public EventHeader Header; public int Initialize; public float MotionX, MotionY; }

        [StructLayout(LayoutKind.Sequential)]
        private struct SdkVersion { public ushort Major, Minor, Patch, Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Dimensions
        {
            public uint Width, Height;
            public Dimensions(Vector2Int size) { Width = (uint)size.x; Height = (uint)size.y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct InitData
        {
            public Dimensions Output;
            public int Quality;
            public uint Flags, CreationNodeMask, VisibleNodeMask;
            public IntPtr TemporaryBufferHeap;
            public ulong BufferHeapOffset;
            public IntPtr TemporaryTextureHeap;
            public ulong TextureHeapOffset;
            public IntPtr PipelineLibrary;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct ExecuteData
        {
            public IntPtr Color, Velocity, Depth, ExposureTexture, ResponsiveMask, Output;
            public float JitterX, JitterY, Exposure;
            public uint Reset, InputWidth, InputHeight;
            public Dimensions ColorBase, MotionBase, DepthBase, MaskBase, Reserved, OutputBase;
            public IntPtr DescriptorHeap;
            public uint DescriptorHeapOffset;
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate void RenderCallback(int eventId, IntPtr payload);

        [DllImport(UnityPlugin, EntryPoint = "UnityPluginLoaded")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool UnityPluginLoaded();
        [DllImport(UnityPlugin, EntryPoint = "RenderingPlugin_xessCreateContext")]
        private static extern int CreateContext(out IntPtr context);
        [DllImport(UnityPlugin, EntryPoint = "RenderingPlugin_xessDestroyContext")]
        private static extern int DestroyContext(IntPtr context);
        [DllImport(UnityPlugin, EntryPoint = "RenderingPlugin_GetXeSSInitializeEvent")]
        private static extern IntPtr GetInitEvent();
        [DllImport(UnityPlugin, EntryPoint = "RenderingPlugin_GetXeSSExecuteEventFunc")]
        private static extern IntPtr GetExecuteEvent();
        [DllImport(UnityPlugin, EntryPoint = "RenderingPlugin_GetXeSSDestroyContextEvent")]
        private static extern IntPtr GetDestroyEvent();
        [DllImport(Sdk, EntryPoint = "xessGetVersion", CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetVersion(out SdkVersion version);
        [DllImport(Sdk, EntryPoint = "xessGetOptimalInputResolution", CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetOptimalInputResolution(IntPtr context, ref Dimensions output, int quality,
            out Dimensions optimal, out Dimensions minimum, out Dimensions maximum);
        [DllImport(Sdk, EntryPoint = "xessSetVelocityScale", CallingConvention = CallingConvention.Cdecl)]
        private static extern int SetVelocityScale(IntPtr context, float x, float y);
    }
}
#endif
