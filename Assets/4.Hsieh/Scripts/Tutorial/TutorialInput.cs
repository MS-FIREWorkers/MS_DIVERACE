using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

public static class TutorialInput
{
    public enum DeviceType
    {
        Keyboard,
        Xbox,
        PlayStation
    }

    public static DeviceType CurrentDevice { get; private set; } = DeviceType.Keyboard;

    public static bool IsGamepad => CurrentDevice != DeviceType.Keyboard;
    public static bool IsPlayStation => CurrentDevice == DeviceType.PlayStation;

    private static Gamepad trackedGamepad;

    private static bool leftStickActive;
    private static bool rightStickActive;
    private static bool leftTriggerActive;
    private static bool rightTriggerActive;

    private const float ACTIVE_THRESHOLD = 0.35f;
    private const float RELEASE_THRESHOLD = 0.2f;

    // Detect the last active input device
    public static bool UpdateDevice()
    {
        DeviceType previousDevice = CurrentDevice;

        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        if (trackedGamepad != gamepad)
        {
            trackedGamepad = gamepad;

            leftStickActive = false;
            rightStickActive = false;
            leftTriggerActive = false;
            rightTriggerActive = false;
        }

        if (gamepad == null)
        {
            CurrentDevice = DeviceType.Keyboard;
        }
        else if (IsGamepadUsed(gamepad))
        {
            CurrentDevice = gamepad is DualShockGamepad
                ? DeviceType.PlayStation
                : DeviceType.Xbox;
        }

        if (keyboard != null)
        {
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;

                CurrentDevice = DeviceType.Keyboard;
                break;
            }
        }

        return previousDevice != CurrentDevice;
    }

    // Detect gamepad input
    private static bool IsGamepadUsed(Gamepad gamepad)
    {
        bool used =
            gamepad.buttonSouth.wasPressedThisFrame ||
            gamepad.buttonEast.wasPressedThisFrame ||
            gamepad.buttonNorth.wasPressedThisFrame ||
            gamepad.buttonWest.wasPressedThisFrame ||
            gamepad.leftShoulder.wasPressedThisFrame ||
            gamepad.rightShoulder.wasPressedThisFrame ||
            gamepad.leftStickButton.wasPressedThisFrame ||
            gamepad.rightStickButton.wasPressedThisFrame ||
            gamepad.startButton.wasPressedThisFrame ||
            gamepad.selectButton.wasPressedThisFrame ||
            gamepad.dpad.up.wasPressedThisFrame ||
            gamepad.dpad.down.wasPressedThisFrame ||
            gamepad.dpad.left.wasPressedThisFrame ||
            gamepad.dpad.right.wasPressedThisFrame;

        used |= CheckAxis(gamepad.leftStick.ReadValue().magnitude, ref leftStickActive);
        used |= CheckAxis(gamepad.rightStick.ReadValue().magnitude, ref rightStickActive);
        used |= CheckAxis(gamepad.leftTrigger.ReadValue(), ref leftTriggerActive);
        used |= CheckAxis(gamepad.rightTrigger.ReadValue(), ref rightTriggerActive);

        return used;
    }

    // Prevent unwanted switching caused by stick drift
    private static bool CheckAxis(float value, ref bool active)
    {
        if (value <= RELEASE_THRESHOLD)
        {
            active = false;
            return false;
        }

        if (!active && value >= ACTIVE_THRESHOLD)
        {
            active = true;
            return true;
        }

        return false;
    }

    // Confirm input
    public static bool ConfirmPressed(Key key)
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        if (keyboard != null)
        {
            if (key != Key.None && keyboard[key].wasPressedThisFrame) return true;
            if (key == Key.Enter && keyboard.numpadEnterKey.wasPressedThisFrame) return true;
        }

        return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
    }

    // Skip input
    public static bool SkipPressed(Key key)
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        if (keyboard != null && key != Key.None && keyboard[key].wasPressedThisFrame)
            return true;

        return gamepad != null && gamepad.buttonEast.wasPressedThisFrame;
    }

    // Input labels
    public static string Move => IsGamepad ? "左スティック" : "W・A・S・Dキー";
    public static string Rotate => IsGamepad ? "右スティック" : "Q・Eキー";

    public static string Forward => IsGamepad ? "左スティック↑" : "W";
    public static string Backward => IsGamepad ? "左スティック↓" : "S";
    public static string Left => IsGamepad ? "左スティック←" : "A";
    public static string Right => IsGamepad ? "左スティック→" : "D";

    public static string RotateLeft => IsGamepad ? "右スティック←" : "Q";
    public static string RotateRight => IsGamepad ? "右スティック→" : "E";

    public static string Boost => !IsGamepad ? "左Shift" : IsPlayStation ? "L2 + R2" : "LT + RT";

    public static string ConfirmLabel(Key key)
    {
        return !IsGamepad ? key.ToString() : IsPlayStation ? "×" : "A";
    }

    public static string SkipLabel(Key key)
    {
        return !IsGamepad ? key.ToString() : IsPlayStation ? "○" : "B";
    }

    // Replace tutorial input placeholders
    public static string FormatText(string text, Key confirmKey, Key skipKey)
    {
        if (string.IsNullOrEmpty(text)) return "";

        return text.Replace("{MOVE}", Move)
                   .Replace("{ROTATE}", Rotate)
                   .Replace("{BOOST}", Boost)
                   .Replace("{NEXT}", ConfirmLabel(confirmKey))
                   .Replace("{SKIP}", SkipLabel(skipKey))
                   .Replace("{FORWARD}", Forward)
                   .Replace("{BACKWARD}", Backward)
                   .Replace("{LEFT}", Left)
                   .Replace("{RIGHT}", Right)
                   .Replace("{ROTATE_LEFT}", RotateLeft)
                   .Replace("{ROTATE_RIGHT}", RotateRight);
    }
}