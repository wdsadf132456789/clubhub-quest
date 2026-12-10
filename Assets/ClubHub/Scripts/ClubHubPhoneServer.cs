using System;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ClubHub
{
    internal sealed class ClubHubPhoneServer : IDisposable
    {
        public const int Port = 8792;
        public const string PublicOrigin = "https://unitytest.merkurrrr.com";

        internal sealed class Input
        {
            public float X, Y, Z, W;
            public string Command;
            public long CommandId;
        }

        sealed class Frame
        {
            public byte[] Jpeg;
            public string Hint;
            public int Progress;
        }

        readonly HttpListener listener = new();
        readonly byte[] page;
        readonly object pairing = new();
        string pendingToken;
        string approvedToken;
        DateTime pendingUntil;
        readonly string path;
        volatile Input latestInput;
        volatile Frame latestFrame;
        public Input LatestInput => latestInput;
        public string ShareUrl => PublicOrigin + path;
        public string LocalUrl => "http://127.0.0.1:" + Port + path;

        public ClubHubPhoneServer(string html)
        {
            var random = new byte[2];
            using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(random);
            path = "/test/" + (BitConverter.ToUInt16(random, 0) % 10000).ToString("D4", CultureInfo.InvariantCulture);
            page = Encoding.UTF8.GetBytes(html.Replace("{{ROOM_PATH}}", path));
            listener.Prefixes.Add("http://127.0.0.1:" + Port + "/");
            try
            {
                listener.Start();
                _ = Task.Run(Serve);
            }
            catch
            {
                listener.Close();
                throw;
            }
        }

        public bool HasApprovedPhone
        {
            get { lock (pairing) return approvedToken != null; }
        }

        public string PendingCode
        {
            get
            {
                lock (pairing)
                    return pendingToken != null && pendingUntil > DateTime.UtcNow
                        ? pendingToken.Substring(0, 6).ToUpperInvariant() : null;
            }
        }

        public void Approve(string code)
        {
            lock (pairing)
            {
                if (PendingCode != code) return;
                approvedToken = pendingToken;
                pendingToken = null;
            }
        }

        public void Unpair()
        {
            lock (pairing)
            {
                approvedToken = pendingToken = null;
                latestInput = null;
                latestFrame = null;
            }
        }

        int Pair(string token)
        {
            if (token.Length != 32) return 400;
            foreach (char character in token)
                if (!Uri.IsHexDigit(character)) return 400;

            lock (pairing)
            {
                if (approvedToken != null) return approvedToken == token ? 204 : 409;
                if (pendingToken == null || pendingUntil <= DateTime.UtcNow)
                {
                    pendingToken = token;
                    pendingUntil = DateTime.UtcNow.AddSeconds(35);
                }
                return pendingToken == token ? 202 : 409;
            }
        }

        public void Publish(byte[] jpeg, string hint, int progress) =>
            latestFrame = new Frame { Jpeg = jpeg, Hint = hint, Progress = progress };

        async Task Serve()
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync().ConfigureAwait(false); }
                catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException) { return; }
                try { await Reply(context).ConfigureAwait(false); }
                catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException ||
                                            ex is System.IO.IOException || ex is WebException) { }
                finally
                {
                    try { context.Response.Close(); }
                    catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException ||
                                                ex is System.IO.IOException || ex is WebException) { }
                }
            }
        }

        async Task Reply(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            response.Headers["Cache-Control"] = "no-store";
            response.Headers["Referrer-Policy"] = "no-referrer";
            response.Headers["X-Content-Type-Options"] = "nosniff";
            string route = request.Url.AbsolutePath;
            if (route == path && request.HttpMethod == "GET")
            {
                response.Headers["Content-Security-Policy"] =
                    "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src blob:; manifest-src 'self'; connect-src 'self'; frame-ancestors 'none'";
                await Write(response, "text/html; charset=utf-8", page).ConfigureAwait(false);
                return;
            }

            string authorization = request.Headers["Authorization"] ?? "";
            string token = authorization.StartsWith("Bearer ", StringComparison.Ordinal)
                ? authorization.Substring(7) : "";
            if (route == path + "/pair" && request.HttpMethod == "POST")
            {
                response.StatusCode = Pair(token);
                return;
            }

            bool approved;
            lock (pairing) approved = approvedToken != null && approvedToken == token;
            if ((route != path + "/frame" && route != path + "/input") || !approved)
            {
                response.StatusCode = 404;
                return;
            }

            if (route == path + "/frame" && request.HttpMethod == "GET")
            {
                var frame = latestFrame;
                if (frame == null)
                {
                    response.StatusCode = 204;
                    return;
                }
                response.Headers["X-ClubHub-Hint"] = Uri.EscapeDataString(frame.Hint ?? "");
                response.Headers["X-ClubHub-Progress"] = frame.Progress.ToString(CultureInfo.InvariantCulture);
                await Write(response, "image/jpeg", frame.Jpeg).ConfigureAwait(false);
                return;
            }

            if (route == path + "/input" && request.HttpMethod == "POST")
            {
                string payload = request.Headers["X-ClubHub-Input"];
                var fields = payload != null && payload.Length <= 160 ? payload.Split(',') : null;
                if (fields == null || fields.Length != 7 ||
                    !ReadNumber(fields[0], out float x) || !ReadNumber(fields[1], out float y) ||
                    !ReadNumber(fields[2], out float z) || !ReadNumber(fields[3], out float w) ||
                    !long.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out long id) ||
                    (fields[5] != "" && fields[5] != "arm" && fields[5] != "menu" && fields[5] != "recenter") ||
                    (fields[6] != "0" && fields[6] != "1"))
                {
                    response.StatusCode = 400;
                    return;
                }

                float norm = x * x + y * y + z * z + w * w;
                if (norm < .95f || norm > 1.05f)
                {
                    response.StatusCode = 400;
                    return;
                }
                lock (pairing)
                {
                    if (approvedToken != token)
                    {
                        response.StatusCode = 404;
                        return;
                    }
                    latestInput = new Input
                    {
                        X = x, Y = y, Z = z, W = w, CommandId = id, Command = fields[5]
                    };
                }
                response.StatusCode = 204;
                return;
            }

            response.StatusCode = 405;
        }

        static bool ReadNumber(string value, out float result) =>
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result) &&
            result >= -1.01f && result <= 1.01f;

        static Task Write(HttpListenerResponse response, string contentType, byte[] bytes)
        {
            response.ContentType = contentType;
            response.ContentLength64 = bytes.Length;
            return response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
        }

        public void Dispose() => listener.Close();
    }
}
