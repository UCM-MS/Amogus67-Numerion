using System;
using System.Text;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace Lumen.Runtime
{
    // One text connection per joined room. Gameplay chooses the protocol and owns reconnects.
    internal sealed class NumerionRoomSocket : IDisposable
    {
        private const int MaxIncomingBytes = 128 * 1024;
        private const int MaxOutgoingBytes = 8 * 1024;
        private const int OpenState = 1;
        private const int ClosedState = 3;
        private bool started, disposed;

#if UNITY_WEBGL && !UNITY_EDITOR
        private int handle;
        private byte[] readBuffer;
        private GCHandle pinnedReadBuffer;

        [DllImport("__Internal")] private static extern int NumerionSocketOpen(string url);
        [DllImport("__Internal")] private static extern int NumerionSocketState(int handle);
        [DllImport("__Internal")] private static extern int NumerionSocketRead(int handle, IntPtr destination, int capacity);
        [DllImport("__Internal")] private static extern int NumerionSocketSend(int handle, string message);
        [DllImport("__Internal")] private static extern void NumerionSocketDispose(int handle);

        public bool IsOpen => handle != 0 && NumerionSocketState(handle) == OpenState;
        public bool IsClosed => handle == 0 || NumerionSocketState(handle) == ClosedState;
#else
        private const int MaxIncomingMessages = 32;
        private const int MaxQueuedIncomingBytes = 512 * 1024;
        private const int MaxOutgoingMessages = 8;
        private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private readonly object gate = new object();
        private readonly Queue<(string Text, int Bytes)> incoming = new Queue<(string, int)>();
        private readonly Queue<byte[]> outgoing = new Queue<byte[]>();
        private volatile int state = ClosedState;
        private CancellationTokenSource lifetime;
        private SemaphoreSlim sendReady;
        private int incomingBytes;
        private bool cancelling;

        public bool IsOpen => state == OpenState;
        public bool IsClosed => state == ClosedState;
#endif

        public void Open(string url, string serviceOrigin)
        {
            if (started || disposed) return;
            started = true;
            // Tickets are sent as the first message, never as part of the URL.
            if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) ||
                !OnlineAcademyClient.AllowsRealtimeTransport(endpoint, serviceOrigin) ||
                string.IsNullOrEmpty(endpoint.Host) || endpoint.UserInfo.Length != 0 ||
                endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0) return;

#if UNITY_WEBGL && !UNITY_EDITOR
            handle = NumerionSocketOpen(endpoint.AbsoluteUri);
#else
            ClientWebSocket socket;
            try { socket = new ClientWebSocket(); }
            catch (PlatformNotSupportedException) { return; }
            lifetime = new CancellationTokenSource();
            sendReady = new SemaphoreSlim(0);
            state = 0;
            _ = RunNativeAsync(socket, endpoint, lifetime.Token);
#endif
        }

        public bool TryRead(out string message)
        {
            message = null;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (handle == 0) return false;
            if (readBuffer == null)
            {
                readBuffer = new byte[MaxIncomingBytes + 1];
                pinnedReadBuffer = GCHandle.Alloc(readBuffer, GCHandleType.Pinned);
            }
            int bytes = NumerionSocketRead(handle, pinnedReadBuffer.AddrOfPinnedObject(), readBuffer.Length);
            if (bytes <= 0) return false;
            message = Encoding.UTF8.GetString(readBuffer, 0, bytes);
            return true;
#else
            lock (gate)
            {
                if (incoming.Count == 0) return false;
                var next = incoming.Dequeue();
                incomingBytes -= next.Bytes;
                message = next.Text;
                return true;
            }
#endif
        }

        public bool TrySend(string message)
        {
            if (!IsOpen || string.IsNullOrEmpty(message) || Encoding.UTF8.GetByteCount(message) > MaxOutgoingBytes) return false;
#if UNITY_WEBGL && !UNITY_EDITOR
            return NumerionSocketSend(handle, message) != 0;
#else
            lock (gate)
            {
                if (state != OpenState || outgoing.Count >= MaxOutgoingMessages) return false;
                outgoing.Enqueue(Encoding.UTF8.GetBytes(message));
                sendReady.Release();
                return true;
            }
#endif
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (handle != 0) NumerionSocketDispose(handle);
            handle = 0;
            if (pinnedReadBuffer.IsAllocated) pinnedReadBuffer.Free();
            readBuffer = null;
#else
            lock (gate)
            {
                incoming.Clear();
                incomingBytes = 0;
                StopNative();
            }
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private async Task RunNativeAsync(ClientWebSocket socket, Uri endpoint, CancellationToken token)
        {
            try
            {
                await socket.ConnectAsync(endpoint, token).ConfigureAwait(false);
                lock (gate)
                {
                    if (token.IsCancellationRequested) return;
                    state = OpenState;
                }
                var read = ReceiveNativeAsync(socket, token);
                var write = SendNativeAsync(socket, token);
                await Task.WhenAny(read, write).ConfigureAwait(false);
                lock (gate) StopNative();
                await Task.WhenAll(read, write).ConfigureAwait(false);
            }
            catch (Exception error) when (error is WebSocketException || error is OperationCanceledException ||
                error is InvalidOperationException || error is ArgumentException || error is System.IO.IOException)
            {
                // Disconnection is reported via IsClosed on the main thread.
            }
            finally
            {
                lock (gate)
                {
                    state = ClosedState;
                    outgoing.Clear();
                    sendReady.Dispose();
                    sendReady = null;
                    if (!cancelling) ReleaseNativeLifetime();
                }
                socket.Dispose();
            }
        }

        private async Task ReceiveNativeAsync(ClientWebSocket socket, CancellationToken token)
        {
            var buffer = new byte[MaxIncomingBytes];
            while (!token.IsCancellationRequested)
            {
                int bytes = 0;
                WebSocketReceiveResult fragment;
                do
                {
                    if (bytes == buffer.Length) return;
                    fragment = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, bytes, buffer.Length - bytes), token)
                        .ConfigureAwait(false);
                    if (fragment.MessageType != WebSocketMessageType.Text) return;
                    bytes += fragment.Count;
                } while (!fragment.EndOfMessage);

                if (bytes == 0) return;
                string message = StrictUtf8.GetString(buffer, 0, bytes);
                lock (gate)
                {
                    if (state != OpenState || incoming.Count >= MaxIncomingMessages ||
                        incomingBytes + bytes > MaxQueuedIncomingBytes) return;
                    incoming.Enqueue((message, bytes));
                    incomingBytes += bytes;
                }
            }
        }

        private async Task SendNativeAsync(ClientWebSocket socket, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                await sendReady.WaitAsync(token).ConfigureAwait(false);
                byte[] message;
                lock (gate)
                {
                    if (state != OpenState) return;
                    message = outgoing.Dequeue();
                }
                await socket.SendAsync(new ArraySegment<byte>(message), WebSocketMessageType.Text, true, token)
                    .ConfigureAwait(false);
            }
        }

        // Call under gate so cancellation and cleanup cannot dispose the same source concurrently.
        private void StopNative()
        {
            state = ClosedState;
            outgoing.Clear();
            if (lifetime == null || lifetime.IsCancellationRequested) return;
            cancelling = true;
            try { lifetime.Cancel(); }
            finally
            {
                cancelling = false;
                // Cancellation may complete the socket tasks inline.
                if (sendReady == null) ReleaseNativeLifetime();
            }
        }

        private void ReleaseNativeLifetime()
        {
            lifetime.Dispose();
            lifetime = null;
        }
#endif
    }
}
