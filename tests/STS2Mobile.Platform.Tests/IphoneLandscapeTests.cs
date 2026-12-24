namespace STS2Mobile.Platform.Tests;

/// <summary>The landscape corner buttons on the screen of every iPhone the app runs on, in both screen fits.</summary>
public sealed class IphoneLandscapeTests
{
    // The game's Back and confirm buttons, and how far they reach past the edge of the canvas.
    private const float ButtonWidth = 200f, ButtonHeight = 110f, EdgeOverhang = 40f;

    // Landscape points, and the side and bottom safe-area insets.
    private static readonly (string Name, int Wide, int High, int Side, int Bottom)[] Phones =
    [
        ("iPhone SE (1st generation)", 568, 320, 0, 0),
        ("iPhone SE, 8", 667, 375, 0, 0),
        ("iPhone 8 Plus", 736, 414, 0, 0),
        ("iPhone X, XS, 11 Pro", 812, 375, 44, 21),
        ("iPhone 12 mini, 13 mini", 812, 375, 50, 21),
        ("iPhone 12, 13, 14, 16e, 17e", 844, 390, 47, 21),
        ("iPhone 14 Pro, 15, 15 Pro, 16", 852, 393, 59, 21),
        ("iPhone 16 Pro, 17, 17 Pro, 18 Pro", 874, 402, 62, 21),
        ("iPhone XR, 11, XS Max, 11 Pro Max", 896, 414, 48, 21),
        ("iPhone Air", 912, 420, 68, 21),
        ("iPhone 12 Pro Max, 13 Pro Max, 14 Plus", 926, 428, 47, 21),
        ("iPhone 14 Pro Max, 15 Plus, 15 Pro Max, 16 Plus", 932, 430, 59, 21),
        ("iPhone 16 Pro Max, 17 Pro Max, 18 Pro Max", 956, 440, 62, 21),
    ];

    public static TheoryData<string, ScreenFit> Screens()
    {
        var data = new TheoryData<string, ScreenFit>();
        foreach (var phone in Phones)
        {
            data.Add(phone.Name, ScreenFit.SafeArea);
            data.Add(phone.Name, ScreenFit.FullScreen);
        }
        return data;
    }

    private static LandscapeSafeBounds Measure(string name, ScreenFit fit)
    {
        var phone = Phones.Single(p => p.Name == name);
        double inset = (double)phone.Side / phone.Wide;
        long aspect = SafeAreaCanvas.Choose(phone.Wide * 3, phone.High * 3, inset, fit, out int width, out int height);
        if (aspect == SafeAreaCanvas.Expand) width = Math.Max(width, height * phone.Wide / phone.High);
        // A letterboxed canvas already lies between the side insets.
        float side = aspect == SafeAreaCanvas.Keep ? 0f : (float)(width * inset);
        return LandscapeLayoutMath.ComputeSafeBounds(width, height, side, 0f, width - side,
            height - phone.Bottom * (float)height / phone.High, inset, fit, phone.High);
    }

    private static UiRect Place(LandscapeSafeBounds safe, bool confirm)
    {
        LandscapeCornerButtonPlacement placed = LandscapeLayoutMath.ComputeCornerButtonPlacement(
            confirm ? safe.CanvasWidth + EdgeOverhang - ButtonWidth : -EdgeOverhang,
            726f,
            confirm ? safe.CanvasWidth + 20f : -220f,
            ButtonHeight, confirm, safe, safe.Bottom - 18f);
        return new UiRect(placed.ShowX, placed.ShowY, ButtonWidth, ButtonHeight);
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void CornerButtonsKeepA44PointTouchAreaThroughAPress(string name, ScreenFit fit)
    {
        LandscapeSafeBounds safe = Measure(name, fit);
        foreach (bool confirm in new[] { false, true })
        {
            UiRect button = Place(safe, confirm);
            bool shown = false;
            // The game grows a button to 1.05 under a finger, then shrinks a held confirm button to 0.95.
            foreach (float scale in new[] { 1f, 1.05f, 1f, 0.95f, 1f })
            {
                float top = button.CenterY - ButtonHeight * scale * 0.5f;
                HitPadGrowth growth = LandscapeLayoutMath.ComputeHitPadGrowth(ButtonWidth, ButtonHeight, scale, scale,
                    safe.TouchTarget, safe.TouchTarget, top, clampTopToZero: false, bottomLimit: safe.Bottom);
                bool needed = LandscapeLayoutMath.NeedsHitPad(growth, shown);
                Assert.False(shown && !needed, $"The touch area goes away at {scale} during a press.");
                shown = needed;
                float touchHeight = (ButtonHeight + (shown ? growth.Top + growth.Bottom : 0f)) * scale;
                Assert.True(touchHeight >= safe.TouchTarget - 0.6f, $"{touchHeight} of {safe.TouchTarget} units at {scale}.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void CornerButtonsStayInsideTheSafeEdges(string name, ScreenFit fit)
    {
        LandscapeSafeBounds safe = Measure(name, fit);
        Assert.False(safe.IsDesktopSized);
        UiRect back = Place(safe, confirm: false), confirm = Place(safe, confirm: true);
        Assert.Equal(safe.Left - EdgeOverhang, back.X, 0.01f);
        Assert.Equal(safe.Right + EdgeOverhang, confirm.Right, 0.01f);
        foreach (UiRect button in new[] { back, confirm })
        {
            Assert.True(button.Bottom <= safe.Bottom);
            float reachable = Math.Min(button.Right, safe.Right) - Math.Max(button.X, safe.Left);
            Assert.True(reachable >= safe.TouchTarget - 0.6f, $"{reachable} of {safe.TouchTarget} units inside the safe edges.");
        }
        Assert.True(back.Right < confirm.X);
    }

    [Fact]
    public void AControlLargerThanTheTargetGetsNoTouchArea()
    {
        HitPadGrowth none = LandscapeLayoutMath.ComputeHitPadGrowth(ButtonWidth, ButtonHeight, 1f, 1f, 108f, 108f, 700f, false);
        Assert.False(LandscapeLayoutMath.NeedsHitPad(none, shown: false));
    }
}
