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

    [Serializable]
    public class IntroductionPage
    {
        [TextArea(3, 10)] public string text;
    }

    // Player references
    [Header("Player References")]
    [SerializeField] private Player_CharacterController player;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private BoxCollider playerBodyCollider;
    [SerializeField] private BoxCollider floorCollider;

    // Tutorial stages
    [Header("Tutorial Stages")]
    [SerializeField] private TutorialStageBase[] stages;

    // Tutorial UI
    [Header("Tutorial UI")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_FontAsset japaneseFont;

    // Introduction
    [Header("Introduction")]
    [SerializeField] private string introductionTitle = "チュートリアルへようこそ";

    [SerializeField]
    private IntroductionPage[] introductionPages =
    {
        new IntroductionPage
        {
            text = "ここでは基本操作を練習します。\n画面の案内に従って操作してください。"
        },
        new IntroductionPage
        {
            text = "各ステップの目標を達成すると、\n次のステップに進みます。"
        }
    };

    // Input settings
    [Header("Keyboard")]
    [SerializeField] private Key continueKey = Key.Enter;
    [SerializeField] private Key skipKey = Key.Tab;

    // Transition settings
    [Header("Stage Transition")]
    [SerializeField, Min(0f)] private float completeDisplayTime = 0.8f;
    [SerializeField, Min(1f)] private float transitionDropSpeed = 240f;
    [SerializeField, Min(0.1f)] private float transitionRiseDuration = 1.5f;
    [SerializeField, Min(0.01f)] private float groundClearance = 0.08f;
    [SerializeField] private bool returnToOriginalXZ = true;

    [Header("Events")]
    [SerializeField] private UnityEvent onTutorialFinished = new UnityEvent();

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = true;

    // Runtime references
    private Player_Movement movement;
    private InputActionMap playerActionMap;
    private TutorialStageBase currentStage;
    private GameObject generatedCanvas;

    private readonly Dictionary<InputAction, bool> originalActionStates = new();

    // Runtime state
    private TutorialPhase phase = TutorialPhase.Waiting;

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
    private float riseElapsed;

    private Vector3 originalPosition;
    private Vector3 lockedPosition;
    private Vector3 riseStart;
    private Vector3 riseTarget;

    // Public properties
    public int CurrentStageIndex => currentStageIndex;
    public TutorialStageBase CurrentStage => currentStage;
    public bool IsPlayingStage => phase == TutorialPhase.PlayingStage;
    public bool IsTutorialFinished => phase == TutorialPhase.Finished;

    // Unity events
    private void Awake()
    {
        FindReferences();

        if (player != null) FreezePlayer();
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

        if (phase == TutorialPhase.Finished) return;

        if (TutorialInput.UpdateDevice())
        {
            RefreshUI();
            Log($"Input Device: {TutorialInput.CurrentDevice}");
        }

        if (Time.timeScale <= 0f) return;

        switch (phase)
        {
            case TutorialPhase.Introduction:
                if (ConfirmPressed()) NextIntroductionPage();
                break;

            case TutorialPhase.StageBriefing:
                UpdateStageBriefing();
                break;

            case TutorialPhase.PlayingStage:
                UpdateStage();
                break;

            case TutorialPhase.StageComplete:
                completeTimer += Time.deltaTime;
                if (completeTimer >= completeDisplayTime) BeginStageTransition();
                break;

            case TutorialPhase.FinalBriefing:
                if (ConfirmPressed()) FinishTutorial();
                break;
        }
    }

    private void LateUpdate()
    {
        if (player == null || movement == null) return;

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
        if (phase == TutorialPhase.Finished) return;

        phase = TutorialPhase.Waiting;
        CleanupCurrentStage();

        positionLocked = false;

        if (pausedByTutorial && player != null)
        {
            ResetVelocity();
            player.SetInputLocked(false);
            player.StartPlay();
        }

        RestorePlayerActions();

        if (tutorialPanel != null && tutorialPanel != gameObject)
            tutorialPanel.SetActive(false);

        originalActionStates.Clear();

        pausedByTutorial = false;
        initialized = false;
        pendingSkip = false;
    }

    private void OnDestroy()
    {
        if (generatedCanvas != null) Destroy(generatedCanvas);
    }

    // Initialization
    private void TryInitialize()
    {
        if (initialized) return;

        FindReferences();

        if (player == null || movement == null) return;

        if (!positionLocked) FreezePlayer();

        if (playerInput == null || playerInput.actions == null) return;
        if (!ValidateStages() || !InitializeInputActions()) return;

        EnsureUI();

        initialized = true;

        BeginIntroduction();

        Log("Tutorial initialized.");
    }

    private bool ValidateStages()
    {
        if (stages == null || stages.Length == 0)
        {
            Debug.LogError("[Tutorial] No stages assigned.", this);
            return false;
        }

        stages = Array.FindAll(stages, stage => stage != null);

        if (stages.Length == 0)
        {
            Debug.LogError("[Tutorial] No valid stages found.", this);
            return false;
        }

        Log($"Valid stages: {stages.Length}");
        return true;
    }

    private void FindReferences()
    {
        if (player == null)
            player = FindFirstObjectByType<Player_CharacterController>();

        if (player != null)
        {
            movement = player.Movement;

            if (!hasOriginalPosition)
            {
                originalPosition = player.transform.position;
                hasOriginalPosition = true;
            }

            if (playerInput == null)
                playerInput = player.GetComponentInChildren<PlayerInput>(true);

            if (playerBodyCollider == null)
            {
                foreach (BoxCollider col in player.GetComponentsInChildren<BoxCollider>(true))
                {
                    if (col.name != "Collider_Body") continue;

                    playerBodyCollider = col;
                    break;
                }
            }
        }

        if (floorCollider == null)
        {
            TutorialBounceFloor floor = FindFirstObjectByType<TutorialBounceFloor>();

            if (floor != null)
                floorCollider = floor.GetComponent<BoxCollider>();
        }

        if (floorCollider == null)
        {
            GameObject floor = GameObject.Find("Floor");

            if (floor != null)
                floorCollider = floor.GetComponent<BoxCollider>();
        }
    }

    // Player control
    private void PausePlayer()
    {
        if (player == null) return;

        if (player.CurrentControllerMode != ControllerMode.Cutscene)
            player.PausePlay();

        pausedByTutorial = true;
    }

    private void ResetVelocity()
    {
        if (movement == null) return;

        movement.CancelBoost();
        movement.SetVelocity(Vector3.zero);
    }

    private void FreezePlayer()
    {
        if (player == null) return;

        lockedPosition = player.transform.position;
        positionLocked = true;

        PausePlayer();
        ResetVelocity();
    }

    private void MaintainFrozenPlayer()
    {
        if (!positionLocked) return;

        PausePlayer();
        ResetVelocity();

        player.transform.position = lockedPosition;

        Physics.SyncTransforms();
    }

    private void ResumePlayer()
    {
        if (player == null) return;

        positionLocked = false;

        ResetVelocity();

        if (player.StateMachine != null && player.StateMachine.StateFreeFall != null)
            player.StateMachine.ChangeState(player.StateMachine.StateFreeFall);

        player.SetInputLocked(false);
        player.StartPlay();

        pausedByTutorial = false;
    }

    private void ForceNormalPose()
    {
        if (player == null || player.Animation == null) return;

        player.Animation.SetPose(0f);
        player.Animation.RotateTo(0f);
    }

    // Input actions
    private bool InitializeInputActions()
    {
        playerActionMap = playerInput.actions.FindActionMap("PalyerCharacterControll", false);

        if (playerActionMap == null)
        {
            Debug.LogError("[Tutorial] Player Action Map not found.", this);
            return false;
        }

        originalActionStates.Clear();

        foreach (InputAction action in playerActionMap.actions)
            originalActionStates[action] = action.enabled;

        return true;
    }

    private void DisablePlayerActions()
    {
        if (playerActionMap == null) return;

        foreach (InputAction action in playerActionMap.actions)
            action.Disable();
    }

    private void ApplyStageActions()
    {
        if (playerActionMap == null || currentStage == null) return;

        string[] allowedActions = currentStage.GetAllowedActions() ?? Array.Empty<string>();

        bool allowBoost = Array.IndexOf(allowedActions, "ChangePostureOnKeyboard") >= 0;

        foreach (InputAction action in playerActionMap.actions)
        {
            bool allowed = Array.IndexOf(allowedActions, action.name) >= 0;

            if (allowBoost && (action.name == "ChangePostureLeftTrigger" ||
                               action.name == "ChangePostureRightTrigger"))
            {
                allowed = true;
            }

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

    private bool ConfirmPressed() => TutorialInput.ConfirmPressed(continueKey);
    private bool SkipPressed() => TutorialInput.SkipPressed(skipKey);

    // Introduction
    private void BeginIntroduction()
    {
        phase = TutorialPhase.Introduction;
        introductionPageIndex = 0;

        FreezePlayer();
        DisablePlayerActions();

        tutorialPanel.SetActive(true);

        if (introductionPages == null || introductionPages.Length == 0)
        {
            EnterStage(0);
            return;
        }

        RefreshUI();
        Log("Introduction started.");
    }

    public void NextIntroductionPage()
    {
        if (phase != TutorialPhase.Introduction) return;

        introductionPageIndex++;

        if (introductionPageIndex >= introductionPages.Length)
        {
            EnterStage(0);
            return;
        }

        RefreshUI();
    }

    // Enter stage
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
        stageEntered = true;

        phase = TutorialPhase.StageBriefing;

        FreezePlayer();
        DisablePlayerActions();

        currentStage.OnEnter(player);

        RefreshUI();

        Log($"Enter Stage {index + 1}: {currentStage.stageTitle}");
    }

    private void UpdateStageBriefing()
    {
        if (currentStage == null) return;

        if (SkipPressed())
        {
            SkipCurrentStage();
            return;
        }

        if (!ConfirmPressed()) return;

        int pageCount = currentStage.descriptionPages?.Length ?? 0;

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

    // Start stage
    private void StartStage()
    {
        if (currentStage == null) return;

        phase = TutorialPhase.PlayingStage;

        ResumePlayer();
        ApplyStageActions();

        currentStage.OnStart();

        RefreshUI();
        Log($"Stage started: {currentStageIndex + 1}");
    }

    // Update stage
    private void UpdateStage()
    {
        if (currentStage == null) return;

        if (SkipPressed()) pendingSkip = true;

        // Wait for normal floor bounce
        if (player.CurrentControllerMode != ControllerMode.Manual) return;

        if (pendingSkip)
        {
            SkipCurrentStage();
            return;
        }

        currentStage.OnTick();

        if (phase != TutorialPhase.PlayingStage || currentStage == null) return;

        UpdateProgressUI();

        if (currentStage.IsCompleted)
            CompleteCurrentStage();
    }

    // Complete stage
    public void CompleteCurrentStage()
    {
        if (phase != TutorialPhase.PlayingStage || currentStage == null) return;

        EndStage(false);
    }

    public void SkipCurrentStage()
    {
        if (phase != TutorialPhase.PlayingStage && phase != TutorialPhase.StageBriefing)
            return;

        if (phase == TutorialPhase.PlayingStage &&
            player.CurrentControllerMode != ControllerMode.Manual)
        {
            pendingSkip = true;
            return;
        }

        EndStage(true);
    }

    private void EndStage(bool skipped)
    {
        pendingSkip = false;
        completeTimer = 0f;
        phase = TutorialPhase.StageComplete;

        FreezePlayer();
        DisablePlayerActions();
        ForceNormalPose();

        CleanupCurrentStage();

        if (skipped)
        {
            Log($"Stage skipped: {currentStageIndex + 1}");
            BeginStageTransition();
        }
        else
        {
            Log($"Stage completed: {currentStageIndex + 1}");
            RefreshUI();
        }
    }

    private void CleanupCurrentStage()
    {
        if (!stageEntered) return;

        stageEntered = false;

        if (currentStage != null)
            currentStage.OnExit();

        currentStage = null;
    }

    // Stage transition
    private bool HasValidFloor()
    {
        return floorCollider != null && floorCollider.enabled &&
               floorCollider.gameObject.activeInHierarchy &&
               floorCollider.bounds.max.y < originalPosition.y;
    }

    private void BeginStageTransition()
    {
        if (floorCollider == null) FindReferences();

        if (!HasValidFloor())
        {
            Debug.LogWarning("[Tutorial] Invalid floor. Returning to start.", this);

            riseTarget = originalPosition;
            FinishStageTransition();
            return;
        }

        phase = TutorialPhase.TransitionDrop;
        positionLocked = false;

        DisablePlayerActions();
        PausePlayer();
        ResetVelocity();
        ForceNormalPose();

        RefreshUI();
        Log("Transition drop started.");
    }

    private void UpdateTransitionDrop()
    {
        if (!HasValidFloor())
        {
            riseTarget = originalPosition;
            FinishStageTransition();
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        PausePlayer();
        ForceNormalPose();
        movement.CancelBoost();

        Vector3 oldPosition = player.transform.position;
        Vector3 newPosition = oldPosition;

        newPosition.y -= transitionDropSpeed * dt;

        SetTransitionPosition(oldPosition, newPosition, dt);

        float floorTop = floorCollider.bounds.max.y;
        float playerBottom = player.transform.position.y;

        if (playerBodyCollider != null && playerBodyCollider.enabled &&
            playerBodyCollider.gameObject.activeInHierarchy)
        {
            playerBottom = playerBodyCollider.bounds.min.y;
        }

        if (playerBottom <= floorTop)
            BeginTransitionRise(floorTop, playerBottom);
    }

    private void BeginTransitionRise(float floorTop, float playerBottom)
    {
        Vector3 position = player.transform.position;

        position.y += floorTop + groundClearance - playerBottom;

        player.transform.position = position;

        riseStart = position;
        riseTarget = originalPosition;
        riseElapsed = 0f;

        if (!returnToOriginalXZ)
        {
            riseTarget.x = riseStart.x;
            riseTarget.z = riseStart.z;
        }

        ResetVelocity();

        phase = TutorialPhase.TransitionRise;

        Physics.SyncTransforms();

        Log("Transition rise started.");
    }

    private void UpdateTransitionRise()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        PausePlayer();
        ForceNormalPose();
        movement.CancelBoost();

        riseElapsed += dt;

        float t = Mathf.Clamp01(riseElapsed / Mathf.Max(0.1f, transitionRiseDuration));
        float easedT = Mathf.Sin(t * Mathf.PI * 0.5f);

        Vector3 oldPosition = player.transform.position;
        Vector3 newPosition = Vector3.Lerp(riseStart, riseTarget, easedT);

        SetTransitionPosition(oldPosition, newPosition, dt);

        if (t >= 1f) FinishStageTransition();
    }

    private void SetTransitionPosition(Vector3 oldPosition, Vector3 newPosition, float dt)
    {
        player.transform.position = newPosition;
        movement.SetVelocity((newPosition - oldPosition) / dt);

        Physics.SyncTransforms();
    }

    private void FinishStageTransition()
    {
        player.transform.position = riseTarget;

        ResetVelocity();
        ForceNormalPose();

        Physics.SyncTransforms();

        Log("Returned to starting position.");

        EnterStage(currentStageIndex + 1);
    }

    // Finish tutorial
    private void BeginFinalBriefing()
    {
        phase = TutorialPhase.FinalBriefing;

        FreezePlayer();
        DisablePlayerActions();

        RefreshUI();
        Log("All stages completed.");
    }

    private void FinishTutorial()
    {
        phase = TutorialPhase.Finished;

        CleanupCurrentStage();
        ResumePlayer();
        RestorePlayerActions();

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        onTutorialFinished.Invoke();

        Log("Tutorial finished.");
    }

    // UI initialization
    private void EnsureUI()
    {
        if (tutorialPanel == null)
            tutorialPanel = GameObject.Find("TutorialPanel");

        if (tutorialPanel != null)
        {
            foreach (TMP_Text text in tutorialPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                switch (text.name)
                {
                    case "TitleText":
                        if (titleText == null) titleText = text;
                        break;

                    case "DescriptionText":
                        if (descriptionText == null) descriptionText = text;
                        break;

                    case "ProgressText":
                        if (progressText == null) progressText = text;
                        break;

                    case "HintText":
                        if (hintText == null) hintText = text;
                        break;
                }
            }
        }

        if (tutorialPanel == null || titleText == null || descriptionText == null ||
            progressText == null || hintText == null)
        {
            CreateDefaultUI();
        }

        if (japaneseFont != null)
        {
            titleText.font = japaneseFont;
            descriptionText.font = japaneseFont;
            progressText.font = japaneseFont;
            hintText.font = japaneseFont;
        }
        else
        {
            Debug.LogWarning("[Tutorial] Japanese font is missing.", this);
        }
    }

    // Create default UI
    private void CreateDefaultUI()
    {
        generatedCanvas = new GameObject("Tutorial_AutoCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));

        Canvas canvas = generatedCanvas.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = generatedCanvas.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        tutorialPanel = new GameObject("TutorialPanel_Auto",
            typeof(RectTransform), typeof(Image));

        tutorialPanel.transform.SetParent(generatedCanvas.transform, false);

        RectTransform panel = tutorialPanel.GetComponent<RectTransform>();

        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -30f);
        panel.sizeDelta = new Vector2(1100f, 300f);

        Image background = tutorialPanel.GetComponent<Image>();

        background.color = new Color(0.03f, 0.08f, 0.14f, 0.92f);
        background.raycastTarget = false;

        titleText = CreateText(panel, "TitleText", -15f, 45f, 33f);
        descriptionText = CreateText(panel, "DescriptionText", -65f, 115f, 26f);
        progressText = CreateText(panel, "ProgressText", -185f, 65f, 22f);
        hintText = CreateText(panel, "HintText", -250f, 35f, 20f);

        Log("Default tutorial UI created.");
    }

    private TMP_Text CreateText(RectTransform parent, string objectName,
                                float y, float height, float fontSize)
    {
        GameObject obj = new GameObject(objectName,
            typeof(RectTransform), typeof(TextMeshProUGUI));

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();

        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(1020f, height);

        TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();

        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.richText = true;

        if (japaneseFont != null) text.font = japaneseFont;

        return text;
    }

    // UI refresh
    private void RefreshUI()
    {
        if (tutorialPanel == null) return;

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
                titleText.text = "<color=#70E5B3>CHALLENGE COMPLETE</color>";
                descriptionText.text = "目標を達成しました！";
                break;

            case TutorialPhase.TransitionDrop:
            case TutorialPhase.TransitionRise:
                titleText.text = "TUTORIAL";
                descriptionText.text = "スタート地点に戻ります。";
                break;

            case TutorialPhase.FinalBriefing:
                titleText.text = "チュートリアル完了";
                descriptionText.text = "すべての練習が終了しました。\nお疲れ様でした！";
                hintText.text = "{NEXT}：終了";
                break;
        }

        titleText.text = FormatText(titleText.text);
        descriptionText.text = FormatText(descriptionText.text);
        hintText.text = FormatText(hintText.text);
    }

    private void RefreshIntroductionUI()
    {
        int count = introductionPages.Length;

        titleText.text = introductionTitle;
        descriptionText.text = introductionPages[introductionPageIndex]?.text ?? "";
        progressText.text = $"{introductionPageIndex + 1} / {count}";
        hintText.text = "{NEXT}：次へ";
    }

    private void RefreshStageBriefingUI()
    {
        if (currentStage == null) return;

        titleText.text = $"STEP {currentStageIndex + 1:00}　{currentStage.stageTitle}";

        int count = currentStage.descriptionPages?.Length ?? 0;

        if (count > 0 && stagePageIndex < count)
        {
            descriptionText.text = currentStage.descriptionPages[stagePageIndex] ?? "";
            progressText.text = $"{stagePageIndex + 1} / {count}";
        }
        else
        {
            descriptionText.text = currentStage.playingDescription ?? "";
        }

        string actionText = stagePageIndex + 1 < count ? "次へ" : "開始";

        hintText.text = "{NEXT}：" + actionText + "　　 {SKIP}：スキップ";
    }

    private void RefreshPlayingStageUI()
    {
        if (currentStage == null) return;

        titleText.text = $"STEP {currentStageIndex + 1:00}　{currentStage.stageTitle}";
        descriptionText.text = currentStage.playingDescription ?? "";
        hintText.text = "{SKIP}：スキップ";

        UpdateProgressUI();
    }

    private void UpdateProgressUI()
    {
        if (currentStage == null || progressText == null) return;

        string progress = currentStage.GetProgressText() ?? "";

        if (progressText.text != progress)
            progressText.text = progress;
    }

    private string FormatText(string text)
    {
        return TutorialInput.FormatText(text, continueKey, skipKey);
    }

    // Debug
    private void Log(string message)
    {
        if (showDebugLog) Debug.Log("[Tutorial] " + message, this);
    }
}