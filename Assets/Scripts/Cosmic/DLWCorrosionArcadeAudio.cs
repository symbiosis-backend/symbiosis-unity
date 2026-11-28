using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>2D one-shot audio for Corrosion Last Line. Resources clips load once; synthesized clips are a fallback.</summary>
    internal static class DLWCorrosionArcadeAudio
    {
        private const int SampleRate = 22050;
        private const string ResourceRoot = "DynastyLegacy/Arcade/Audio/";
        private const int WeaponCount = 16;
        private const int PerOwnerVoiceCap = 4;
        private const float VoiceWindow = .22f;

        private static readonly string[] WeaponClipNames = { "shot_cannon", "shot_laser", "shot_plasma", "shot_rail", "shot_shotgun", "shot_flame", "shot_tesla", "shot_missile", "shot_cryo", "shot_ricochet", "shot_acid", "shot_ion", "shot_gravity", "shot_mortar", "shot_sonic", "shot_drone" };
        // Prevent one weapon's multi-projectile frame from clipping; other weapon kinds remain independent.
        private static readonly float[] WeaponIntervals = { .045f, .025f, .055f, .075f, .050f, .080f, .035f, .090f, .060f, .050f, .060f, .050f, .100f, .120f, .080f, .075f };
        private static readonly Dictionary<GameObject, OwnerState> OwnerStates = new Dictionary<GameObject, OwnerState>();
        private static readonly AudioClip[] WeaponClips = new AudioClip[WeaponCount];
        private static readonly bool[] WeaponClipLoaded = new bool[WeaponCount];
        private static AudioClip hitClip, breakClip, dangerClip, teslaJumpClip;
        private static bool hitLoaded, breakLoaded, dangerLoaded, teslaJumpLoaded;

        private sealed class OwnerState
        {
            internal readonly GameObject Owner;
            internal readonly float[] LastWeaponTimes = new float[WeaponCount];
            internal readonly float[] VoiceTimes = new float[PerOwnerVoiceCap];
            internal float LastTeslaJumpTime, LastHitTime, LastBreakTime;
            internal OwnerState(GameObject owner)
            {
                Owner = owner;
                for (int i = 0; i < WeaponCount; i++) LastWeaponTimes[i] = -100f;
                for (int i = 0; i < PerOwnerVoiceCap; i++) VoiceTimes[i] = -100f;
                LastTeslaJumpTime = -100f;
                LastHitTime = LastBreakTime = -100f;
            }
        }

        internal static void Shot(GameObject owner) { Shot(owner, 0); }

        internal static void Shot(GameObject owner, int weaponKind)
        {
            if (!CanPlay(owner)) return;
            weaponKind = Mathf.Clamp(weaponKind, 0, WeaponCount - 1);
            float now = Time.unscaledTime;
            OwnerState state = GetState(owner);
            if (now - state.LastWeaponTimes[weaponKind] < WeaponIntervals[weaponKind] || !ReserveVoice(state, now)) return;
            state.LastWeaponTimes[weaponKind] = now;
            AudioClip clip = GetWeaponClip(weaponKind);
            Play(owner, clip, ShotVolume(weaponKind));
        }

        /// <summary>Call once per successful Tesla chain hop, separately from the base shot.</summary>
        internal static void TeslaJump(GameObject owner)
        {
            if (!CanPlay(owner)) return;
            float now = Time.unscaledTime;
            OwnerState state = GetState(owner);
            if (now - state.LastTeslaJumpTime < .055f || !ReserveVoice(state, now)) return;
            state.LastTeslaJumpTime = now;
            if (!teslaJumpLoaded) { teslaJumpClip = global::DownloadedResources.Load<AudioClip>(ResourceRoot + "tesla_jump") ?? CreateHit(); teslaJumpLoaded = true; }
            Play(owner, teslaJumpClip, .12f);
        }

        internal static void Hit(GameObject owner)
        {
            if (!CanPlay(owner)) return;
            float now = Time.unscaledTime; OwnerState state = GetState(owner);
            if (now - state.LastHitTime < .04f || !ReserveVoice(state, now)) return;
            state.LastHitTime = now;
            if (!hitLoaded) { hitClip = global::DownloadedResources.Load<AudioClip>(ResourceRoot + "hit") ?? CreateHit(); hitLoaded = true; }
            Play(owner, hitClip, .18f);
        }
        internal static void Break(GameObject owner)
        {
            if (!CanPlay(owner)) return;
            float now = Time.unscaledTime; OwnerState state = GetState(owner);
            if (now - state.LastBreakTime < .12f || !ReserveVoice(state, now)) return;
            state.LastBreakTime = now;
            if (!breakLoaded) { breakClip = global::DownloadedResources.Load<AudioClip>(ResourceRoot + "break") ?? CreateBreak(); breakLoaded = true; }
            Play(owner, breakClip, .25f);
        }
        internal static void Danger(GameObject owner) { if (CanPlay(owner)) { if (!dangerLoaded) { dangerClip = global::DownloadedResources.Load<AudioClip>(ResourceRoot + "danger") ?? CreateDanger(); dangerLoaded = true; } Play(owner, dangerClip, .20f); } }

        /// <summary>Call from the arcade overlay's OnDestroy to release its static voice state immediately.</summary>
        internal static void CleanupOwnerState(GameObject owner)
        {
            if (owner != null) OwnerStates.Remove(owner);
        }

        private static AudioClip GetWeaponClip(int weaponKind)
        {
            if (!WeaponClipLoaded[weaponKind])
            {
                WeaponClips[weaponKind] = global::DownloadedResources.Load<AudioClip>(ResourceRoot + WeaponClipNames[weaponKind]);
                if (WeaponClips[weaponKind] == null) WeaponClips[weaponKind] = CreateFallbackShot(weaponKind);
                WeaponClipLoaded[weaponKind] = true;
            }
            return WeaponClips[weaponKind];
        }
        private static OwnerState GetState(GameObject owner)
        {
            OwnerState state;
            if (!OwnerStates.TryGetValue(owner, out state)) { state = new OwnerState(owner); OwnerStates.Add(owner, state); }
            return state;
        }
        private static bool ReserveVoice(OwnerState state, float now)
        {
            for (int i = 0; i < PerOwnerVoiceCap; i++) if (now - state.VoiceTimes[i] >= VoiceWindow) { state.VoiceTimes[i] = now; return true; }
            return false;
        }
        private static float ShotVolume(int weaponKind)
        {
            switch (weaponKind) { case 3: return .21f; case 5: return .12f; case 7: return .20f; case 12: return .17f; case 13: return .24f; case 14: return .17f; default: return .15f; }
        }
        private static void Play(GameObject owner, AudioClip clip, float volume)
        {
            if (clip == null || !CanPlay(owner)) return;
            AudioSource source = owner.GetComponent<AudioSource>();
            if (source == null) { source = owner.AddComponent<AudioSource>(); source.playOnAwake = false; source.loop = false; source.spatialBlend = 0f; }
            source.mute = AppSettings.I != null && !AppSettings.I.SoundEnabled;
            if (!source.mute) source.PlayOneShot(clip, volume);
        }
        private static bool CanPlay(GameObject owner) { return Application.isPlaying && owner != null && (AppSettings.I == null || AppSettings.I.SoundEnabled); }
        private static AudioClip CreateFallbackShot(int weaponKind) { float f = Mathf.Lerp(780f, 1480f, weaponKind / 15f); return CreateTone("DLW Corrosion Fallback Shot " + weaponKind, .075f, f, f * .42f, .72f); }
        private static AudioClip CreateHit() { return CreateTone("DLW Corrosion Fallback Hit", .055f, 760f, 280f, .62f); }
        private static AudioClip CreateBreak() { return CreateTone("DLW Corrosion Fallback Break", .19f, 260f, 90f, .78f); }
        private static AudioClip CreateDanger() { return CreateTone("DLW Corrosion Fallback Danger", .42f, 130f, 175f, .62f); }
        private static AudioClip CreateTone(string name, float duration, float startFrequency, float endFrequency, float amplitude)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration); float[] data = new float[samples];
            for (int i = 0; i < samples; i++) { float t = i / (float)SampleRate; float fade = 1f - i / (float)samples; float f = Mathf.Lerp(startFrequency, endFrequency, t / duration); data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * fade * fade * amplitude; }
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false); clip.SetData(data, 0); return clip;
        }
    }
}
