
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public class TutorialStepManager : MonoBehaviour
{
    public enum CompletionCondition
    {
        Manual,
        MoveFourDirections
    }

    private enum TutorialPhase
    {
        WaitingForPlayer,
        Introduction,
        PlayingStage,
        Finished
    }

    [Serializable]
    public class IntroductionPage
    {
        [TextArea(3, 12)]
        public string text;
    }

    [Serializable]
    public class TutorialStage
    {
        public string title = "";

        [TextArea(3, 12)]
        public string description = "";

        public CompletionCondition completionCondition =
            CompletionCondition.Manual;
    }

    // ==========================================
    // References
    // ==========================================

    [Header("Player References")]
    [SerializeField]
    private Player_CharacterController player;

    [SerializeField]
    private PlayerInput playerInput;

    [Header("Tutorial UI")]
    [SerializeField]
    private GameObject tutorialPanel;

    [SerializeField]
    private TMP_Text titleText;

    [SerializeField]
    private TMP_Text descriptionText;

    [SerializeField]
    private TMP_Text progressText;

    [SerializeField]
    private TMP_Text hintText;

    // ==========================================
    // Introduction
    // ==========================================

    [Header("Introduction")]
    [SerializeField]
    private string introductionTitle =
        "チュートリアルへようこそ";

    [SerializeField]
    private IntroductionPage[] introductionPages =
    {
        new IntroductionPage
        {
            text =
                "ここでは基本操作を練習します。\n" +
                "画面の案内に従って操作してください。"
        },
        new IntroductionPage
        {
            text =
                "最初に前後左右の移動を練習します。\n" +
                "Enterキーで練習を開始してください。"
        }
    };

    // ==========================================
    // Stages
    // ==========================================

    [Header("Tutorial Stages")]
    [SerializeField]
    private TutorialStage[] stages =
    {
        new TutorialStage
        {
            title = "基本移動",
            description =
                "W・A・S・Dキーで前後左右に移動してください。",
            completionCondition =
                CompletionCondition.MoveFourDirections
        },
        new TutorialStage
        {
            title = "次の練習",
            description = "",
            completionCondition =
                CompletionCondition.Manual
        }
    };

    // ==========================================
    // Input Settings
    // ==========================================

    [Header("Keyboard")]
    [SerializeField]
    private Key continueKey = Key.Enter;

    [SerializeField]
    private Key skipKey = Key.Tab;

    [Header("Movement Check")]
    [SerializeField, Range(0.1f, 1f)]
    private float inputThreshold = 0.5f;

    [SerializeField, Min(0.05f)]
    private float requiredHoldSeconds = 0.2f;

    [Header("Events")]
    [SerializeField]
    private UnityEvent onTutorialFinished =
        new UnityEvent();

    // ==========================================
    // Runtime
    // ==========================================

    private Player_Movement movement;
    private InputActionMap playerActionMap;

    private readonly List<InputAction> originallyEnabledActions =
        new List<InputAction>();

    private TutorialPhase currentPhase =
        TutorialPhase.WaitingForPlayer;

    private bool initialized;
    private bool actionSnapshotTaken;
    private bool pausedByTutorial;
    private bool uiWarningShown;

    private float nextSearchTime;
    private int introductionPageIndex;
    private int currentStageIndex = -1;

    // ==========================================
    // Position Lock
    // ==========================================

    private Vector3 heldPosition;
    private bool hasHeldPosition;
    private bool holdPositionActive;

    // ==========================================
    // Direction Progress
    // ==========================================

    private readonly bool[] completedDirections =
        new bool[4];

    private readonly float[] heldDirectionTimes =
        new float[4];

    // ==========================================
    // Unity Events
    // ==========================================

    private void Awake()
    {
        // Stop the player as early as possible.
        FindPlayerAndFreeze();
    }

    private void Start()
    {
        TryInitialize();
    }

    private void Update()
    {
        if (!initialized)
        {
            if (Time.unscaledTime >= nextSearchTime)
            {
                nextSearchTime =
                    Time.unscaledTime + 0.5f;

                TryInitialize();
            }

            return;
        }

        if (currentPhase == TutorialPhase.Introduction)
        {
            if (WasPressed(continueKey))
            {
                NextIntroductionPage();
            }

            return;
        }

        if (currentPhase != TutorialPhase.PlayingStage)
        {
            return;
        }

        if (WasPressed(skipKey))
        {
            SkipCurrentStage();
            return;
        }

        TutorialStage stage = GetCurrentStage();

        if (stage == null)
            return;

        switch (stage.completionCondition)
        {
            case CompletionCondition.MoveFourDirections:

                if (player.CurrentControllerMode ==
                    ControllerMode.Manual)
                {
                    UpdateFourDirections();
                }

                break;

            case CompletionCondition.Manual:

                // Wait for an external completion event.
                break;
        }
    }

    private void LateUpdate()
    {
        // Keep the player frozen even if UI initialization
        // has not finished yet.
        if (!holdPositionActive)
            return;

        if (player == null)
        {
            FindPlayerAndFreeze();

            if (player == null)
                return;
        }

        // Prevent the player state machine from moving.
        if (player.CurrentControllerMode !=
            ControllerMode.Cutscene)
        {
            player.PausePlay();
        }

        if (movement != null)
        {
            movement.CancelBoost();
            movement.SetVelocity(Vector3.zero);
        }

        // Prevent movement by other scripts.
        if (hasHeldPosition)
        {
            player.transform.position = heldPosition;
            Physics.SyncTransforms();
        }
    }

    private void OnDisable()
    {
        RestorePlayerActions();

        holdPositionActive = false;

        if (player != null && pausedByTutorial)
        {
            player.StartPlay();
        }

        pausedByTutorial = false;
    }

    // ==========================================
    // Initialization
    // ==========================================

    private void FindPlayerAndFreeze()
    {
        if (player == null)
        {
            player =
                FindFirstObjectByType
                <Player_CharacterController>();
        }

        if (player == null)
            return;

        if (movement == null)
        {
            movement = player.Movement;
        }

        if (playerInput == null)
        {
            playerInput =
                player.GetComponent<PlayerInput>();

            if (playerInput == null)
            {
                playerInput =
                    player.GetComponentInChildren
                    <PlayerInput>(true);
            }
        }

        if (!hasHeldPosition)
        {
            heldPosition = player.transform.position;

            hasHeldPosition = true;
            holdPositionActive = true;

            PausePlayer();

            if (movement != null)
            {
                movement.CancelBoost();
                movement.SetVelocity(Vector3.zero);
            }

            Debug.Log(
                "[Tutorial] Initial position captured: " +
                heldPosition,
                this
            );
        }
    }

    private void TryInitialize()
    {
        if (initialized)
            return;

        FindPlayerAndFreeze();

        if (player == null || movement == null)
            return;

        if (playerInput == null ||
            playerInput.actions == null)
        {
            return;
        }

        if (tutorialPanel == null ||
            titleText == null ||
            descriptionText == null)
        {
            if (!uiWarningShown)
            {
                Debug.LogWarning(
                    "[Tutorial] UI references are missing. " +
                    "The player remains frozen.",
                    this
                );

                uiWarningShown = true;
            }

            return;
        }

        playerActionMap =
            playerInput.actions.FindActionMap(
                "PalyerCharacterControll",
                false
            );

        if (playerActionMap == null)
        {
            if (!uiWarningShown)
            {
                Debug.LogWarning(
                    "[Tutorial] Player ActionMap not found.",
                    this
                );

                uiWarningShown = true;
            }

            return;
        }

        SnapshotPlayerActions();

        initialized = true;

        BeginIntroduction();
    }

    // ==========================================
    // Player Control
    // ==========================================

    private void PausePlayer()
    {
        if (player == null)
            return;

        player.PausePlay();
        pausedByTutorial = true;
    }

    private void FreezePlayerAtCurrentPosition()
    {
        if (player == null)
            return;

        heldPosition = player.transform.position;

        hasHeldPosition = true;
        holdPositionActive = true;

        PausePlayer();

        if (movement != null)
        {
            movement.CancelBoost();
            movement.SetVelocity(Vector3.zero);
        }
    }

    private void ResumePlayer()
    {
        if (player == null)
            return;

        // Release the position lock.
        holdPositionActive = false;

        if (player.StateMachine != null &&
            player.StateMachine.StateFreeFall != null)
        {
            player.StateMachine.ChangeState(
                player.StateMachine.StateFreeFall
            );
        }

        player.SetInputLocked(false);
        player.StartPlay();

        pausedByTutorial = false;
    }

    // ==========================================
    // Action Control
    // ==========================================

    private void SnapshotPlayerActions()
    {
        if (actionSnapshotTaken ||
            playerActionMap == null)
        {
            return;
        }

        originallyEnabledActions.Clear();

        foreach (InputAction action in
                 playerActionMap.actions)
        {
            if (action.enabled)
            {
                originallyEnabledActions.Add(action);
            }
        }

        actionSnapshotTaken = true;
    }

    private void SetMovementOnly(bool allowMove)
    {
        if (playerActionMap == null)
            return;

        foreach (InputAction action in
                 playerActionMap.actions)
        {
            if (allowMove && action.name == "Move")
            {
                action.Enable();
            }
            else
            {
                action.Disable();
            }
        }
    }

    private void RestorePlayerActions()
    {
        if (!actionSnapshotTaken ||
            playerActionMap == null)
        {
            return;
        }

        foreach (InputAction action in
                 playerActionMap.actions)
        {
            if (originallyEnabledActions.Contains(action))
            {
                action.Enable();
            }
            else
            {
                action.Disable();
            }
        }

        originallyEnabledActions.Clear();
        actionSnapshotTaken = false;
    }

    // ==========================================
    // Introduction
    // ==========================================

    private void BeginIntroduction()
    {
        currentPhase = TutorialPhase.Introduction;

        introductionPageIndex = 0;

        FreezePlayerAtCurrentPosition();
        SetMovementOnly(false);

        tutorialPanel.SetActive(true);

        RefreshUI();

        Debug.Log(
            "[Tutorial] Introduction started. " +
            "Player position locked.",
            this
        );
    }

    public void NextIntroductionPage()
    {
        if (currentPhase != TutorialPhase.Introduction)
            return;

        int count = introductionPages == null
            ? 0
            : introductionPages.Length;

        if (introductionPageIndex + 1 < count)
        {
            introductionPageIndex++;
            RefreshUI();
        }
        else
        {
            BeginStage(0);
        }
    }

    // ==========================================
    // Stage Control
    // ==========================================

    private TutorialStage GetCurrentStage()
    {
        if (stages == null ||
            currentStageIndex < 0 ||
            currentStageIndex >= stages.Length)
        {
            return null;
        }

        return stages[currentStageIndex];
    }

    private void BeginStage(int index)
    {
        if (stages == null || index >= stages.Length)
        {
            FinishTutorial();
            return;
        }

        currentStageIndex = index;
        currentPhase = TutorialPhase.PlayingStage;

        ResetMovementProgress();

        TutorialStage stage = GetCurrentStage();

        if (stage == null)
        {
            AdvanceStage();
            return;
        }

        switch (stage.completionCondition)
        {
            case CompletionCondition.MoveFourDirections:

                StartMovementStage();
                break;

            case CompletionCondition.Manual:

                StartManualStage();
                break;
        }

        RefreshUI();
    }

    private void StartMovementStage()
    {
        movement.CancelBoost();
        movement.SetVelocity(Vector3.zero);

        // Allow only the Move action.
        SetMovementOnly(true);

        // Release the player into normal free fall.
        ResumePlayer();

        Debug.Log(
            "[Tutorial] Movement stage started. " +
            "Player released.",
            this
        );
    }

    private void StartManualStage()
    {
        SetMovementOnly(false);

        FreezePlayerAtCurrentPosition();

        Debug.Log(
            "[Tutorial] Manual stage started. " +
            "Player frozen.",
            this
        );
    }

    // ==========================================
    // Movement Progress
    // ==========================================

    private void ResetMovementProgress()
    {
        Array.Clear(
            completedDirections,
            0,
            completedDirections.Length
        );

        Array.Clear(
            heldDirectionTimes,
            0,
            heldDirectionTimes.Length
        );
    }

    private void UpdateFourDirections()
    {
        if (player.InputHandler == null)
            return;

        Vector2 input = player.InputHandler.MoveInput;

        bool changed = false;

        changed |= UpdateDirection(
            0,
            input.y > inputThreshold
        );

        changed |= UpdateDirection(
            1,
            input.x < -inputThreshold
        );

        changed |= UpdateDirection(
            2,
            input.y < -inputThreshold
        );

        changed |= UpdateDirection(
            3,
            input.x > inputThreshold
        );

        if (changed)
        {
            RefreshUI();
        }

        if (AreAllDirectionsCompleted())
        {
            CompleteCurrentStage();
        }
    }

    private bool UpdateDirection(
        int index,
        bool pressed)
    {
        if (completedDirections[index])
            return false;

        if (pressed)
        {
            heldDirectionTimes[index] += Time.deltaTime;
        }
        else
        {
            heldDirectionTimes[index] = 0f;
        }

        if (heldDirectionTimes[index] <
            requiredHoldSeconds)
        {
            return false;
        }

        completedDirections[index] = true;

        Debug.Log(
            "[Tutorial] Direction completed: " + index,
            this
        );

        return true;
    }

    private bool AreAllDirectionsCompleted()
    {
        foreach (bool completed in completedDirections)
        {
            if (!completed)
                return false;
        }

        return true;
    }

    // ==========================================
    // Completion
    // ==========================================

    public void CompleteCurrentStage()
    {
        if (currentPhase != TutorialPhase.PlayingStage)
            return;

        AdvanceStage();
    }

    public void SkipCurrentStage()
    {
        if (currentPhase != TutorialPhase.PlayingStage)
            return;

        Debug.Log(
            "[Tutorial] Stage skipped: " +
            currentStageIndex,
            this
        );

        AdvanceStage();
    }

    private void AdvanceStage()
    {
        BeginStage(currentStageIndex + 1);
    }

    private void FinishTutorial()
    {
        currentPhase = TutorialPhase.Finished;

        holdPositionActive = false;

        RestorePlayerActions();
        ResumePlayer();

        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }

        onTutorialFinished.Invoke();

        Debug.Log(
            "[Tutorial] Tutorial finished.",
            this
        );
    }

    // ==========================================
    // UI
    // ==========================================

    private void RefreshUI()
    {
        if (currentPhase == TutorialPhase.Introduction)
        {
            RefreshIntroductionUI();
        }
        else if (currentPhase == TutorialPhase.PlayingStage)
        {
            RefreshStageUI();
        }
    }

    private void RefreshIntroductionUI()
    {
        titleText.text = introductionTitle;

        int count = introductionPages == null
            ? 0
            : introductionPages.Length;

        if (count > 0 &&
            introductionPageIndex < count &&
            introductionPages[introductionPageIndex] != null)
        {
            descriptionText.text =
                introductionPages[introductionPageIndex].text
                ?? "";
        }
        else
        {
            descriptionText.text = "";
        }

        if (progressText != null)
        {
            progressText.text = count > 0
                ? $"{introductionPageIndex + 1} / {count}"
                : "";
        }

        if (hintText != null)
        {
            hintText.text =
                $"{continueKey}：次へ";
        }
    }

    private void RefreshStageUI()
    {
        TutorialStage stage = GetCurrentStage();

        if (stage == null)
            return;

        titleText.text = stage.title ?? "";
        descriptionText.text = stage.description ?? "";

        if (progressText != null)
        {
            if (stage.completionCondition ==
                CompletionCondition.MoveFourDirections)
            {
                progressText.text =
                    $"W：{GetDirectionStatus(0)}    " +
                    $"A：{GetDirectionStatus(1)}\n" +
                    $"S：{GetDirectionStatus(2)}    " +
                    $"D：{GetDirectionStatus(3)}";
            }
            else
            {
                progressText.text = "";
            }
        }

        if (hintText != null)
        {
            hintText.text =
                $"{skipKey}：スキップ";
        }
    }

    private string GetDirectionStatus(int index)
    {
        return completedDirections[index]
            ? "<color=#70E5B3>完了</color>"
            : "未完了";
    }

    // ==========================================
    // Keyboard
    // ==========================================

    private bool WasPressed(Key key)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return false;

        return keyboard[key].wasPressedThisFrame;
    }
}
