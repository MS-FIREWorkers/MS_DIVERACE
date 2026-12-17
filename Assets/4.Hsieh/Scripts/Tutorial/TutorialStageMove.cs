using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class TutorialStageMove : TutorialStageBase
{
    // Tutorial Actions
    private enum TutorialAction
    {
        Forward,
        Backward,
        Left,
        Right,
        RotateLeft,
        RotateRight,
        Boost,
        Count
    }

    private const int ACTION_COUNT = (int)TutorialAction.Count;

    [Header("Movement Settings")]
    [SerializeField, Range(0.1f, 1f)] private float inputThreshold = 0.5f;
    [SerializeField, Min(0.01f)] private float requiredTime = 0.2f;
    [SerializeField, Min(0.01f)] private float boostRequiredTime = 1.5f;

    private readonly bool[] completed = new bool[ACTION_COUNT];
    private readonly float[] timers = new float[ACTION_COUNT];
    private int completedCount;

    // Initialize stage
    public override void OnEnter(Player_CharacterController targetPlayer)
    {
        base.OnEnter(targetPlayer);

        Array.Clear(completed, 0, completed.Length);
        Array.Clear(timers, 0, timers.Length);
        completedCount = 0;
    }

    // Allowed input actions
    public override string[] GetAllowedActions()
    {
        return new string[] { "Move", "Rotate", "ChangePostureOnKeyboard" };
    }

    // Update stage
    public override void OnTick()
    {
        if (!IsRunning || IsCompleted) return;
        if (player == null || player.InputHandler == null) return;
        if (player.CurrentControllerMode != ControllerMode.Manual) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        Vector2 input = player.InputHandler.MoveInput;

        // Movement
        CheckAction(TutorialAction.Forward, input.y > inputThreshold);
        CheckAction(TutorialAction.Backward, input.y < -inputThreshold);
        CheckAction(TutorialAction.Left, input.x < -inputThreshold);
        CheckAction(TutorialAction.Right, input.x > inputThreshold);

        // Rotation
        CheckAction(TutorialAction.RotateLeft, keyboard.qKey.isPressed && !keyboard.eKey.isPressed);
        CheckAction(TutorialAction.RotateRight, keyboard.eKey.isPressed && !keyboard.qKey.isPressed);

        // Boost
        CheckAction(TutorialAction.Boost, keyboard.leftShiftKey.isPressed);

        if (completedCount >= ACTION_COUNT)
        {
            CompleteStage();
        }
    }

    // Check action completion
    private void CheckAction(TutorialAction action, bool pressed)
    {
        int index = (int)action;

        if (completed[index]) return;

        timers[index] = pressed ? timers[index] + Time.deltaTime : 0f;

        float targetTime = action == TutorialAction.Boost ? boostRequiredTime : requiredTime;

        if (timers[index] < targetTime) return;

        completed[index] = true;
        completedCount++;

        Debug.Log($"[Tutorial] {action} completed ({completedCount}/{ACTION_COUNT})");
    }

    // Progress UI
    public override string GetProgressText()
    {
        return $"W：{GetStatus(TutorialAction.Forward)}　" +
               $"S：{GetStatus(TutorialAction.Backward)}　" +
               $"A：{GetStatus(TutorialAction.Left)}　" +
               $"D：{GetStatus(TutorialAction.Right)}\n" +
               $"Q：{GetStatus(TutorialAction.RotateLeft)}　" +
               $"E：{GetStatus(TutorialAction.RotateRight)}　" +
               $"Shift：{GetStatus(TutorialAction.Boost)}";
    }

    private string GetStatus(TutorialAction action)
    {
        int index = (int)action;

        if (completed[index]) return "<color=#70E5B3>OK</color>";

        if (action == TutorialAction.Boost)
        {
            float progress = Mathf.Clamp01(timers[index] / boostRequiredTime);
            return $"<color=#FFD966>{progress:P0}</color>";
        }

        return "--";
    }
}