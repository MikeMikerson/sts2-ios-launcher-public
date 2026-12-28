using Godot;
using STS2Mobile.FullGame;
using STS2Mobile.Platform;
using Events = STS2Mobile.Platform.DevicePointer.Events;

public partial class Test : Node
{
    private static void Check(bool value, string purpose)
    {
        if (!value) throw new Exception(purpose);
        GD.Print("PASS ", purpose);
    }

    public override async void _Ready()
    {
        try
        {
            var tree = GetTree();
            var input = new PadPointer();
            AddChild(input);
            var map = new Control { Position = new Vector2(30, 40), Size = new Vector2(420, 400) };
            AddChild(map);
            var control = new Button { Position = new Vector2(50, 40), Size = new Vector2(120, 120), Text = "Card" };
            map.AddChild(control);
            int entered = 0, exited = 0, presses = 0, pans = 0, motions = 0;
            Vector2 pan = default;
            control.MouseEntered += () => entered++;
            control.MouseExited += () => exited++;
            control.Pressed += () => presses++;
            map.GuiInput += e => { if (e is InputEventPanGesture p) { pans++; pan = p.Delta; } };
            control.GuiInput += e => { if (e is InputEventMouseMotion m && m.Device != InputEvent.DeviceIdEmulation) motions++; };
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Check(!DevicePointer.Available && DevicePointer.Read(out _, out _, out _, out _) == Events.None, "non-iOS has no native events");
            Vector2 pos = GetWindow().GetFinalTransform() * new Vector2(120, 110);
            input.Forward(Events.Moved, pos, default);
            Input.FlushBufferedEvents();
            Check(entered == 1 && motions == 1 && presses == 0 && control.IsHovered(), "real mouse hover with no activation");
            input.Forward(Events.Scrolled, pos, new Vector2(0, -25));
            Check(pans == 1 && pan.IsEqualApprox(new Vector2(0, 0.75f)), "one correctly scaled upward swipe through card to map");
            input.Forward(Events.Scrolled, pos, new Vector2(0, 10));
            Check(pans == 2 && pan.Y < 0, "reverse scrolling");
            input.Forward(Events.Scrolled, pos, Vector2.Zero);
            input.Forward(Events.Exited, default, default);
            Input.FlushBufferedEvents();
            Check(pans == 2 && exited == 1 && !control.IsHovered() && presses == 0, "leaving the surface clears hover without a click or stray pan");
            input.Forward(Events.Moved, pos, default);
            Input.FlushBufferedEvents();
            Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = pos, Pressed = true });
            Input.FlushBufferedEvents();
            input.Forward(Events.Exited, default, default);
            input.Forward(Events.Scrolled, pos, new Vector2(5, 9));
            Input.FlushBufferedEvents();
            Check(exited == 1 && pans == 2 && Input.IsMouseButtonPressed(MouseButton.Left), "Pencil contact owns the drag");
            Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = pos, Pressed = false });
            Input.FlushBufferedEvents();
            Check(presses == 1, "touch still produces exactly one click");
            Check(!DevicePointer.TrackpadActive, "touch restores the mobile choice controls");
            input._Process(0);
            input.Forward(Events.Moved | Events.Pencil, pos, default);
            Input.FlushBufferedEvents();
            Check(!DevicePointer.TrackpadActive, "Pencil hover preserves touch selection");
            input.Forward(Events.Moved, pos, default);
            Check(DevicePointer.TrackpadActive, "stationary pointer switches to desktop choices");

            var clicks = new List<InputEventMouseButton>();
            int touchCount = 0, drags = 0;
            GetWindow().WindowInput += evt =>
            {
                if (evt is InputEventMouseButton b) clicks.Add(b);
                if (evt is InputEventScreenTouch) touchCount++;
                if (evt is InputEventMouseMotion motion && motion.ButtonMask == MouseButtonMask.Left) drags++;
            };
            input.Forward(Events.Down, pos, default);
            input.Forward(Events.Up, pos, default);
            Input.FlushBufferedEvents();
            Check(clicks.Count == 2 && clicks[0].Pressed && !clicks[1].Pressed &&
                clicks.All(b => b.Device != InputEvent.DeviceIdEmulation && b.ButtonIndex == MouseButton.Left)
                && touchCount == 0 && presses == 2, "quick click goes through the desktop path exactly once");

            input.Forward(Events.Down | Events.Secondary, pos, default);
            input.Forward(Events.Up, pos, default);
            Input.FlushBufferedEvents();
            Check(clicks.Count == 4 && clicks[2].ButtonIndex == MouseButton.Right && clicks[3].ButtonIndex == MouseButton.Right
                && presses == 2, "secondary click cannot make a primary selection");

            input.Forward(Events.Down, pos, default);
            input.Forward(Events.Drag, pos + new Vector2(10, 10), default);
            Input.FlushBufferedEvents();
            Check(drags == 1 && Input.IsMouseButtonPressed(MouseButton.Left), "trackpad drag keeps the left button held");
            input.Forward(Events.Cancel, pos, default);
            input.Forward(Events.Up, pos, default);
            Input.FlushBufferedEvents();
            Check(!Input.IsMouseButtonPressed(MouseButton.Left) && presses == 2 && clicks.Count == 6,
                "interrupted click releases without buying and ignores a stray up");
            input.Forward(Events.Moved | Events.Pencil, pos, default);
            Input.FlushBufferedEvents();
            Check(!DevicePointer.TrackpadActive, "returning to Pencil leaves desktop mode");
            input.Forward(Events.Down, pos, default);
            input.Forward(Events.Up, pos, default);
            Input.FlushBufferedEvents();
            Check(DevicePointer.TrackpadActive && presses == 3, "first trackpad click works with no prior cursor motion");
            Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = pos, Pressed = true });
            Input.FlushBufferedEvents();
            Check(!DevicePointer.TrackpadActive, "first direct press restores the touch path before release");
            Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = pos, Pressed = false });
            Input.FlushBufferedEvents();
            GD.Print("Pointer tests complete");
            tree.Quit();
        }
        catch (Exception e)
        {
            GD.PrintErr("FAIL ", e);
            GetTree().Quit(1);
        }
    }
}
