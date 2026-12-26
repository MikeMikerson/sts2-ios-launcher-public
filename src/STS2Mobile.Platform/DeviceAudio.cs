namespace STS2Mobile.Platform;

/// <summary>Whether the game is heard in silent mode (<c>native/voice_audio.mm</c>); no-op off iOS.</summary>
public static unsafe class DeviceAudio
{
    public static void SetSoundInSilentMode(bool enabled)
    {
        var call = (delegate* unmanaged<int, void>)NativeExports.Find("sts2_audio_sound_in_silent_mode");
        if (call != null) call(enabled ? 1 : 0);
    }
}
