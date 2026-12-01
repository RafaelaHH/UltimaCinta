using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using UltimaCinta.Data;
using UltimaCinta.Ghost;

namespace UltimaCinta.Player
{
    public sealed partial class NetworkPlayerAvatar
    {
        // Telefonía mono, paquetes independientes de 25 ms por debajo del límite RPC de Fusion.
        private const int VoiceRate = 8000, VoiceSamples = 200;
        private const int PlaybackFrames = 24, LeadFrames = 4;
        private GameConfig voiceConfig;
        private AudioClip microphoneClip, playbackClip;
        private string microphoneDevice, voiceStatus;
        private AudioSource speaker;
        private readonly byte[] encoded = new byte[VoiceSamples];
        private readonly float[] decoded = new float[VoiceSamples];
        private readonly float[] silence = new float[VoiceSamples * PlaybackFrames];
        private float[] capture;
        private int captureCursor, playbackCursor, nextSequence, lastSequence;
        private float lastArrival;
        private bool voicePressed, haveSequence;
        private NetworkPlayerAvatar listener;

        private void UpdateVoice()
        {
            if (!_networkStarted || Object.NetworkTypeId.IsSceneObject) return;
            if (!voiceConfig) voiceConfig = FindAnyObjectByType<GhostWorldController>()?.Config;
            if (!voiceConfig) return;
            if (!IsLocalPlayer)
            {
                if (speaker && speaker.isPlaying && (Time.unscaledTime - lastArrival > .20f || !CanHear(listener)))
                    speaker.Stop();
                return;
            }
            bool held = Application.isFocused && !IsDead && Cursor.lockState == CursorLockMode.Locked &&
                Keyboard.current != null && Keyboard.current.vKey.isPressed;
            if (!held)
            {
                if (voicePressed) EndCapture();
                voicePressed = false;
                return;
            }
            if (!voicePressed)
            {
                voicePressed = true;
                var devices = Microphone.devices;
                if (devices.Length == 0) { voiceStatus = "No se detectó un micrófono"; return; }
                microphoneDevice = devices[0];
                Microphone.GetDeviceCaps(microphoneDevice, out int min, out int max);
                int rate = max > 0 ? Mathf.Clamp(VoiceRate, Mathf.Max(1, min), max) : VoiceRate;
                microphoneClip = Microphone.Start(microphoneDevice, true, 1, rate);
                if (!microphoneClip) { voiceStatus = "El micrófono no está disponible"; return; }
                int count = Mathf.RoundToInt(VoiceSamples * microphoneClip.frequency / (float)VoiceRate);
                capture = new float[count * microphoneClip.channels];
                captureCursor = 0;
                voiceStatus = "Hablando · V";
            }
            if (!microphoneClip) return;
            int position = Microphone.GetPosition(microphoneDevice);
            if (position < 0) { EndCapture(); voiceStatus = "Micrófono desconectado"; return; }
            int channels = microphoneClip.channels;
            int frame = capture.Length / channels;
            int available = (position - captureCursor + microphoneClip.samples) % microphoneClip.samples;
            // Descarta audio antiguo si el juego estuvo congelado.
            if (available > 4 * frame)
            {
                captureCursor = (position - frame + microphoneClip.samples) % microphoneClip.samples;
                available = frame;
            }
            while (available >= frame)
            {
                if (microphoneClip.GetData(capture, captureCursor))
                {
                    for (int i = 0; i < VoiceSamples; i++)
                    {
                        int start = i * frame / VoiceSamples;
                        int end = Mathf.Min(frame, Mathf.Max(start + 1, (i + 1) * frame / VoiceSamples));
                        float sum = 0;
                        for (int j = start * channels; j < end * channels; j++) sum += capture[j];
                        encoded[i] = EncodeVoice(sum / ((end - start) * channels));
                    }
                    SendVoiceFrame(encoded);
                }
                captureCursor = (captureCursor + frame) % microphoneClip.samples;
                available -= frame;
            }
        }

