using Godot;
using STS2Mobile.Platform;
using Events = STS2Mobile.Platform.DevicePointer.Events;

namespace STS2Mobile.FullGame;

/// <summary>Forward iPad pointer input to both the launcher and the game, including paused menus.</summary>
public partial class PadPointer : Node
{
    private static readonly Vector2 Outside = new(-10000f, -10000f);
    private Vector2? _last;
    private bool _contactThisFrame;
    private MouseButton _held;
    private MouseButtonMask Mask => _held switch
    {
        MouseButton.Left => MouseButtonMask.Left,
        MouseButton.Right => MouseButtonMask.Right,
        _ => 0
    };

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GetWindow().WindowInput += ObserveContact;
    }

    public override void _ExitTree()
    {
        GetWindow().WindowInput -= ObserveContact;
        DevicePointer.TrackpadActive = false;
    }

    private void ObserveContact(InputEvent input)
    {
        // Godot dispatches the emulated press before the corresponding direct touch.
        if (input is InputEventScreenTouch or InputEventScreenDrag ||
            input is InputEventMouseButton { Pressed: true } && input.Device == InputEvent.DeviceIdEmulation)
        {
            DevicePointer.TrackpadActive = false;
            _contactThisFrame = true;
            _last = null;
        }
    }

    public override void _Process(double delta)
    {
        // Down and up must both survive a click shorter than one frame.
        while (true)
        {
            Events events = DevicePointer.Read(out float x, out float y, out float dx, out float dy);
            if (events == Events.None) break;
            Forward(events, new Vector2(x, y), new Vector2(dx, dy));
        }
        _contactThisFrame = false;
    }

    internal void Forward(Events events, Vector2 position, Vector2 scroll)
    {
        if ((events & (Events.Up | Events.Cancel)) != 0)
        {
            if (_held == 0) return;
            bool cancel = (events & Events.Cancel) != 0 || _contactThisFrame;
            MoveTo(cancel ? Outside : position);
            MouseButton button = _held;
            _held = 0;
            Button(button, cancel ? Outside : position, false, canceled: cancel);
            if (cancel) _last = null;
            return;
        }
        if (events == Events.None || _contactThisFrame) return;
        if (_held != 0)
        {
            if ((events & Events.Drag) != 0) MoveTo(position);
            return;
        }
        if (Input.IsMouseButtonPressed(MouseButton.Left)) return;
        if ((events & Events.Exited) != 0)
        {
            if (_last.HasValue) Move(Outside, Vector2.Zero);
            _last = null;
            return;
        }
        if ((events & (Events.Moved | Events.Down | Events.Scrolled)) == 0) return;
        DevicePointer.TrackpadActive = (events & Events.Pencil) == 0;
        MoveTo(position);
        if ((events & Events.Down) != 0)
        {
            _held = (events & Events.Secondary) != 0 ? MouseButton.Right : MouseButton.Left;
            Button(_held, position, true, doubleClick: (events & Events.DoubleClick) != 0);
        }
        if ((events & Events.Scrolled) != 0 && scroll != Vector2.Zero)
        {
            // Godot 4.5's macOS point sensitivity. Push directly to avoid double gesture dispatch.
            GetWindow().PushInput(new InputEventPanGesture { Position = position, Delta = -0.03f * scroll }, false);
        }
    }

    private void MoveTo(Vector2 position)
    {
        if (_last == position) return;
        Move(position, _last.HasValue ? position - _last.Value : Vector2.Right);
        _last = position;
    }

    private void Move(Vector2 position, Vector2 relative) =>
        Input.ParseInputEvent(new InputEventMouseMotion
        {
            Position = position, GlobalPosition = position, Relative = relative,
            ScreenRelative = relative, ButtonMask = Mask,
        });

    private void Button(MouseButton button, Vector2 position, bool pressed, bool doubleClick = false, bool canceled = false) =>
        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = position, GlobalPosition = position, ButtonIndex = button,
            ButtonMask = Mask, Pressed = pressed, DoubleClick = doubleClick, Canceled = canceled,
        });
}
