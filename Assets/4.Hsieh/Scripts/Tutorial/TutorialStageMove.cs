using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class TutorialStageMove : TutorialStageBase
{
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
    [SerializeField, Range(0.1f, 1f)] private float inputThreshold = 0.3f;
    [SerializeField, Min(0.1f)] private float requiredDistance = 10f;

    [Header("Rotation Settings")]
    [SerializeField, Range(0.1f, 1f)] private float rotateThreshold = 0.2f;
    [SerializeField, Min(1f)] private float requiredAngle = 90f;

    [Header("Boost Settings")]
    [SerializeField, Range(0.1f, 1f)] private float boostThreshold = 0.7f;
    [SerializeField, Min(0.1f)] private float boostRequiredTime = 1.5f;

    [Header("Completion Settings")]
    [SerializeField, Min(0f)] private float finishDelay = 2f;

    [Header("Debug")]
    [SerializeField] private bool showDebug = true;
    [SerializeField] private bool showDebugLog = false;

    // Action progress
    private readonly bool[] completed = new bool[ACTION_COUNT];
    private readonly float[] progress = new float[ACTION_COUNT];

    // Movement tracking
    private Vector3 previousPosition;
    private float previousYaw;
    private int previousFrame;

    // Input references
    private PlayerInput playerInput;
    private InputActionMap actionMap;

    private InputAction moveAction;
    private InputAction rotateAction;
    private InputAction leftTriggerAction;
    private InputAction rightTriggerAction;
    private InputAction keyboardPoseAction;

    // Runtime state
    private int completedCount;
    private float finishTimer;
    private bool allCompleted;

    // Debug
    private GUIStyle debugStyle;

    // Initialize stage
    public override void OnEnter(Player_CharacterController targetPlayer)
    {
        base.OnEnter(targetPlayer);

        Array.Clear(completed, 0, completed.Length);
        Array.Clear(progress, 0, progress.Length);

        completedCount = 0;
        finishTimer = 0f;
        allCompleted = false;

        FindInputActions();
        ResetTracking();
    }

    // Start stage
    public override void OnStart()
    {
        base.OnStart();

        ResetTracking();

        if (showDebugLog)
            Debug.Log("[TutorialMove] Stage started.");
    }

    // Allowed input actions
    public override string[] GetAllowedActions()
    {
        return new string[]
        {
            "Move",
            "Rotate",
            "ChangePostureOnKeyboard",
            "ChangePostureLeftTrigger",
            "ChangePostureRightTrigger"
        };
    }

    // Find input actions for debugging
    private void FindInputActions()
    {
        playerInput = player.GetComponentInChildren<PlayerInput>(true);

        if (playerInput == null || playerInput.actions == null)
        {
            Debug.LogWarning("[TutorialMove] PlayerInput not found.", this);
            return;
        }

        actionMap = playerInput.actions.FindActionMap("PalyerCharacterControll", false);

        if (actionMap == null)
        {
            Debug.LogWarning("[TutorialMove] Action map not found.", this);
            return;
        }

        moveAction = actionMap.FindAction("Move", false);
        rotateAction = actionMap.FindAction("Rotate", false);
        leftTriggerAction = actionMap.FindAction("ChangePostureLeftTrigger", false);
        rightTriggerAction = actionMap.FindAction("ChangePostureRightTrigger", false);
        keyboardPoseAction = actionMap.FindAction("ChangePostureOnKeyboard", false);
    }

    // Reset position and rotation tracking
    private void ResetTracking()
    {
        if (player == null) return;

        previousPosition = player.transform.position;
        previousYaw = player.transform.eulerAngles.y;
        previousFrame = Time.frameCount;
    }

    // Update stage
    public override void OnTick()
    {
        if (!IsRunning || IsCompleted) return;
        if (player == null || player.InputHandler == null) return;
        if (player.CurrentControllerMode != ControllerMode.Manual) return;

        // Wait before finishing the stage
        if (allCompleted)
        {
            finishTimer += Time.deltaTime;

            if (finishTimer >= finishDelay)
                CompleteStage();

            return;
        }

        // Ignore displacement during floor bounce
        if (Time.frameCount - previousFrame > 1)
        {
            ResetTracking();

            if (!completed[(int)TutorialAction.Boost])
                progress[(int)TutorialAction.Boost] = 0f;

            return;
        }

        Vector2 moveInput = player.InputHandler.MoveInput;
        float rotateInput = player.InputHandler.RotateInput;
        float poseInput = player.InputHandler.PoseInput;

        CheckMovement(moveInput);
        CheckRotation(rotateInput);
        CheckBoost(poseInput);

        ResetTracking();

        if (completedCount >= ACTION_COUNT)
        {
            allCompleted = true;
            finishTimer = 0f;

            if (showDebugLog)
                Debug.Log("[TutorialMove] All actions completed.");
        }
    }

    // Check horizontal movement distance
    private void CheckMovement(Vector2 input)
    {
        Vector3 displacement = player.transform.position - previousPosition;
        displacement.y = 0f;

        Quaternion yawRotation = Quaternion.Euler(0f, previousYaw, 0f);

        Vector3 forward = yawRotation * Vector3.forward;
        Vector3 right = yawRotation * Vector3.right;

        float forwardDistance = Vector3.Dot(displacement, forward);
        float rightDistance = Vector3.Dot(displacement, right);

        if (input.y >= inputThreshold)
            AddProgress(TutorialAction.Forward, forwardDistance, requiredDistance);

        if (input.y <= -inputThreshold)
            AddProgress(TutorialAction.Backward, -forwardDistance, requiredDistance);

        if (input.x <= -inputThreshold)
            AddProgress(TutorialAction.Left, -rightDistance, requiredDistance);

        if (input.x >= inputThreshold)
            AddProgress(TutorialAction.Right, rightDistance, requiredDistance);
    }

    // Check actual rotation angle
    private void CheckRotation(float rotateInput)
    {
        if (Mathf.Abs(rotateInput) < rotateThreshold) return;

        float currentYaw = player.transform.eulerAngles.y;
        float deltaAngle = Mathf.DeltaAngle(previousYaw, currentYaw);

        if (deltaAngle < 0f)
            AddProgress(TutorialAction.RotateLeft, -deltaAngle, requiredAngle);

        if (deltaAngle > 0f)
            AddProgress(TutorialAction.RotateRight, deltaAngle, requiredAngle);
    }

    // Check continuous boost duration
    private void CheckBoost(float poseInput)
    {
        int index = (int)TutorialAction.Boost;

        if (completed[index]) return;

        if (poseInput >= boostThreshold)
        {
            AddProgress(TutorialAction.Boost, Time.deltaTime, boostRequiredTime);
        }
        else
        {
            progress[index] = 0f;
        }
    }

    // Add action progress
    private void AddProgress(TutorialAction action, float amount, float target)
    {
        int index = (int)action;

        if (completed[index] || amount <= 0f) return;

        progress[index] = Mathf.Min(progress[index] + amount, target);

        if (progress[index] < target) return;

        completed[index] = true;
        completedCount++;

        if (showDebugLog)
            Debug.Log($"[TutorialMove] {action} completed ({completedCount}/{ACTION_COUNT})");
    }

    // Progress UI
    public override string GetProgressText()
    {
        bool pad = TutorialInput.IsGamepad;

        string forward = pad ? "↑" : "W";
        string backward = pad ? "↓" : "S";
        string left = pad ? "←" : "A";
        string right = pad ? "→" : "D";

        string rotateLeft = pad ? "R←" : "Q";
        string rotateRight = pad ? "R→" : "E";

        string movePrefix = pad ? "L　" : "";
        string boost = TutorialInput.Boost;

        return $"{movePrefix}{forward}：{GetStatus(TutorialAction.Forward)}　" +
               $"{backward}：{GetStatus(TutorialAction.Backward)}　" +
               $"{left}：{GetStatus(TutorialAction.Left)}　" +
               $"{right}：{GetStatus(TutorialAction.Right)}\n" +
               $"{rotateLeft}：{GetStatus(TutorialAction.RotateLeft)}　" +
               $"{rotateRight}：{GetStatus(TutorialAction.RotateRight)}　" +
               $"{boost}：{GetStatus(TutorialAction.Boost)}";
    }

    // Get individual action status
    private string GetStatus(TutorialAction action)
    {
        int index = (int)action;

        if (completed[index])
            return "<color=#70E5B3>OK</color>";

        float value = progress[index];

        switch (action)
        {
            case TutorialAction.Forward:
            case TutorialAction.Backward:
            case TutorialAction.Left:
            case TutorialAction.Right:
                return $"<color=#FFD966>{Mathf.FloorToInt(value)}/{requiredDistance:0.#}m</color>";

            case TutorialAction.RotateLeft:
            case TutorialAction.RotateRight:
                return $"<color=#FFD966>{Mathf.FloorToInt(value)}/{requiredAngle:0.#}°</color>";

            case TutorialAction.Boost:
                return $"<color=#FFD966>{Mathf.Floor(value * 10f) / 10f:F1}/{boostRequiredTime:F1}s</color>";
        }

        return "--";
    }

    // Exit stage
    public override void OnExit()
    {
        base.OnExit();

        allCompleted = false;
        finishTimer = 0f;
    }

    // Read action values for debugging
    private string GetActionValue(InputAction action)
    {
        if (action == null) return "NOT FOUND";
        if (!action.enabled) return "DISABLED";

        return action.ReadValue<float>().ToString("F2");
    }

    // Debug information
    //private void OnGUI()
    //{
    //    if (!showDebug || !IsRunning) return;
    //    if (player == null || player.InputHandler == null) return;

    //    if (debugStyle == null)
    //    {
    //        debugStyle = new GUIStyle(GUI.skin.label);
    //        debugStyle.fontSize = 17;
    //        debugStyle.normal.textColor = Color.yellow;
    //        debugStyle.richText = true;
    //    }

    //    Gamepad pad = Gamepad.current;

    //    string info = "<color=white>--- DEVICE ---</color>\n";
    //    info += $"Mode: {TutorialInput.CurrentDevice}\n";

    //    if (pad != null)
    //    {
    //        info += $"Gamepad: {pad.displayName}\n";
    //        info += $"Left Stick: {pad.leftStick.ReadValue()}\n";
    //        info += $"Right Stick X: {pad.rightStick.x.ReadValue():F2}\n";
    //        info += $"Right Stick Y: {pad.rightStick.y.ReadValue():F2}\n";
    //        info += $"LT: {pad.leftTrigger.ReadValue():F2}\n";
    //        info += $"RT: {pad.rightTrigger.ReadValue():F2}\n";
    //    }
    //    else
    //    {
    //        info += "<color=red>Gamepad Not Found</color>\n";
    //    }

    //    info += "\n<color=white>--- INPUT ACTIONS ---</color>\n";
    //    info += $"Move Enabled: {moveAction?.enabled}\n";
    //    info += $"Rotate: {GetActionValue(rotateAction)}\n";
    //    info += $"Left Trigger: {GetActionValue(leftTriggerAction)}\n";
    //    info += $"Right Trigger: {GetActionValue(rightTriggerAction)}\n";
    //    info += $"Keyboard Pose: {GetActionValue(keyboardPoseAction)}\n";

    //    info += "\n<color=white>--- PLAYER INPUT ---</color>\n";
    //    info += $"Move Input: {player.InputHandler.MoveInput}\n";
    //    info += $"Rotate Input: {player.InputHandler.RotateInput:F2}\n";
    //    info += $"Pose Input: {player.InputHandler.PoseInput:F2}\n";
    //    info += $"Input Locked: {player.InputHandler.IsInputLocked}\n";
    //    info += $"Yaw: {player.transform.eulerAngles.y:F1}\n";

    //    info += "\n<color=white>--- PROGRESS ---</color>\n";
    //    info += $"Rotate Left: {progress[(int)TutorialAction.RotateLeft]:F1}\n";
    //    info += $"Rotate Right: {progress[(int)TutorialAction.RotateRight]:F1}\n";
    //    info += $"Boost Time: {progress[(int)TutorialAction.Boost]:F2}\n";
    //    info += $"Completed: {completedCount}/{ACTION_COUNT}";

    //    GUI.Box(new Rect(10, 10, 390, 610), "");
    //    GUI.Label(new Rect(20, 15, 370, 600), info, debugStyle);
    //}
}