using UnityEngine;

public class TutorialStageWallSlide : TutorialStageBase
{
    [Header("Stage Objects")]
    [SerializeField] private GameObject wallRoot;

    [Header("Wall Slide Settings")]
    [SerializeField, Min(0.1f)] private float requiredSlideTime = 1.5f;
    [SerializeField, Min(0f)] private float observationTime = 1f;

    private float slideTimer;
    private float observationTimer;

    private bool isSliding;
    private bool slideCompleted;
    private bool waitingForExit;
    private bool exitCompleted;

    private void Awake()
    {
        if (wallRoot != null)
            wallRoot.SetActive(false);
    }

    // Initialize stage
    public override void OnEnter(Player_CharacterController targetPlayer)
    {
        base.OnEnter(targetPlayer);

        slideTimer = 0f;
        observationTimer = 0f;

        isSliding = false;
        slideCompleted = false;
        waitingForExit = false;
        exitCompleted = false;

        if (wallRoot != null)
            wallRoot.SetActive(true);
        else
            Debug.LogWarning("[Tutorial] Wall Root is missing.", this);
    }

    // Allowed actions
    public override string[] GetAllowedActions()
    {
        return new string[] { "Move", "Rotate", "ChangePostureOnKeyboard" };
    }

    // Subscribe to wall slide events
    public override void OnStart()
    {
        base.OnStart();

        player.OnWallSlideStarted -= OnWallSlideStarted;
        player.OnWallSlideEnded -= OnWallSlideEnded;

        player.OnWallSlideStarted += OnWallSlideStarted;
        player.OnWallSlideEnded += OnWallSlideEnded;
    }

    // Start wall slide
    private void OnWallSlideStarted()
    {
        if (!IsRunning || IsCompleted || exitCompleted) return;

        isSliding = true;
        slideTimer = 0f;

        Debug.Log("[Tutorial] Wall slide started.");
    }

    // End wall slide
    private void OnWallSlideEnded()
    {
        if (!IsRunning || IsCompleted) return;

        isSliding = false;

        if (slideCompleted)
        {
            waitingForExit = false;
            exitCompleted = true;
            observationTimer = 0f;

            Debug.Log("[Tutorial] Wall slide completed.");
        }
        else
        {
            slideTimer = 0f;

            Debug.Log("[Tutorial] Wall slide interrupted.");
        }
    }

    // Update stage
    public override void OnTick()
    {
        if (!IsRunning || IsCompleted) return;

        if (exitCompleted)
        {
            observationTimer += Time.deltaTime;

            if (observationTimer >= observationTime)
                CompleteStage();

            return;
        }

        bool inWallState =
            player.StateMachine.CurrentState == player.StateMachine.StateWallSide;

        // Reset progress if the wall state was interrupted
        if (isSliding && !inWallState)
        {
            isSliding = false;
            slideCompleted = false;
            waitingForExit = false;
            slideTimer = 0f;
        }

        if (!isSliding || slideCompleted) return;

        slideTimer += Time.deltaTime;

        if (slideTimer >= requiredSlideTime)
        {
            slideTimer = requiredSlideTime;
            slideCompleted = true;
            waitingForExit = true;
        }
    }

    // Progress UI
    public override string GetProgressText()
    {
        if (exitCompleted)
            return "<color=#70E5B3>ウォールスライド成功！</color>";

        if (waitingForExit)
            return "<color=#70E5B3>壁から離れてください。</color>";

        if (isSliding)
            return $"<color=#FFD966>滑走時間：{slideTimer:F1} / {requiredSlideTime:F1} 秒</color>";

        return $"滑走時間：0.0 / {requiredSlideTime:F1} 秒";
    }

    // Cleanup stage
    public override void OnExit()
    {
        if (player != null)
        {
            player.OnWallSlideStarted -= OnWallSlideStarted;
            player.OnWallSlideEnded -= OnWallSlideEnded;
        }

        if (wallRoot != null)
            wallRoot.SetActive(false);

        base.OnExit();
    }
}