        internal void SendVoiceFrame(byte[] samples)
        {
            if (!IsLocalPlayer || IsDead || !voiceConfig || samples.Length != VoiceSamples) return;
            int sequence = ++nextSequence;
            foreach (var player in ActivePlayers)
                if (player != this && CanHear(player))
                    RPC_Voice(player.Object.StateAuthority, sequence, samples);
        }

        private bool CanHear(NetworkPlayerAvatar other) => other && voiceConfig && !IsDead &&
            other.IsNetworkStarted && other.ActiveRunner == Runner && !other.Object.NetworkTypeId.IsSceneObject &&
            (other.transform.position - transform.position).sqrMagnitude < voiceConfig.voiceRange * voiceConfig.voiceRange;

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Unreliable, TickAligned = false, InvokeLocal = false)]
        private void RPC_Voice([RpcTarget] PlayerRef target, int sequence, byte[] samples)
        {
            if (!_networkStarted || IsLocalPlayer || samples == null || samples.Length != VoiceSamples) return;
            if (!listener) listener = ActivePlayers.Find(p => p && p.ActiveRunner == Runner && p.IsLocalPlayer);
            if (!CanHear(listener) || haveSequence && unchecked(sequence - lastSequence) <= 0) return;
            if (!speaker)
            {
                var mouth = new GameObject("Voz de proximidad").transform;
                mouth.SetParent(transform, false);
                mouth.localPosition = Vector3.up * 1.55f;
                speaker = mouth.gameObject.AddComponent<AudioSource>();
                speaker.playOnAwake = false;
                speaker.loop = true;
                speaker.spatialBlend = 1;
                speaker.rolloffMode = AudioRolloffMode.Linear;
                speaker.minDistance = Mathf.Min(voiceConfig.voiceNear, voiceConfig.voiceRange);
                speaker.maxDistance = voiceConfig.voiceRange;
                speaker.dopplerLevel = 0;
                playbackClip = AudioClip.Create("Voz", silence.Length, 1, VoiceRate, false);
                speaker.clip = playbackClip;
            }
            int lead = (playbackCursor - speaker.timeSamples + silence.Length) % silence.Length;
            bool restart = !speaker.isPlaying || lead < VoiceSamples / 2 || lead > VoiceSamples * 8 ||
                unchecked(sequence - lastSequence) > LeadFrames;
            if (restart)
            {
                speaker.Stop();
                playbackClip.SetData(silence, 0);
                playbackCursor = LeadFrames * VoiceSamples;
            }
            else
            {
                System.Array.Clear(decoded, 0, decoded.Length);
                for (int lost = 1; lost < unchecked(sequence - lastSequence); lost++) WriteVoice(decoded);
            }
            for (int i = 0; i < samples.Length; i++) decoded[i] = DecodeVoice(samples[i]);
            WriteVoice(decoded);
            if (restart) speaker.Play();
            lastArrival = Time.unscaledTime;
            lastSequence = sequence;
            haveSequence = true;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            ReceivedVoiceFrames++;
#endif
        }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal int ReceivedVoiceFrames { get; private set; }
#endif
        private void WriteVoice(float[] block)
        {
            playbackClip.SetData(block, playbackCursor);
            playbackCursor = (playbackCursor + VoiceSamples) % silence.Length;
        }

        private static byte EncodeVoice(float sample)
        {
            float magnitude = Mathf.Log(1f + 255f * Mathf.Clamp01(Mathf.Abs(sample))) / Mathf.Log(256f);
            return (byte)(Mathf.RoundToInt(127 * magnitude) | (sample < 0 ? 128 : 0));
        }

        private static float DecodeVoice(byte value)
        {
            float magnitude = (Mathf.Pow(256f, (value & 127) / 127f) - 1) / 255f;
            return (value & 128) != 0 ? -magnitude : magnitude;
        }

        private void EndCapture()
        {
            if (microphoneClip)
            {
                Microphone.End(microphoneDevice);
                Destroy(microphoneClip);
                microphoneClip = null;
            }
            voiceStatus = null;
        }

        private void ReleaseVoice()
        {
            EndCapture();
            voicePressed = false;
            haveSequence = false;
            if (speaker) { speaker.Stop(); Destroy(speaker.gameObject); }
            if (playbackClip) Destroy(playbackClip);
        }
    }
}
