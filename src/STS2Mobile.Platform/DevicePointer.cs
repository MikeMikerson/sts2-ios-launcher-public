namespace STS2Mobile.Platform;

/// <summary>Coalesced hover coordinates (window pixels) and scroll (UIKit points) since the last frame.</summary>
public static unsafe class DevicePointer
{
    [Flags]
    public enum Events
    {
        None = 0, Moved = 1, Exited = 2, Scrolled = 4, Pencil = 8, Down = 16, Drag = 32,
        Up = 64, Cancel = 128, Secondary = 256, DoubleClick = 512
    }

    /// <summary>Last active input source. Shared with the game host for touch-only UI.</summary>
    public static bool TrackpadActive { get; set; }

    private static readonly delegate* unmanaged<float*, float*, float*, float*, int> ReadFunction =
        (delegate* unmanaged<float*, float*, float*, float*, int>)NativeExports.Find("sts2_pointer_read");

    public static bool Available => ReadFunction != null;

    public static Events Read(out float x, out float y, out float dx, out float dy)
    {
        float px = 0, py = 0, sx = 0, sy = 0;
        int flags = ReadFunction == null ? 0 : ReadFunction(&px, &py, &sx, &sy);
        x = px;
        y = py;
        dx = sx;
        dy = sy;
        return (Events)flags;
    }
}
