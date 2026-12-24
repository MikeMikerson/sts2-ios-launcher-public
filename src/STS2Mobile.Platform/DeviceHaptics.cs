namespace STS2Mobile.Platform;

/// <summary>Native iOS haptic feedback (<c>native/haptics.mm</c>); no-op off iOS or on devices without a haptic engine.</summary>
public static unsafe class DeviceHaptics
{
    private static readonly delegate* unmanaged<int> SupportedFunction =
        (delegate* unmanaged<int>)NativeExports.Find("sts2_haptics_supported");
    private static readonly delegate* unmanaged<int, void> ImpactFunction =
        (delegate* unmanaged<int, void>)NativeExports.Find("sts2_haptic_impact");
    private static readonly delegate* unmanaged<int, void> NotifyFunction =
        (delegate* unmanaged<int, void>)NativeExports.Find("sts2_haptic_notify");

    /// <summary>False on iPad and hardware without a Taptic Engine; true off iOS so tests see all controls.</summary>
    public static bool Supported => SupportedFunction == null || SupportedFunction() != 0;

    public static void Selection() => Impact(0);
    public static void PrimaryTap() => Impact(1);
    public static void LightTap() => Impact(2);

    public static void Success() => Notify(0);
    public static void Warning() => Notify(1);
    public static void Error() => Notify(2);

    private static void Impact(int style)
    {
        if (ImpactFunction != null) ImpactFunction(style);
    }

    private static void Notify(int kind)
    {
        if (NotifyFunction != null) NotifyFunction(kind);
    }
}
