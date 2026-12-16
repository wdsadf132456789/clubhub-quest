#if UNITY_ANDROID || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ClubHub
{
    // One instance per connection. A cancelled join cannot publish into a later session.
    internal sealed class GameHubSocket : IDisposable
    {
        const string Origin = "https://clubhub-gamehub.merku.workers.dev";
        const string Rooms = Origin + "/api/rooms";
        readonly ClientWebSocket socket = new();
        readonly CancellationTokenSource stop = new();
        readonly byte[] incoming = new byte[16384], outgoing = new byte[1536], voiceOutgoing = new byte[1024];
        Task<Message> receive;
        Task send = Task.CompletedTask;
        public string Code { get; private set; }

        [Serializable] sealed class Room { public string code = ""; }

        internal readonly struct Message
        {
            public readonly string Text;
            public readonly byte[] Voice;
            public readonly bool Closed;
            public Message(string text, byte[] voice, bool closed) { Text = text; Voice = voice; Closed = closed; }
        }

        public GameHubSocket(string code)
        {
            // DNS, TLS and the HTTP request must not stall tracking.
            var token = stop.Token;
            receive = Task.Run(async () =>
            {
                string welcome = await Open(code,token).ConfigureAwait(false);
                return welcome == null ? new Message(null,null,true) : new Message(welcome,null,false);
            },token);
        }

        async Task<string> Open(string code, CancellationToken token)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            if (code == null)
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Add("Origin",Origin);
                using var empty = new ByteArrayContent(Array.Empty<byte>());
                using var response = await http.PostAsync(Rooms,empty,timeout.Token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                code = JsonUtility.FromJson<Room>(json)?.code;
            }
            if (!ClubHubGameHub.IsCode(code)) throw new InvalidDataException("Invalid GameHub code");
            Code = code;
            socket.Options.SetRequestHeader("Origin",Origin);
            var uri = new UriBuilder(Rooms + "/" + code + "/socket") { Scheme = "wss", Port = -1 };
            await socket.ConnectAsync(uri.Uri,timeout.Token).ConfigureAwait(false);
            while (true)
            {
                var message = await Read(timeout.Token).ConfigureAwait(false);
                if (message.Closed) return null;
                if (message.Text != null) return message.Text;
            }
        }

        async Task<Message> Read(CancellationToken token)
        {
            int length = 0;
            WebSocketMessageType type = WebSocketMessageType.Text;
            while (true)
            {
                if (length >= incoming.Length) throw new InvalidDataException("Oversized room packet");
                var chunk = new ArraySegment<byte>(incoming,length,incoming.Length-length);
                var part = await socket.ReceiveAsync(chunk,token).ConfigureAwait(false);
                if (part.MessageType == WebSocketMessageType.Close) return new Message(null,null,true);
                if (length == 0) type = part.MessageType;
                else if (part.MessageType != type) throw new InvalidDataException("Mixed room packet");
                length += part.Count;
                if (!part.EndOfMessage) continue;
                if (type == WebSocketMessageType.Text)
                    return new Message(Encoding.UTF8.GetString(incoming,0,length),null,false);
                if (type == WebSocketMessageType.Binary)
                {
                    var voice = new byte[length];
                    Buffer.BlockCopy(incoming,0,voice,0,length);
                    return new Message(null,voice,false);
                }
                return new Message(null,null,true);
            }
        }

        // Only read completed tasks. A single pending read bounds memory during scene loads.
        public bool TryRead(out Message message)
        {
            message = default;
            if (send.IsCompleted) send.GetAwaiter().GetResult();
            if (!receive.IsCompleted) return false;
            message = receive.GetAwaiter().GetResult();
            if (!message.Closed) receive = Read(stop.Token);
            return true;
        }

        public bool Send(string json)
        {
            if (!send.IsCompleted || socket.State != WebSocketState.Open) return false;
            send.GetAwaiter().GetResult();
            int length = Encoding.UTF8.GetBytes(json,0,json.Length,outgoing,0);
            send = socket.SendAsync(new ArraySegment<byte>(outgoing,0,length), WebSocketMessageType.Text,true,stop.Token);
            return true;
        }

        // Voice frames are queued instead of dropped when a pose (or the previous frame) is
        // still being written, then paced out at least VoiceSpacing apart so the relay's
        // per-sender voice rate limit does not discard back-to-back frames.
        const double VoiceSpacing = .036;
        const int MaxQueuedVoice = 6;
        readonly Queue<byte[]> voiceQueue = new();
        double lastVoiceSend = double.NegativeInfinity;

        public bool SendVoice(byte[] data, int length)
        {
            if (data == null || length <= 0 || length > voiceOutgoing.Length || socket.State != WebSocketState.Open) return false;
            while (voiceQueue.Count >= MaxQueuedVoice) voiceQueue.Dequeue(); // bound latency
            var frame = new byte[length];
            Buffer.BlockCopy(data,0,frame,0,length);
            voiceQueue.Enqueue(frame);
            FlushVoice();
            return true;
        }

        // Call every frame from the main thread.
        public void FlushVoice()
        {
            if (voiceQueue.Count == 0 || !send.IsCompleted || send.IsFaulted || send.IsCanceled ||
                socket.State != WebSocketState.Open) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now - lastVoiceSend < VoiceSpacing) return;
            send.GetAwaiter().GetResult();
            var frame = voiceQueue.Dequeue();
            Buffer.BlockCopy(frame,0,voiceOutgoing,0,frame.Length);
            lastVoiceSend = now;
            send = socket.SendAsync(new ArraySegment<byte>(voiceOutgoing,0,frame.Length), WebSocketMessageType.Binary,true,stop.Token);
        }

        public void Dispose()
        {
            // Observe pending reads/writes even when the user leaves during the handshake.
            _ = Finish();
        }

        async Task Finish()
        {
            try
            {
                stop.CancelAfter(1000);
                if (socket.State == WebSocketState.Open)
                {
                    await send.ConfigureAwait(false);
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure,"",stop.Token).ConfigureAwait(false);
                }
            }
            catch (Exception) { /* Network may already be gone on headset sleep. */ }
            finally
            {
                stop.Cancel();
                socket.Dispose();
                try { await Task.WhenAll((Task)receive,send).ConfigureAwait(false); }
                catch (Exception) { /* Expected cancellation when closing. */ }
                stop.Dispose();
            }
        }
    }
}
#endif
