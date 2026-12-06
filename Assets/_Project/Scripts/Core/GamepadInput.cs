using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

// Gamepad input through the Input System. Standard pads use Xbox positions (South = A).
public static class GamepadInput
{
    private const float StickDeadZone = 0.2f;

    private static readonly Dictionary<int, List<ButtonControl>> buttonCache = new Dictionary<int, List<ButtonControl>>();

    public static Vector2 Move
    {
        get
        {
            Vector2 move = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            foreach (Gamepad pad in Gamepad.all)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude < StickDeadZone)
                {
                    stick = Vector2.zero;
                }
                Vector2 value = stick + pad.dpad.ReadValue();
                if (value.sqrMagnitude > move.sqrMagnitude)
                {
                    move = value;
                }
            }

            foreach (Joystick stick in GenericPads())
            {
                Vector2 value = stick.stick.ReadValue();
                if (value.magnitude < StickDeadZone)
                {
                    value = Vector2.zero;
                }
                if (stick.TryGetChildControl<DpadControl>("hat") is DpadControl hat)
                {
                    value += hat.ReadValue();
                }
                if (value.sqrMagnitude > move.sqrMagnitude)
                {
                    move = value;
                }
            }
#endif
            return Vector2.ClampMagnitude(move, 1f);
        }
    }

    public static bool JumpHeld => Any(Button.Jump, false);
    public static bool JumpPressed => Any(Button.Jump, true);
    public static bool DashPressed => Any(Button.Dash, true);
    public static bool SwingHeld => Any(Button.Swing, false);
    public static bool SwingPressed => Any(Button.Swing, true);
    public static bool InteractPressed => Any(Button.Interact, true);
    public static bool PausePressed => Any(Button.Pause, true);
    public static bool BackPressed => Any(Button.Back, true);

    private enum Button
    {
        Jump,
        Dash,
        Swing,
        Interact,
        Pause,
        Back
    }

    private static bool Any(Button button, bool pressedThisFrame)
    {
#if ENABLE_INPUT_SYSTEM
        foreach (Gamepad pad in Gamepad.all)
        {
            if (IsDown(pad, button, pressedThisFrame))
            {
                return true;
            }
        }

        foreach (Joystick stick in GenericPads())
        {
            if (IsDown(stick, button, pressedThisFrame))
            {
                return true;
            }
        }
#endif
        return false;
    }

#if ENABLE_INPUT_SYSTEM
    private static bool IsDown(Gamepad pad, Button button, bool pressed)
    {
        switch (button)
        {
            case Button.Jump: return Check(pad.buttonSouth, pressed);
            case Button.Dash: return Check(pad.buttonWest, pressed) || Check(pad.rightTrigger, pressed);
            case Button.Swing: return Check(pad.rightShoulder, pressed) || Check(pad.leftShoulder, pressed);
            case Button.Interact: return Check(pad.buttonNorth, pressed);
            case Button.Pause: return Check(pad.startButton, pressed);
            case Button.Back: return Check(pad.buttonEast, pressed);
            default: return false;
        }
    }

    // Pads that macOS exposes as plain HID, e.g. the 8BitDo in its default mode
    private static bool IsDown(Joystick pad, Button button, bool pressed)
    {
        switch (button)
        {
            case Button.Jump: return Raw(pad, 0, pressed);
            case Button.Dash: return Raw(pad, 3, pressed) || Trigger(pad, "z") || Trigger(pad, "rz");
            case Button.Swing: return Raw(pad, 6, pressed) || Raw(pad, 7, pressed);
            case Button.Interact: return Raw(pad, 4, pressed);
            case Button.Pause: return Raw(pad, 11, pressed);
            case Button.Back: return Raw(pad, 1, pressed);
            default: return false;
        }
    }

    private static bool Raw(Joystick pad, int index, bool pressed)
    {
        List<ButtonControl> buttons = Buttons(pad);
        return index < buttons.Count && Check(buttons[index], pressed);
    }

    // HID buttons in order, the first one is named "trigger"
    private static List<ButtonControl> Buttons(Joystick pad)
    {
        if (buttonCache.TryGetValue(pad.deviceId, out List<ButtonControl> cached))
        {
            return cached;
        }

        List<ButtonControl> list = new List<ButtonControl>();
        foreach (InputControl control in pad.allControls)
        {
            if (control is ButtonControl button && (control.name == "trigger" || control.name.StartsWith("button")))
            {
                list.Add(button);
            }
        }
        list.Sort((x, y) => ButtonNumber(x.name).CompareTo(ButtonNumber(y.name)));
        buttonCache[pad.deviceId] = list;
        return list;
    }

    private static int ButtonNumber(string name)
    {
        if (name == "trigger")
        {
            return 1;
        }
        return int.TryParse(name.Substring("button".Length), out int n) ? n : int.MaxValue;
    }

    private static bool Trigger(Joystick pad, string axisName)
    {
        AxisControl axis = pad.TryGetChildControl<AxisControl>(axisName);
        return axis != null && axis.ReadValue() > 0.6f;
    }

    private static IEnumerable<Joystick> GenericPads()
    {
        foreach (InputDevice device in InputSystem.devices)
        {
            if (device is Joystick stick)
            {
                yield return stick;
            }
        }
    }

    private static bool Check(ButtonControl control, bool pressed) => pressed ? control.wasPressedThisFrame : control.isPressed;
#endif
}
