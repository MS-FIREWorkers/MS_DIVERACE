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
    // ==========================================
    // Tutorial Phase
    // ==========================================

    private enum TutorialPhase
    {
        Waiting,
        Introduction,
        StageBriefing,
        PlayingStage,
        StageComplete,
        TransitionDrop,
        TransitionRise,
        FinalBriefing,
        Finished
    }

    // ==========================================
    // Introduction Page
    // ==========================================

    [Serializable]
    public class IntroductionPage
    {
        [TextArea(3, 10)]
        public string text;
    }

    // ==========================================
    // Player References
    // ==========================================

    [Header("Player References")]

    [SerializeField]
    private Player_CharacterController player;

    [SerializeField]
    private PlayerInput playerInput;

    [SerializeField]
    private BoxCollider playerBodyCollider;

    [SerializeField]
    private BoxCollider floorCollider;

    // ==========================================
    // Tutorial Stages
    // ==========================================

    [Header("Tutorial Stages")]

    [SerializeField]
    private TutorialStageBase[] stages;

    // ==========================================
    // Tutorial UI
    // ==========================================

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
    // Introduction Settings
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
                "各ステップの目標を達成すると、\n" +
                "次のステップに進みます。"
        }
    };

    // ==========================================
    // Keyboard Settings
    // ==========================================

    [Header("Keyboard")]

    [SerializeField]
    private Key continueKey = Key.Enter;

    [SerializeField]
    private Key skipKey = Key.Tab;

    // ==========================================
    // Transition Settings
    // ==========================================

    [Header("Stage Transition")]

    [SerializeField, Min(0f)]
    private float completeDisplayTime = 0.8f;

    [SerializeField, Min(1f)]
    private float transitionDropSpeed = 240f;

    [SerializeField, Min(0.1f)]
    private float transitionRiseDuration = 1.5f;

    [SerializeField, Min(0.01f)]
    private float groundClearance = 0.08f;

    [SerializeField]
    private bool returnToOriginalXZ = true;

    // ==========================================
    // Events
    // ==========================================

    [Header("Events")]

    [SerializeField]
    private UnityEvent onTutorialFinished =
        new UnityEvent();

    // ==========================================
    // Debug
    // ==========================================

    [Header("Debug")]

    [SerializeField]
    private bool showDebugLog = true;

    // ==========================================
    // Runtime References
    // ==========================================

    private Player_Movement movement;

    private InputActionMap playerActionMap;

    private readonly Dictionary<InputAction, bool>
        originalActionStates =
            new Dictionary<InputAction, bool>();

    private TutorialStageBase currentStage;

    private GameObject generatedCanvas;

    // ==========================================
    // Runtime State
    // ==========================================

    private TutorialPhase phase =
        TutorialPhase.Waiting;

    private bool initialized;
    private bool pausedByTutorial;
    private bool hasOriginalPosition;
    private bool positionLocked;
    private bool pendingSkip;
    private bool stageEntered;

    private int currentStageIndex = -1;
    private int introductionPageIndex;
    private int stagePageIndex;

    private float nextSearchTime;
    private float completeTimer;

    // ==========================================
    // Position
    // ==========================================

    private Vector3 originalPosition;
    private Vector3 lockedPosition;

    // ==========================================
    // Transition Runtime
    // ==========================================

    private Vector3 riseStart;
    private Vector3 riseTarget;

    private float riseElapsed;

    // ==========================================
    // Public Properties
    // ==========================================

    public int CurrentStageIndex =>
        currentStageIndex;

    public TutorialStageBase CurrentStage =>
        currentStage;

    public bool IsPlayingStage =>
        phase == TutorialPhase.PlayingStage;

    public bool IsTutorialFinished =>
        phase == TutorialPhase.Finished;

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
                nextSearchTime =
                    Time.unscaledTime + 0.5f;

                TryInitialize();
            }

            return;
        }

        if (phase == TutorialPhase.Finished)
            return;

        if (Time.timeScale <= 0f)
            return;

        switch (phase)
        {
            case TutorialPhase.Introduction:

                UpdateIntroduction();
                break;

            case TutorialPhase.StageBriefing:

                UpdateStageBriefing();
                break;

            case TutorialPhase.PlayingStage:

                UpdateStage();
                break;

            case TutorialPhase.StageComplete:

                UpdateStageComplete();
                break;

            case TutorialPhase.FinalBriefing:

                UpdateFinalBriefing();
                break;
        }
    }

    private void LateUpdate()
    {
        if (player == null ||
            movement == null)
        {
            return;
        }

        switch (phase)
        {
            case TutorialPhase.Waiting:
            case TutorialPhase.Introduction:
            case TutorialPhase.StageBriefing:
            case TutorialPhase.StageComplete:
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
        if (phase == TutorialPhase.Finished)
            return;

        phase = TutorialPhase.Waiting;

        CleanupCurrentStage();

        positionLocked = false;

        if (pausedByTutorial && player != null)
        {
            if (movement != null)
            {
                movement.CancelBoost();
                movement.SetVelocity(Vector3.zero);
            }

            player.SetInputLocked(false);
            player.StartPlay();
        }

        RestorePlayerActions();

        if (tutorialPanel != null &&
            tutorialPanel != gameObject)
        {
            tutorialPanel.SetActive(false);
        }

        originalActionStates.Clear();

        pausedByTutorial = false;
        initialized = false;
        pendingSkip = false;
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

        if (player == null ||
            movement == null)
        {
            return;
        }

        if (playerInput == null ||
            playerInput.actions == null)
        {
            return;
        }

        if (!ValidateStages())
        {
            enabled = false;
            return;
        }

        if (!InitializeInputActions())
        {
            enabled = false;
            return;
        }

        EnsureUI();

        initialized = true;

        BeginIntroduction();

        Log("Tutorial initialized.");
    }

    private bool ValidateStages()
    {
        if (stages == null || stages.Length == 0)
        {
            Debug.LogError(
                "[Tutorial] No stages assigned.",
                this
            );

            return false;
        }

        List<TutorialStageBase> validStages =
            new List<TutorialStageBase>();

        for (int i = 0; i < stages.Length; i++)
        {
            if (stages[i] == null)
            {
                Debug.LogWarning(
                    "[Tutorial] Empty stage skipped: " + i,
                    this
                );

                continue;
            }

            validStages.Add(stages[i]);
        }

        stages = validStages.ToArray();

        if (stages.Length == 0)
        {
            Debug.LogError(
                "[Tutorial] No valid stages found.",
                this
            );

            return false;
        }

        Log("Valid stages: " + stages.Length);

        return true;
    }

    // ==========================================
    // Find References
    // ==========================================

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
                originalPosition =
                    player.transform.position;

                hasOriginalPosition = true;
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

            if (playerBodyCollider == null)
            {
                BoxCollider[] colliders =
                    player.GetComponentsInChildren
                    <BoxCollider>(true);

                foreach (BoxCollider col in colliders)
                {
                    if (col.gameObject.name ==
                        "Collider_Body")
                    {
                        playerBodyCollider = col;
                        break;
                    }
                }
            }
        }

        if (floorCollider == null)
        {
            TutorialBounceFloor floor =
                FindFirstObjectByType
                <TutorialBounceFloor>();

            if (floor != null)
            {
                floorCollider =
                    floor.GetComponent<BoxCollider>();
            }
        }

        if (floorCollider == null)
        {
            GameObject floorObject =
                GameObject.Find("Floor");

            if (floorObject != null)
            {
                floorCollider =
                    floorObject.GetComponent<BoxCollider>();
            }
        }
    }

    // ==========================================
    // Player Control
    // ==========================================

    private void PausePlayer()
    {
        if (player == null)
            return;

        if (player.CurrentControllerMode !=
            ControllerMode.Cutscene)
        {
            player.PausePlay();
        }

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
        if (player == null)
            return;

        positionLocked = false;

        movement.CancelBoost();

        movement.SetVelocity(Vector3.zero);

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

    private void ForceNormalPose()
    {
        if (player == null ||
            player.Animation == null)
        {
            return;
        }

        player.Animation.SetPose(0f);

        player.Animation.RotateTo(0f);
    }

    // ==========================================
    // Input Action Management
    // ==========================================

    private bool InitializeInputActions()
    {
        playerActionMap =
            playerInput.actions.FindActionMap(
                "PalyerCharacterControll",
                false
            );

        if (playerActionMap == null)
        {
            Debug.LogError(
                "[Tutorial] Player Action Map not found.",
                this
            );

            return false;
        }

        originalActionStates.Clear();

        foreach (InputAction action in
                 playerActionMap.actions)
        {
            originalActionStates[action] =
                action.enabled;
        }

        return true;
    }

    private void DisablePlayerActions()
    {
        if (playerActionMap == null)
            return;

        foreach (InputAction action in
                 playerActionMap.actions)
        {
            action.Disable();
        }
    }

    private void ApplyStageActions()
    {
        if (playerActionMap == null ||
            currentStage == null)
        {
            return;
        }

        string[] allowedActions =
            currentStage.GetAllowedActions();

        foreach (InputAction action in
                 playerActionMap.actions)
        {
            bool allowed =
                allowedActions != null &&
                Array.IndexOf(
                    allowedActions,
                    action.name
                ) >= 0;

            if (allowed)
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
        foreach (var pair in originalActionStates)
        {
            if (pair.Value)
            {
                pair.Key.Enable();
            }
            else
            {
                pair.Key.Disable();
            }
        }
    }

    // ==========================================
    // Introduction
    // ==========================================

    private void BeginIntroduction()
    {
        phase = TutorialPhase.Introduction;

        introductionPageIndex = 0;

        FreezePlayer();

        DisablePlayerActions();

        tutorialPanel.SetActive(true);

        if (introductionPages == null ||
            introductionPages.Length == 0)
        {
            EnterStage(0);
            return;
        }

        RefreshUI();

        Log("Introduction started.");
    }

    private void UpdateIntroduction()
    {
        if (WasPressed(continueKey))
        {
            NextIntroductionPage();
        }
    }

    public void NextIntroductionPage()
    {
        if (phase != TutorialPhase.Introduction)
            return;

        introductionPageIndex++;

        if (introductionPageIndex >=
            introductionPages.Length)
        {
            EnterStage(0);
            return;
        }

        RefreshUI();
    }

    // ==========================================
    // Enter Stage
    // ==========================================

    private void EnterStage(int index)
    {
        if (index >= stages.Length)
        {
            BeginFinalBriefing();
            return;
        }

        currentStageIndex = index;

        currentStage = stages[index];

        stagePageIndex = 0;

        pendingSkip = false;

        phase = TutorialPhase.StageBriefing;

        FreezePlayer();

        DisablePlayerActions();

        // Initialize the current stage.
        stageEntered = true;

        currentStage.OnEnter(player);

        RefreshUI();

        Log(
            "Enter Stage " +
            (currentStageIndex + 1) +
            " - " +
            currentStage.stageTitle
        );
    }

    // ==========================================
    // Stage Briefing
    // ==========================================

    private void UpdateStageBriefing()
    {
        if (currentStage == null)
            return;

        if (WasPressed(skipKey))
        {
            SkipCurrentStage();
            return;
        }

        if (!WasPressed(continueKey))
            return;

        int pageCount =
            currentStage.descriptionPages == null
            ? 0
            : currentStage.descriptionPages.Length;

        if (stagePageIndex + 1 < pageCount)
        {
            stagePageIndex++;

            RefreshUI();
        }
        else
        {
            StartStage();
        }
    }

    // ==========================================
    // Start Stage
    // ==========================================

    private void StartStage()
    {
        if (currentStage == null)
            return;

        phase = TutorialPhase.PlayingStage;

        ResumePlayer();

        ApplyStageActions();

        // Start the current stage logic.
        currentStage.OnStart();

        RefreshUI();

        Log(
            "Stage started: " +
            (currentStageIndex + 1)
        );
    }

    // ==========================================
    // Update Stage
    // ==========================================

    private void UpdateStage()
    {
        if (currentStage == null)
            return;

        if (WasPressed(skipKey))
        {
            pendingSkip = true;
        }

        // Wait for the normal floor bounce to finish.
        if (player.CurrentControllerMode !=
            ControllerMode.Manual)
        {
            return;
        }

        if (pendingSkip)
        {
            SkipCurrentStage();
            return;
        }

        // Update the current stage logic.
        currentStage.OnTick();

        if (phase != TutorialPhase.PlayingStage ||
            currentStage == null)
        {
            return;
        }

        UpdateProgressUI();

        if (currentStage.IsCompleted)
        {
            CompleteCurrentStage();
        }
    }

    // ==========================================
    // Complete Stage
    // ==========================================

    public void CompleteCurrentStage()
    {
        if (phase != TutorialPhase.PlayingStage)
            return;

        if (currentStage == null)
            return;

        phase = TutorialPhase.StageComplete;

        FreezePlayer();

        DisablePlayerActions();

        ForceNormalPose();

        CleanupCurrentStage();

        completeTimer = 0f;

        RefreshUI();

        Log(
            "Stage completed: " +
            (currentStageIndex + 1)
        );
    }

    private void UpdateStageComplete()
    {
        completeTimer += Time.deltaTime;

        if (completeTimer >= completeDisplayTime)
        {
            BeginStageTransition();
        }
    }

    // ==========================================
    // Skip Stage
    // ==========================================

    public void SkipCurrentStage()
    {
        if (phase != TutorialPhase.PlayingStage &&
            phase != TutorialPhase.StageBriefing)
        {
            return;
        }

        if (phase == TutorialPhase.PlayingStage &&
            player.CurrentControllerMode !=
            ControllerMode.Manual)
        {
            pendingSkip = true;
            return;
        }

        pendingSkip = false;

        phase = TutorialPhase.StageComplete;

        FreezePlayer();

        DisablePlayerActions();

        ForceNormalPose();

        CleanupCurrentStage();

        Log(
            "Stage skipped: " +
            (currentStageIndex + 1)
        );

        BeginStageTransition();
    }

    // ==========================================
    // Stage Cleanup
    // ==========================================

    private void CleanupCurrentStage()
    {
        if (!stageEntered)
            return;

        stageEntered = false;

        if (currentStage != null)
        {
            // Remove stage objects and subscriptions.
            currentStage.OnExit();
        }

        currentStage = null;
    }

    // ==========================================
    // Begin Stage Transition
    // ==========================================

    private void BeginStageTransition()
    {
        if (floorCollider == null)
        {
            FindReferences();
        }

        if (!HasValidFloor())
        {
            Debug.LogWarning(
                "[Tutorial] Invalid floor. " +
                "Returning directly to the start.",
                this
            );

            riseTarget = originalPosition;

            FinishStageTransition();

            return;
        }

        phase = TutorialPhase.TransitionDrop;

        positionLocked = false;

        DisablePlayerActions();

        PausePlayer();

        movement.CancelBoost();

        movement.SetVelocity(Vector3.zero);

        ForceNormalPose();

        RefreshUI();

        Log("Transition drop started.");
    }

    private bool HasValidFloor()
    {
        return floorCollider != null &&
               floorCollider.enabled &&
               floorCollider.gameObject.activeInHierarchy &&
               floorCollider.bounds.max.y <
               originalPosition.y;
    }

    // ==========================================
    // Transition Drop
    // ==========================================

    private void UpdateTransitionDrop()
    {
        if (!HasValidFloor())
        {
            riseTarget = originalPosition;

            FinishStageTransition();

            return;
        }

        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        PausePlayer();

        ForceNormalPose();

        movement.CancelBoost();

        Vector3 oldPosition =
            player.transform.position;

        Vector3 newPosition = oldPosition;

        newPosition.y -=
            Mathf.Max(1f, transitionDropSpeed) * dt;

        player.transform.position = newPosition;

        movement.SetVelocity(
            (newPosition - oldPosition) / dt
        );

        Physics.SyncTransforms();

        float floorTop =
            floorCollider.bounds.max.y;

        float playerBottom =
            player.transform.position.y;

        if (playerBodyCollider != null &&
            playerBodyCollider.enabled &&
            playerBodyCollider.gameObject.activeInHierarchy)
        {
            playerBottom =
                playerBodyCollider.bounds.min.y;
        }

        if (playerBottom <= floorTop)
        {
            BeginTransitionRise(
                floorTop,
                playerBottom
            );
        }
    }

    // ==========================================
    // Begin Transition Rise
    // ==========================================

    private void BeginTransitionRise(
        float floorTop,
        float playerBottom)
    {
        Vector3 position =
            player.transform.position;

        position.y +=
            floorTop +
            groundClearance -
            playerBottom;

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

        Log("Transition rise started.");
    }

    // ==========================================
    // Transition Rise
    // ==========================================

    private void UpdateTransitionRise()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        PausePlayer();

        ForceNormalPose();

        movement.CancelBoost();

        riseElapsed += dt;

        float t = Mathf.Clamp01(
            riseElapsed /
            Mathf.Max(0.1f, transitionRiseDuration)
        );

        // Fast takeoff and smooth slowdown.
        float easedT = Mathf.Sin(
            t * Mathf.PI * 0.5f
        );

        Vector3 oldPosition =
            player.transform.position;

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

    // ==========================================
    // Finish Stage Transition
    // ==========================================

    private void FinishStageTransition()
    {
        player.transform.position = riseTarget;

        movement.CancelBoost();

        movement.SetVelocity(Vector3.zero);

        ForceNormalPose();

        Physics.SyncTransforms();

        Log("Returned to the starting position.");

        EnterStage(currentStageIndex + 1);
    }

    // ==========================================
    // Final Briefing
    // ==========================================

    private void BeginFinalBriefing()
    {
        phase = TutorialPhase.FinalBriefing;

        FreezePlayer();

        DisablePlayerActions();

        RefreshUI();

        Log("All tutorial stages finished.");
    }

    private void UpdateFinalBriefing()
    {
        if (WasPressed(continueKey))
        {
            FinishTutorial();
        }
    }

    // ==========================================
    // Finish Tutorial
    // ==========================================

    private void FinishTutorial()
    {
        phase = TutorialPhase.Finished;

        CleanupCurrentStage();

        positionLocked = false;

        ResumePlayer();

        RestorePlayerActions();

        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }

        onTutorialFinished.Invoke();

        Log("Tutorial finished.");
    }

    // ==========================================
    // UI Initialization
    // ==========================================

    private void EnsureUI()
    {
        if (tutorialPanel == null)
        {
            tutorialPanel =
                GameObject.Find("TutorialPanel");
        }

        if (tutorialPanel != null)
        {
            TMP_Text[] texts =
                tutorialPanel.GetComponentsInChildren
                <TMP_Text>(true);

            foreach (TMP_Text text in texts)
            {
                switch (text.name)
                {
                    case "TitleText":

                        if (titleText == null)
                            titleText = text;

                        break;

                    case "DescriptionText":

                        if (descriptionText == null)
                            descriptionText = text;

                        break;

                    case "ProgressText":

                        if (progressText == null)
                            progressText = text;

                        break;

                    case "HintText":

                        if (hintText == null)
                            hintText = text;

                        break;
                }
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

        ApplyJapaneseFont();
    }

    // ==========================================
    // Create Default UI
    // ==========================================

    private void CreateDefaultUI()
    {
        generatedCanvas = new GameObject(
            "Tutorial_AutoCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        Canvas canvas =
            generatedCanvas.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.overrideSorting = true;

        canvas.sortingOrder = 1000;

        CanvasScaler scaler =
            generatedCanvas.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.matchWidthOrHeight = 0.5f;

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

        panel.anchoredPosition =
            new Vector2(0f, -30f);

        panel.sizeDelta =
            new Vector2(1100f, 300f);

        Image background =
            panelObject.GetComponent<Image>();

        background.color = new Color(
            0.03f,
            0.08f,
            0.14f,
            0.92f
        );

        background.raycastTarget = false;

        tutorialPanel = panelObject;

        titleText = CreateText(
            panel,
            "TitleText",
            -15f,
            45f,
            33f
        );

        descriptionText = CreateText(
            panel,
            "DescriptionText",
            -65f,
            120f,
            26f
        );

        progressText = CreateText(
            panel,
            "ProgressText",
            -190f,
            50f,
            23f
        );

        hintText = CreateText(
            panel,
            "HintText",
            -250f,
            35f,
            20f
        );

        Log("Default tutorial UI created.");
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

        rect.anchoredPosition =
            new Vector2(0f, y);

        rect.sizeDelta =
            new Vector2(1020f, height);

        TextMeshProUGUI text =
            obj.GetComponent<TextMeshProUGUI>();

        text.fontSize = fontSize;

        text.color = Color.white;

        text.alignment =
            TextAlignmentOptions.Center;

        text.raycastTarget = false;

        text.richText = true;

        if (japaneseFont != null)
        {
            text.font = japaneseFont;
        }

        return text;
    }

    // ==========================================
    // Japanese Font
    // ==========================================

    private void ApplyJapaneseFont()
    {
        if (japaneseFont == null)
        {
            Debug.LogWarning(
                "[Tutorial] Japanese font is missing.",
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
        if (tutorialPanel == null)
            return;

        titleText.text = "";
        descriptionText.text = "";
        progressText.text = "";
        hintText.text = "";

        switch (phase)
        {
            case TutorialPhase.Introduction:

                RefreshIntroductionUI();
                break;

            case TutorialPhase.StageBriefing:

                RefreshStageBriefingUI();
                break;

            case TutorialPhase.PlayingStage:

                RefreshPlayingStageUI();
                break;

            case TutorialPhase.StageComplete:

                titleText.text =
                    "<color=#70E5B3>CHALLENGE COMPLETE</color>";

                descriptionText.text =
                    "目標を達成しました！";

                break;

            case TutorialPhase.TransitionDrop:
            case TutorialPhase.TransitionRise:

                titleText.text = "TUTORIAL";

                descriptionText.text =
                    "スタート地点に戻ります。";

                break;

            case TutorialPhase.FinalBriefing:

                titleText.text =
                    "チュートリアル完了";

                descriptionText.text =
                    "すべての練習が終了しました。\n" +
                    "お疲れ様でした！";

                hintText.text =
                    $"{continueKey}：終了";

                break;
        }
    }

    private void RefreshIntroductionUI()
    {
        titleText.text = introductionTitle;

        int count = introductionPages.Length;

        if (introductionPageIndex < count &&
            introductionPages[introductionPageIndex] != null)
        {
            descriptionText.text =
                introductionPages[introductionPageIndex].text
                ?? "";
        }

        progressText.text =
            $"{introductionPageIndex + 1} / {count}";

        hintText.text =
            $"{continueKey}：次へ";
    }

    private void RefreshStageBriefingUI()
    {
        if (currentStage == null)
            return;

        titleText.text =
            $"STEP {currentStageIndex + 1:00}　" +
            currentStage.stageTitle;

        int count =
            currentStage.descriptionPages == null
            ? 0
            : currentStage.descriptionPages.Length;

        if (count > 0 && stagePageIndex < count)
        {
            descriptionText.text =
                currentStage.descriptionPages[stagePageIndex]
                ?? "";

            progressText.text =
                $"{stagePageIndex + 1} / {count}";
        }
        else
        {
            descriptionText.text =
                currentStage.playingDescription;
        }

        string actionText =
            stagePageIndex + 1 < count
            ? "次へ"
            : "開始";

        hintText.text =
            $"{continueKey}：{actionText}　　 " +
            $"{skipKey}：スキップ";
    }

    private void RefreshPlayingStageUI()
    {
        if (currentStage == null)
            return;

        titleText.text =
            $"STEP {currentStageIndex + 1:00}　" +
            currentStage.stageTitle;

        descriptionText.text =
            currentStage.playingDescription ?? "";

        hintText.text =
            $"{skipKey}：スキップ";

        UpdateProgressUI();
    }

    private void UpdateProgressUI()
    {
        if (currentStage == null ||
            progressText == null)
        {
            return;
        }

        string progress =
            currentStage.GetProgressText() ?? "";

        if (progressText.text != progress)
        {
            progressText.text = progress;
        }
    }

    // ==========================================
    // Keyboard
    // ==========================================

    private bool WasPressed(Key key)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || key == Key.None)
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

    // ==========================================
    // Debug
    // ==========================================

    private void Log(string message)
    {
        if (!showDebugLog)
            return;

        Debug.Log(
            "[Tutorial] " + message,
            this
        );
    }
}