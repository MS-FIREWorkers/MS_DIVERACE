
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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
        Waiting,
        Introduction,
        StageBriefing,
        PlayingStage,
        TransitionDrop,
        TransitionRise,
        FinalBriefing,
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
        public string title;

        [TextArea(3, 12)]
        public string description;

        public CompletionCondition completionCondition;
    }

    // ==========================================
    // References
    // ==========================================

    [Header("Player")]
    [SerializeField]
    private Player_CharacterController player;

    [SerializeField]
    private PlayerInput playerInput;

    [SerializeField]
    private BoxCollider playerBodyCollider;

    [Header("Arena")]
    [SerializeField]
    private BoxCollider floorCollider;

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

    [SerializeField]
    private TMP_FontAsset japaneseFont;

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
            description =
                "次の練習を開始します。\n" +
                "Enterキーを押してください。",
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

    // ==========================================
    // Transition Settings
    // ==========================================

    [Header("Stage Transition")]
    [SerializeField, Min(1f)]
    private float transitionDropSpeed = 240f;

    [SerializeField, Min(0.1f)]
    private float transitionRiseDuration = 1.5f;

    [SerializeField, Min(0.01f)]
    private float groundClearance = 0.08f;

    [SerializeField]
    private bool returnToOriginalXZ = true;

    [Header("Events")]
    [SerializeField]
    private UnityEvent onTutorialFinished =
        new UnityEvent();

    // ==========================================
    // Runtime References
    // ==========================================

    private Player_Movement movement;
    private InputActionMap playerActionMap;
    private InputAction moveAction;

    private readonly Dictionary<InputAction, bool>
        originalActionStates =
            new Dictionary<InputAction, bool>();

    private GameObject generatedCanvas;

    // ==========================================
    // Runtime State
    // ==========================================

    private TutorialPhase phase = TutorialPhase.Waiting;

    private bool initialized;
    private bool positionLocked;
    private bool pausedByTutorial;
    private bool hasOriginalPosition;

    private Vector3 originalPosition;
    private Vector3 lockedPosition;

    private int pageIndex;
    private int stageIndex = -1;

    private float nextSearchTime;

    // ==========================================
    // Transition State
    // ==========================================

    private Vector3 riseStart;
    private Vector3 riseTarget;
    private float riseElapsed;

    // ==========================================
    // Direction Progress
    // ==========================================

    private readonly bool[] directionsDone = new bool[4];
    private readonly float[] directionTimers = new float[4];

    // ==========================================
    // Unity Events
    // ==========================================

    private void Awake()
    {
        FindReferences();

        if (player != null)
        {
            FreezePlayer();
        }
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
                nextSearchTime = Time.unscaledTime + 0.5f;
                TryInitialize();
            }

            return;
        }

        if (phase == TutorialPhase.Introduction)
        {
            if (WasPressed(continueKey))
            {
                NextIntroductionPage();
            }

            return;
        }

        if (phase == TutorialPhase.StageBriefing)
        {
            if (WasPressed(continueKey))
            {
                BeginStage(stageIndex);
            }

            return;
        }

        if (phase == TutorialPhase.FinalBriefing)
        {
            if (WasPressed(continueKey))
            {
                FinishTutorial();
            }

            return;
        }

        if (phase != TutorialPhase.PlayingStage)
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

        if (stage.completionCondition ==
            CompletionCondition.MoveFourDirections &&
            player.CurrentControllerMode == ControllerMode.Manual)
        {
            UpdateMovementProgress();
        }
    }

    private void LateUpdate()
    {
        if (!initialized || player == null)
            return;

        switch (phase)
        {
            case TutorialPhase.Introduction:
            case TutorialPhase.StageBriefing:
            case TutorialPhase.FinalBriefing:

                MaintainFrozenPlayer();
                break;

            case TutorialPhase.TransitionDrop:

                UpdateTransitionDrop();
                break;

            case TutorialPhase.TransitionRise:

                UpdateTransitionRise();
                break;
        }
    }

    private void OnDisable()
    {
        positionLocked = false;

        RestorePlayerActions();

        if (pausedByTutorial && player != null)
        {
            if (movement != null)
            {
                movement.SetVelocity(Vector3.zero);
            }

            player.StartPlay();
        }

        pausedByTutorial = false;
    }

    private void OnDestroy()
    {
        if (generatedCanvas != null)
        {
            Destroy(generatedCanvas);
        }
    }

    // ==========================================
    // Initialization
    // ==========================================

    private void TryInitialize()
    {
        if (initialized)
            return;

        FindReferences();

        if (player == null || movement == null)
            return;

        RepairLegacyStages();
        EnsureUI();
        FindInputActions();

        initialized = true;

        BeginIntroduction();

        Debug.Log("[Tutorial] Initialized.", this);
    }

    private void FindReferences()
    {
        if (player == null)
        {
            player =
                FindFirstObjectByType
                <Player_CharacterController>();
        }

        if (player != null)
        {
            movement = player.Movement;

            if (!hasOriginalPosition)
            {
                originalPosition = player.transform.position;
                hasOriginalPosition = true;
            }

            if (playerInput == null)
            {
                playerInput = player.GetComponent<PlayerInput>();

                if (playerInput == null)
                {
                    playerInput =
                        player.GetComponentInChildren
                        <PlayerInput>(true);
                }
            }

            if (playerBodyCollider == null)
            {
                foreach (BoxCollider col in
                         player.GetComponentsInChildren
                         <BoxCollider>(true))
                {
                    if (col.name == "Collider_Body")
                    {
                        playerBodyCollider = col;
                        break;
                    }
                }
            }
        }

        if (floorCollider == null)
        {
            TutorialBounceFloor floorScript =
                FindFirstObjectByType<TutorialBounceFloor>();

            if (floorScript != null)
            {
                floorCollider =
                    floorScript.GetComponent<BoxCollider>();
            }
        }

        if (floorCollider == null)
        {
            GameObject floorObject = GameObject.Find("Floor");

            if (floorObject == null)
            {
                floorObject = GameObject.Find("BounceFloor");
            }

            if (floorObject != null)
            {
                floorCollider =
                    floorObject.GetComponent<BoxCollider>();
            }
        }
    }

    private void RepairLegacyStages()
    {
        bool reset =
            stages == null ||
            stages.Length == 0 ||
            stages[0] == null;

        if (!reset)
        {
            reset =
                string.IsNullOrWhiteSpace(stages[0].title) &&
                stages[0].completionCondition ==
                CompletionCondition.Manual;
        }

        if (!reset)
            return;

        stages = new TutorialStage[]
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
                description =
                    "次の練習を開始します。\n" +
                    "Enterキーを押してください。",
                completionCondition =
                    CompletionCondition.Manual
            }
        };

        Debug.LogWarning(
            "[Tutorial] Legacy stage data repaired.",
            this
        );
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

    private void FreezePlayer()
    {
        if (player == null)
            return;

        lockedPosition = player.transform.position;
        positionLocked = true;

        PausePlayer();

        if (movement != null)
        {
            movement.CancelBoost();
            movement.SetVelocity(Vector3.zero);
        }
    }

    private void MaintainFrozenPlayer()
    {
        if (!positionLocked)
            return;

        PausePlayer();

        movement.CancelBoost();
        movement.SetVelocity(Vector3.zero);

        player.transform.position = lockedPosition;

        Physics.SyncTransforms();
    }

    private void ResumePlayer()
    {
        positionLocked = false;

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
    // Input Actions
    // ==========================================

    private bool FindInputActions()
    {
        if (playerInput == null || playerInput.actions == null)
        {
            Debug.LogError(
                "[Tutorial] PlayerInput not found.",
                this
            );

            return false;
        }

        moveAction =
            playerInput.actions.FindAction("Move", false);

        if (moveAction == null)
        {
            Debug.LogError(
                "[Tutorial] Move action not found.",
                this
            );

            return false;
        }

        playerActionMap = moveAction.actionMap;

        if (originalActionStates.Count == 0)
        {
            foreach (InputAction action in playerActionMap.actions)
            {
                originalActionStates[action] = action.enabled;
            }
        }

        return true;
    }

    private void SetMovementOnly(bool allowMovement)
    {
        if (playerActionMap == null)
            return;

        foreach (InputAction action in playerActionMap.actions)
        {
            bool allowed =
                allowMovement && action.name == "Move";

            if (allowed)
                action.Enable();
            else
                action.Disable();
        }
    }

    private void RestorePlayerActions()
    {
        foreach (var pair in originalActionStates)
        {
            if (pair.Value)
                pair.Key.Enable();
            else
                pair.Key.Disable();
        }
    }

    // ==========================================
    // Introduction
    // ==========================================

    private void BeginIntroduction()
    {
        phase = TutorialPhase.Introduction;
        pageIndex = 0;

        FreezePlayer();
        SetMovementOnly(false);

        tutorialPanel.SetActive(true);

        RefreshUI();

        Debug.Log("[Tutorial] Introduction started.", this);
    }

    public void NextIntroductionPage()
    {
        if (phase != TutorialPhase.Introduction)
            return;

        int count = introductionPages == null
            ? 0
            : introductionPages.Length;

        if (pageIndex + 1 < count)
        {
            pageIndex++;
            RefreshUI();
        }
        else
        {
            BeginStage(0);
        }
    }

    // ==========================================
    // Stage Management
    // ==========================================

    private TutorialStage GetCurrentStage()
    {
        if (stages == null ||
            stageIndex < 0 ||
            stageIndex >= stages.Length)
        {
            return null;
        }

        return stages[stageIndex];
    }

    private void BeginStage(int index)
    {
        if (stages == null || index >= stages.Length)
        {
            BeginFinalBriefing();
            return;
        }

        stageIndex = index;
        phase = TutorialPhase.PlayingStage;

        Array.Clear(directionsDone, 0, directionsDone.Length);
        Array.Clear(directionTimers, 0, directionTimers.Length);

        TutorialStage stage = GetCurrentStage();

        if (stage == null)
        {
            CompleteCurrentStage();
            return;
        }

        switch (stage.completionCondition)
        {
            case CompletionCondition.MoveFourDirections:

                if (moveAction == null && !FindInputActions())
                {
                    FreezePlayer();

                    Debug.LogError(
                        "[Tutorial] Move action unavailable.",
                        this
                    );

                    break;
                }

                movement.CancelBoost();
                movement.SetVelocity(Vector3.zero);

                SetMovementOnly(true);
                ResumePlayer();

                break;

            case CompletionCondition.Manual:

                SetMovementOnly(false);
                FreezePlayer();

                break;
        }

        RefreshUI();

        Debug.Log(
            "[Tutorial] Stage started: " + stageIndex,
            this
        );
    }

    private void BeginStageBriefing(int index)
    {
        if (stages == null || index >= stages.Length)
        {
            BeginFinalBriefing();
            return;
        }

        stageIndex = index;
        phase = TutorialPhase.StageBriefing;

        SetMovementOnly(false);
        FreezePlayer();

        RefreshUI();

        Debug.Log(
            "[Tutorial] Stage briefing: " + index,
            this
        );
    }

    // ==========================================
    // Movement Completion
    // ==========================================

    private void UpdateMovementProgress()
    {
        if (moveAction == null || !moveAction.enabled)
            return;

        Vector2 input = moveAction.ReadValue<Vector2>();

        bool changed = false;

        changed |= CheckDirection(
            0, input.y > inputThreshold
        );

        changed |= CheckDirection(
            1, input.x < -inputThreshold
        );

        changed |= CheckDirection(
            2, input.y < -inputThreshold
        );

        changed |= CheckDirection(
            3, input.x > inputThreshold
        );

        if (changed)
        {
            RefreshUI();
        }

        foreach (bool done in directionsDone)
        {
            if (!done)
                return;
        }

        CompleteCurrentStage();
    }

    private bool CheckDirection(int index, bool pressed)
    {
        if (directionsDone[index])
            return false;

        if (pressed)
        {
            directionTimers[index] += Time.deltaTime;
        }
        else
        {
            directionTimers[index] = 0f;
        }

        if (directionTimers[index] < requiredHoldSeconds)
            return false;

        directionsDone[index] = true;

        Debug.Log(
            "[Tutorial] Direction completed: " + index,
            this
        );

        return true;
    }

    // ==========================================
    // Stage Completion
    // ==========================================

    public void CompleteCurrentStage()
    {
        if (phase != TutorialPhase.PlayingStage)
            return;

        BeginStageTransition();
    }

    public void SkipCurrentStage()
    {
        if (phase != TutorialPhase.PlayingStage)
            return;

        Debug.Log(
            "[Tutorial] Stage skipped: " + stageIndex,
            this
        );

        BeginStageTransition();
    }

    // ==========================================
    // Transition: Fast Drop
    // ==========================================

    private void BeginStageTransition()
    {
        if (floorCollider == null)
        {
            FindReferences();
        }

        if (floorCollider == null || !floorCollider.enabled)
        {
            Debug.LogError(
                "[Tutorial] Floor Collider not found.",
                this
            );

            return;
        }

        phase = TutorialPhase.TransitionDrop;
        positionLocked = false;

        SetMovementOnly(false);
        PausePlayer();

        movement.CancelBoost();
        movement.SetVelocity(Vector3.zero);

        RefreshUI();

        Debug.Log(
            "[Tutorial] Fast drop started.",
            this
        );
    }

    private void UpdateTransitionDrop()
    {
        if (Time.deltaTime <= 0f)
            return;

        PausePlayer();
        movement.CancelBoost();

        Vector3 oldPosition = player.transform.position;

        Vector3 newPosition = oldPosition;

        newPosition.y -=
            transitionDropSpeed * Time.deltaTime;

        player.transform.position = newPosition;

        Vector3 velocity =
            (newPosition - oldPosition) / Time.deltaTime;

        movement.SetVelocity(velocity);

        Physics.SyncTransforms();

        float floorTop = floorCollider.bounds.max.y;

        float playerBottom =
            playerBodyCollider != null
            ? playerBodyCollider.bounds.min.y
            : player.transform.position.y;

        if (playerBottom <= floorTop)
        {
            BeginTransitionRise(floorTop, playerBottom);
        }
    }

    // ==========================================
    // Transition: Rise
    // ==========================================

    private void BeginTransitionRise(
        float floorTop,
        float playerBottom)
    {
        Vector3 position = player.transform.position;

        position.y +=
            floorTop + groundClearance - playerBottom;

        player.transform.position = position;

        riseStart = position;
        riseTarget = originalPosition;

        if (!returnToOriginalXZ)
        {
            riseTarget.x = riseStart.x;
            riseTarget.z = riseStart.z;
        }

        riseElapsed = 0f;

        movement.CancelBoost();
        movement.SetVelocity(Vector3.zero);

        phase = TutorialPhase.TransitionRise;

        Physics.SyncTransforms();

        Debug.Log(
            "[Tutorial] Floor reached. Rising to start.",
            this
        );
    }

    private void UpdateTransitionRise()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        PausePlayer();
        movement.CancelBoost();

        riseElapsed += dt;

        float t = Mathf.Clamp01(
            riseElapsed /
            Mathf.Max(0.1f, transitionRiseDuration)
        );

        // Fast takeoff with a smooth slowdown near the top.
        float easedT =
            Mathf.Sin(t * Mathf.PI * 0.5f);

        Vector3 oldPosition = player.transform.position;

        Vector3 newPosition = Vector3.Lerp(
            riseStart,
            riseTarget,
            easedT
        );

        player.transform.position = newPosition;

        movement.SetVelocity(
            (newPosition - oldPosition) / dt
        );

        Physics.SyncTransforms();

        if (t >= 1f)
        {
            FinishStageTransition();
        }
    }

    private void FinishStageTransition()
    {
        player.transform.position = riseTarget;

        movement.CancelBoost();
        movement.SetVelocity(Vector3.zero);

        Physics.SyncTransforms();

        Debug.Log(
            "[Tutorial] Returned to original position.",
            this
        );

        BeginStageBriefing(stageIndex + 1);
    }

    // ==========================================
    // Final Briefing
    // ==========================================

    private void BeginFinalBriefing()
    {
        phase = TutorialPhase.FinalBriefing;

        SetMovementOnly(false);
        FreezePlayer();

        RefreshUI();
    }

    private void FinishTutorial()
    {
        phase = TutorialPhase.Finished;
        positionLocked = false;

        RestorePlayerActions();
        ResumePlayer();

        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }

        onTutorialFinished.Invoke();

        Debug.Log("[Tutorial] Tutorial finished.", this);
    }

    // ==========================================
    // UI Initialization
    // ==========================================

    private void EnsureUI()
    {
        if (tutorialPanel == null)
        {
            tutorialPanel = GameObject.Find("TutorialPanel");
        }

        if (tutorialPanel != null)
        {
            foreach (TMP_Text text in
                     tutorialPanel.GetComponentsInChildren
                     <TMP_Text>(true))
            {
                if (text.name == "TitleText" && titleText == null)
                    titleText = text;

                if (text.name == "DescriptionText" &&
                    descriptionText == null)
                    descriptionText = text;

                if (text.name == "ProgressText" &&
                    progressText == null)
                    progressText = text;

                if (text.name == "HintText" && hintText == null)
                    hintText = text;
            }
        }

        if (tutorialPanel == null ||
            titleText == null ||
            descriptionText == null ||
            progressText == null ||
            hintText == null)
        {
            CreateDefaultUI();
        }

        ApplyFont();
    }

    private void CreateDefaultUI()
    {
        generatedCanvas = new GameObject(
            "Tutorial_AutoCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        Canvas canvas = generatedCanvas.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler =
            generatedCanvas.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        GameObject panelObject = new GameObject(
            "TutorialPanel_Auto",
            typeof(RectTransform),
            typeof(Image)
        );

        panelObject.transform.SetParent(
            generatedCanvas.transform,
            false
        );

        RectTransform panel =
            panelObject.GetComponent<RectTransform>();

        panel.anchorMin = new Vector2(0.5f, 1f);
        panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);

        panel.anchoredPosition = new Vector2(0f, -30f);
        panel.sizeDelta = new Vector2(1100f, 290f);

        Image background = panelObject.GetComponent<Image>();

        background.color =
            new Color(0.03f, 0.08f, 0.14f, 0.92f);

        background.raycastTarget = false;

        tutorialPanel = panelObject;

        titleText = CreateText(
            panel, "TitleText", -20f, 45f, 33f
        );

        descriptionText = CreateText(
            panel, "DescriptionText", -82f, 105f, 26f
        );

        progressText = CreateText(
            panel, "ProgressText", -193f, 42f, 23f
        );

        hintText = CreateText(
            panel, "HintText", -247f, 28f, 19f
        );

        Debug.Log(
            "[Tutorial] Automatic UI created.",
            this
        );
    }

    private TMP_Text CreateText(
        RectTransform parent,
        string objectName,
        float y,
        float height,
        float fontSize)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(1020f, height);

        TextMeshProUGUI text =
            obj.GetComponent<TextMeshProUGUI>();

        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        if (japaneseFont != null)
        {
            text.font = japaneseFont;
        }

        return text;
    }

    private void ApplyFont()
    {
        if (japaneseFont == null)
        {
            Debug.LogWarning(
                "[Tutorial] Japanese TMP font is not assigned.",
                this
            );

            return;
        }

        titleText.font = japaneseFont;
        descriptionText.font = japaneseFont;
        progressText.font = japaneseFont;
        hintText.font = japaneseFont;
    }

    // ==========================================
    // UI Refresh
    // ==========================================

    private void RefreshUI()
    {
        if (titleText == null || descriptionText == null)
            return;

        if (phase == TutorialPhase.Introduction)
        {
            titleText.text = introductionTitle;

            int count = introductionPages == null
                ? 0
                : introductionPages.Length;

            descriptionText.text =
                count > 0 &&
                pageIndex < count &&
                introductionPages[pageIndex] != null
                ? introductionPages[pageIndex].text ?? ""
                : "";

            if (progressText != null)
            {
                progressText.text =
                    count > 0
                    ? $"PAGE {pageIndex + 1} / {count}"
                    : "";
            }

            if (hintText != null)
                hintText.text = "ENTER : NEXT";

            return;
        }

        if (phase == TutorialPhase.TransitionDrop ||
            phase == TutorialPhase.TransitionRise)
        {
            titleText.text = "TUTORIAL";
            descriptionText.text =
                "次の練習の準備をしています。";

            if (progressText != null)
                progressText.text = "";

            if (hintText != null)
                hintText.text = "";

            return;
        }

        if (phase == TutorialPhase.FinalBriefing)
        {
            titleText.text = "チュートリアル完了";
            descriptionText.text =
                "すべての練習が終了しました。";

            if (progressText != null)
                progressText.text = "";

            if (hintText != null)
                hintText.text = "ENTER : FINISH";

            return;
        }

        TutorialStage stage = GetCurrentStage();

        if (stage == null)
            return;

        titleText.text = stage.title ?? "";
        descriptionText.text = stage.description ?? "";

        if (progressText != null)
        {
            if (phase == TutorialPhase.PlayingStage &&
                stage.completionCondition ==
                CompletionCondition.MoveFourDirections)
            {
                progressText.text =
                    $"W: {DirectionStatus(0)}   " +
                    $"A: {DirectionStatus(1)}   " +
                    $"S: {DirectionStatus(2)}   " +
                    $"D: {DirectionStatus(3)}";
            }
            else
            {
                progressText.text = "";
            }
        }

        if (hintText != null)
        {
            hintText.text =
                phase == TutorialPhase.StageBriefing
                ? "ENTER : START"
                : "TAB : SKIP";
        }
    }

    private string DirectionStatus(int index)
    {
        return directionsDone[index]
            ? "<color=#70E5B3>OK</color>"
            : "--";
    }

    // ==========================================
    // Keyboard
    // ==========================================

    private bool WasPressed(Key key)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return false;

        if (keyboard[key].wasPressedThisFrame)
            return true;

        if (key == Key.Enter &&
            keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }
}
