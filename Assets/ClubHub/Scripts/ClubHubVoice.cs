#if UNITY_ANDROID || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClubHub
{
    // G.711 mu-law keeps 16 kHz mono voice at 128 kbps, small enough for the
    // room WebSocket relay even with several Quest headsets in one room.
    internal static class ClubHubVoiceCodec
    {
        internal const int Rate = 16000;
        internal const int FrameSamples = 800; // 50 ms
        const int Bias = 0x84, Clip = 32635;

        internal static byte Encode(float sample)
        {
            int pcm = Mathf.Clamp(Mathf.RoundToInt(sample * 32767f), -32768, 32767);
            int sign = pcm < 0 ? 0x80 : 0;
            if (pcm < 0) pcm = -pcm;
            if (pcm > Clip) pcm = Clip;
            pcm += Bias;
            int exponent = 7;
            for (int mask = 0x4000; (pcm & mask) == 0 && exponent > 0; mask >>= 1) exponent--;
            int mantissa = (pcm >> (exponent + 3)) & 0x0F;
            return (byte)~(sign | (exponent << 4) | mantissa);
        }

        internal static float Decode(byte value)
        {
            int u = ~value & 0xFF;
            int sign = u & 0x80;
            int exponent = (u >> 4) & 0x07;
            int mantissa = u & 0x0F;
            int sample = (((mantissa << 3) + Bias) << exponent) - Bias;
            return (sign != 0 ? -sample : sample) / 32768f;
        }
    }

    // Plays one remote speaker. The audio thread pulls from a jitter buffer through
    // OnAudioFilterRead at the device output rate, so playback no longer depends on
    // Unity's streamed-clip read-ahead (4096-sample pulls that starved a 50 ms feed).
    internal sealed class ClubHubVoicePlayer
    {
        readonly float[] decoded = new float[1200];
        readonly GameObject root;
        readonly AudioClip carrier;
        readonly ClubHubVoiceOutput output;

        internal ClubHubVoicePlayer(Transform parent)
        {
            root = new GameObject("Room voice");
            root.transform.SetParent(parent, false);
            int outputRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            // Silent looping carrier keeps the source playing; the filter replaces its samples.
            carrier = AudioClip.Create("Room voice carrier", outputRate, 1, outputRate, false);
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 1f;
            source.priority = 0;
            source.clip = carrier;
            output = root.AddComponent<ClubHubVoiceOutput>();
            output.Configure(outputRate);
            source.Play();
        }

        internal float Enqueue(byte[] data, int offset, int length)
        {
            if (length <= 0 || length > decoded.Length || data == null || offset + length > data.Length) return 0f;
            float sum = 0f;
            for (int i = 0; i < length; i++)
            {
                float sample = ClubHubVoiceCodec.Decode(data[offset + i]);
                decoded[i] = sample;
                sum += sample * sample;
            }
            if (output) output.Write(decoded, length);
            return Mathf.Sqrt(sum / length);
        }

        internal void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root);
            if (carrier) UnityEngine.Object.Destroy(carrier);
        }
    }

    internal sealed class ClubHubVoiceOutput : MonoBehaviour
    {
        const int Rate = ClubHubVoiceCodec.Rate;
        const int Prime = Rate / 8;           // 125 ms jitter buffer before (re)starting
        const int MaxLatency = Rate * 6 / 10; // trim back when more than 600 ms is queued
        const int TrimTo = Rate / 5;
        const float Gain = .9f;
        readonly object sync = new();
        readonly float[] buffer = new float[Rate * 2];
        int read, count;
        bool primed;
        double phase, step = Rate / 48000.0;

        internal void Configure(int outputRate)
        {
            lock (sync) step = Rate / (double)Mathf.Max(8000, outputRate);
        }

        internal void Write(float[] samples, int length)
        {
            lock (sync)
            {
                if (count + length > MaxLatency)
                {
                    int drop = Mathf.Min(count, count + length - TrimTo);
                    read = (read + drop) % buffer.Length;
                    count -= drop;
                    phase = 0;
                }
                int write = (read + count) % buffer.Length;
                for (int i = 0; i < length; i++)
                {
                    buffer[write] = samples[i];
                    if (++write == buffer.Length) write = 0;
                }
                count += length;
            }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (channels <= 0) return;
            int frames = data.Length / channels;
            int f = 0;
            lock (sync)
            {
                if (!primed && count >= Prime) primed = true;
                if (primed)
                {
                    for (; f < frames; f++)
                    {
                        if (count < 2) { primed = false; break; }
                        float a = buffer[read];
                        float b = buffer[(read + 1) % buffer.Length];
                        float sample = (a + (b - a) * (float)phase) * Gain;
                        int at = f * channels;
                        for (int c = 0; c < channels; c++) data[at + c] = sample;
                        phase += step;
                        while (phase >= 1.0 && count > 1)
                        {
                            phase -= 1.0;
                            if (++read == buffer.Length) read = 0;
                            count--;
                        }
                    }
                }
            }
            for (int i = f * channels; i < data.Length; i++) data[i] = 0f;
        }
    }

    internal sealed class ClubHubVoice : MonoBehaviour
    {
        internal enum Mode { Off = 0, Listen = 1, Talk = 2 }
        const string Pref = "ClubHub.VoiceMode";
        const int MicSeconds = 2;
        const float SpeechRms = .008f, Hangover = .3f;
        static readonly string[] Names = { "Voice: Off", "Voice: Listen only", "Voice: Mic on" };

        Mode mode;
        GameHubSocket link;
        AudioClip micClip;
        string micDevice;          // The exact name passed to Microphone.Start (null = default).
        bool micActive;            // Microphone.Start returned a clip for micDevice.
        float[] micData;
        int micChannels, micFrames, micFrequency, lastMicPos;
        float micStartedAt, lastMicAdvance;
        readonly List<float> raw = new(4096);
        readonly float[] frame = new float[ClubHubVoiceCodec.FrameSamples];
        readonly byte[] encoded = new byte[ClubHubVoiceCodec.FrameSamples];
        double rawPhase;
        int frameFill;
        float lastVoiceTime, micRetryAt, permissionAskAt, nextMicLog;
        int framesSent, framesQueuedFail;
        bool permissionAsked, permissionPending, micUnavailableLogged;

        internal Mode CurrentMode => mode;
        internal bool CanListen => mode != Mode.Off;
        internal bool CanTalk => mode == Mode.Talk;
        internal string Label => mode == Mode.Talk && !HasPermission() ? "Voice: Allow microphone" : Names[(int)mode];
        // The Android permission dialog pauses the app. GameHub must not leave the room for it.
        internal bool PermissionPending => permissionPending && Time.unscaledTime - permissionAskAt < 60f;

        void Awake()
        {
            mode = (Mode)Mathf.Clamp(PlayerPrefs.GetInt(Pref, (int)Mode.Talk), 0, 2);
        }

        internal void Cycle()
        {
            mode = (Mode)(((int)mode + 1) % 3);
            PlayerPrefs.SetInt(Pref, (int)mode);
            PlayerPrefs.Save();
            if (!CanTalk) StopMic();
            micRetryAt = 0f;
            permissionAsked = false;
            // Ask from the menu action, not later in the middle of a room session.
            if (CanTalk && !HasPermission()) RequestPermission();
        }

        internal void Disconnect()
        {
            link = null;
            StopMic();
            if (!permissionPending) permissionAsked = false;
        }

        internal void Tick(GameHubSocket socket)
        {
            link = socket;
            if (!CanTalk)
            {
                StopMic();
                return;
            }
            if (!HasPermission())
            {
                RequestPermission();
                return;
            }
            permissionPending = false;
            if (!micActive)
            {
                if (Time.unscaledTime < micRetryAt) return;
                micRetryAt = Time.unscaledTime + 2f;
                StartMic();
                return;
            }
            Capture();
        }

        static bool HasPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
#else
            return true;
#endif
        }

        void RequestPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (permissionAsked) return;
            permissionAsked = true;
            permissionPending = true;
            permissionAskAt = Time.unscaledTime;
            Debug.Log("[ClubHubVoice] requesting microphone permission");
            var callbacks = new UnityEngine.Android.PermissionCallbacks();
            callbacks.PermissionGranted += _ => { permissionPending = false; micRetryAt = 0f; };
            callbacks.PermissionDenied += _ => { permissionPending = false; };
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone, callbacks);
#endif
        }

        void StartMic()
        {
            StopMic();
            string[] devices;
            try { devices = Microphone.devices; }
            catch (Exception ex) { LogMic("could not list microphones: " + ex.Message); return; }
            if (devices == null || devices.Length == 0)
            {
                LogMic("no microphone devices available");
                return;
            }
            // Use the default device first, then each named device. Whatever name starts the
            // recording is the one every later Microphone call must use.
            var candidates = new List<string>(devices.Length + 1) { null };
            candidates.AddRange(devices);
            foreach (var device in candidates)
            {
                AudioClip clip = null;
                try
                {
                    Microphone.GetDeviceCaps(device, out int minRate, out int maxRate);
                    int rate = ClubHubVoiceCodec.Rate;
                    if (minRate > 0 || maxRate > 0)
                    {
                        if (maxRate > 0 && rate > maxRate) rate = maxRate;
                        if (minRate > 0 && rate < minRate) rate = minRate;
                    }
                    clip = Microphone.Start(device, true, MicSeconds, rate);
                }
                catch (Exception ex)
                {
                    LogMic($"Microphone.Start({device ?? "default"}) failed: {ex.Message}");
                    clip = null;
                }
                if (!clip) continue;
                micClip = clip;
                micDevice = device;
                micActive = true;
                break;
            }
            if (!micActive)
            {
                LogMic($"could not start microphone ({devices.Length} device(s): {string.Join(",", devices)})");
                return;
            }
            micUnavailableLogged = false;
            micChannels = Mathf.Max(1, micClip.channels);
            micFrames = Mathf.Max(1, micClip.samples);
            micFrequency = Mathf.Max(1, micClip.frequency);
            micData = new float[micFrames * micChannels];
            lastMicPos = 0;
            micStartedAt = lastMicAdvance = Time.unscaledTime;
            raw.Clear();
            rawPhase = 0;
            frameFill = 0;
            lastVoiceTime = 0f;
            framesSent = 0;
            Debug.Log($"[ClubHubVoice] microphone started device={micDevice ?? "default"} rate={micFrequency} channels={micChannels} frames={micFrames}");
        }

        void LogMic(string message)
        {
            if (micUnavailableLogged && Time.unscaledTime < nextMicLog) return;
            micUnavailableLogged = true;
            nextMicLog = Time.unscaledTime + 5f;
            Debug.LogWarning("[ClubHubVoice] " + message);
        }

        void StopMic()
        {
            if (micActive)
            {
                try { Microphone.End(micDevice); }
                catch (Exception) { /* Device may already be gone. */ }
            }
            micActive = false;
            micDevice = null;
            micClip = null;
            micData = null;
            lastMicPos = 0;
            raw.Clear();
            rawPhase = 0;
            frameFill = 0;
        }

        void Capture()
        {
            if (!micClip || micData == null) { StopMic(); return; }
            int pos;
            bool recording;
            try
            {
                recording = Microphone.IsRecording(micDevice);
                pos = Microphone.GetPosition(micDevice);
            }
            catch (Exception ex)
            {
                LogMic("microphone read failed: " + ex.Message);
                StopMic();
                return;
            }
            // Android starts recording asynchronously. Only restart a device that never
            // delivers samples or stops; never restart one that is still warming up.
            if (pos < 0 || pos >= micFrames || pos == lastMicPos)
            {
                if ((!recording && Time.unscaledTime - micStartedAt > 1.5f) ||
                    Time.unscaledTime - lastMicAdvance > 3f)
                {
                    LogMic($"microphone stalled (recording={recording} pos={pos}); restarting");
                    StopMic();
                }
                return;
            }
            lastMicAdvance = Time.unscaledTime;
            if (!micClip.GetData(micData, 0))
            {
                lastMicPos = pos;
                return;
            }
            int available = pos >= lastMicPos ? pos - lastMicPos : micFrames - lastMicPos + pos;
            for (int n = 0; n < available; n++)
            {
                int i = (lastMicPos + n) % micFrames;
                float sample = 0f;
                for (int c = 0; c < micChannels; c++) sample += micData[i * micChannels + c];
                raw.Add(sample / micChannels * 2f);
            }
            lastMicPos = pos;
            if (raw.Count > 32000) raw.RemoveRange(0, raw.Count - 32000);
            PumpFrames();
        }

        void PumpFrames()
        {
            if (raw.Count < 2) return;
            double ratio = micFrequency / (double)ClubHubVoiceCodec.Rate;
            while (rawPhase + 1.0 < raw.Count)
            {
                int i = (int)rawPhase;
                float sample = Mathf.Lerp(raw[i], raw[i + 1], (float)(rawPhase - i));
                frame[frameFill++] = sample;
                rawPhase += ratio;
                if (frameFill == frame.Length)
                {
                    EmitFrame();
                    frameFill = 0;
                }
            }
            int consumed = Mathf.Min(raw.Count, (int)rawPhase);
            if (consumed > 0)
            {
                raw.RemoveRange(0, consumed);
                rawPhase -= consumed;
            }
        }

        void EmitFrame()
        {
            float sum = 0f;
            for (int i = 0; i < frame.Length; i++) sum += frame[i] * frame[i];
            float rms = Mathf.Sqrt(sum / frame.Length);
            if (rms < SpeechRms)
            {
                if (Time.unscaledTime - lastVoiceTime > Hangover) return;
            }
            else lastVoiceTime = Time.unscaledTime;
            for (int i = 0; i < frame.Length; i++)
                encoded[i] = ClubHubVoiceCodec.Encode(frame[i]);
            // SendVoice queues the frame; it is paced out after pose packets by GameHubSocket.
            if (link != null && link.SendVoice(encoded, encoded.Length))
            {
                framesSent++;
                if (framesSent == 1 || Time.unscaledTime >= nextMicLog)
                {
                    nextMicLog = Time.unscaledTime + 5f;
                    Debug.Log($"[ClubHubVoice] sent voice frames={framesSent} rms={rms:F3} dropped={framesQueuedFail}");
                }
            }
            else framesQueuedFail++;
        }

        void OnDestroy()
        {
            StopMic();
        }
    }
}
#endif
