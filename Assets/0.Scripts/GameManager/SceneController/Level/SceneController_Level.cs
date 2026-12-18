/*
    SceneController_Level
    20261103  hanaue sho
    レベルシーンを管理するスクリプト
    Update の処理は基本的に StateMachine にまとめる。
 */
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.XR;

public class SceneController_Level : SceneController_Base
{
    // --------------------------------------------------
    // ----- Components -----
    // --------------------------------------------------
    [Header("Components")]
    private LevelScene_StateMachine _stateMachine;
    private LevelScene_PauseController _pauseController;
    private LevelScene_GuidView _guidView;
    private LevelScene_InputHandler _inputHandler;
    private LevelScene_Timer _timer;

    // --------------------------------------------------
    // ----- Public Property -----
    // --------------------------------------------------
    public LevelScene_StateMachine StateMachine => _stateMachine;
    public LevelScene_PauseController PauseController => _pauseController;
    public LevelScene_GuidView GuidView => _guidView;
    public LevelScene_InputHandler InputHandler => _inputHandler;
    public LevelScene_Timer Timer => _timer;

    // --------------------------------------------------
    // ----- Components -----
    // --------------------------------------------------
    [SerializeField] private Player_CharacterController _player;
    public Player_CharacterController Player => _player;

    // --------------------------------------------------
    // ----- ChangeScene -----
    // --------------------------------------------------
    [Header("ChangeSceneName")]
    [SerializeField] private string _resultSceneName;

    // --------------------------------------------------
    // ----- RaceResultData -----
    // --------------------------------------------------
    [Header("RaceResultData（手動参照）")]
    [SerializeField] private RaceResultData _raceResultData;
    public RaceResultData RaceResultData => _raceResultData;

    // --------------------------------------------------
    // ----- Camera -----
    // --------------------------------------------------
    [Header("Camera（手動参照）")]
    [SerializeField] private Camera_Controller _cameraController;
    public Camera_Controller CameraController => _cameraController;

    // --------------------------------------------------
    // ----- LevelSceneStreamer -----
    // --------------------------------------------------
    [Header("LevelSceneStreamer（手動参照）")]
    [SerializeField] private LevelSceneStreamer _levelSceneStreamer;
    public LevelSceneStreamer LevelSceneStreamer => _levelSceneStreamer;

    // --------------------------------------------------
    // ----- Countdown Camera -----
    // --------------------------------------------------
    [Header("Countdown Camera")]
    [SerializeField] private float _countdownCameraDistance = 3.0f; // カメラ距離
    [SerializeField] private float _countdownCameraHeight = 0.8f;   // カメラ高さ
    [SerializeField] private float _countdownCameraFov = 50.0f;     // カメラFOV
    [SerializeField] private float _countdownLookHeight = 1.0f;     // 注視点高さ

    // --------------------------------------------------
    // ----- UI_Cuitin -----
    // --------------------------------------------------
    [Header("UI_CutIn（手動参照）")]
    [SerializeField] private UI_CutIn_Controller _cutInController_01;
    [SerializeField] private UI_CutIn_Controller _cutInController_02;
    [SerializeField] private UI_CutIn_Controller _cutInController_03;
    [SerializeField] private UI_CutIn_Controller _cutInController_Go;
    [SerializeField] private UI_CutIn_Controller _cutInController_Goal;
    public UI_CutIn_Controller CutIn_01 => _cutInController_01;
    public UI_CutIn_Controller CutIn_02 => _cutInController_02;
    public UI_CutIn_Controller CutIn_03 => _cutInController_03;
    public UI_CutIn_Controller CutIn_Go => _cutInController_Go;
    public UI_CutIn_Controller CutIn_Goal => _cutInController_Goal;

    // --------------------------------------------------
    // ----- Unity Events -----
    // --------------------------------------------------
    private void Awake()
    {
        _stateMachine = GetComponent<LevelScene_StateMachine>();
        _pauseController = GetComponent<LevelScene_PauseController>();
        _guidView = GetComponent<LevelScene_GuidView>();
        _inputHandler = GetComponent<LevelScene_InputHandler>();
        _timer = GetComponent<LevelScene_Timer>();

        _player = FindFirstObjectByType<Player_CharacterController>();
        if ( _player == null )
        {
            Debug.LogError("[Error] Player Not Found!!");
        }

        if (RaceResultData == null)
        {
            Debug.LogError("[Error] RaceResultData Is Not Found!!");
        }
        RaceResultData.ResetResult();
    }
    private void Update()
    {
        // ----- ポーズ入力処理 -----
        if (_inputHandler.PauseInput)
        {
            _inputHandler.ConsumePauseInput();

            // レース中のみ受け付ける
            if (_stateMachine.CurrentStateName == LevelScene_StateMachine.StateType.Racing)
            {
                _pauseController.TogglePause();
            }
        }

    }

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter()
    {
        Debug.Log("Level Enter");
        AudioManager.Instance.PlayBGM(AudioId.Level);
    }
    public override void Exit()
    {
        Debug.Log("Level Exit");
        AudioManager.Instance.StopBGM();
    }


    // --------------------------------------------------
    // ----- OnPlayerGoal -----
    // --------------------------------------------------
    public void OnPlayerGoal()
    {
        // レース中以外なら無視
        if (_stateMachine.CurrentStateName != LevelScene_StateMachine.StateType.Racing)
        {
            return;
        }

        _stateMachine.ChangeState(LevelScene_StateMachine.StateType.Goal);
    }
    public void ChangeSceneResult()
    {
        GameManager.Instance.ChangeScene(_resultSceneName);
    }

    // --------------------------------------------------
    // ----- Calculate -----
    // --------------------------------------------------
    public CameraPose CalculateCountdownCameraPose()
    {
        CameraTargetData targetData = _player.GetCameraTargetData();

        // 水平方向のForward
        Vector3 forward = Vector3.ProjectOnPlane(targetData.Forward, Vector3.up).normalized;

        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.forward;
        }

        // カメラ位置
        Vector3 cameraOffset = -forward * _countdownCameraDistance + Vector3.up * _countdownCameraHeight;
        Vector3 cameraPosition = targetData.Position + cameraOffset;

        // 注視点
        Vector3 lookTarget = targetData.Position + Vector3.up * _countdownLookHeight;

        // カメラ回転
        Quaternion cameraRotation = Quaternion.LookRotation(lookTarget - cameraPosition, Vector3.up);

        return new CameraPose
        {
            Position = cameraPosition,
            Rotation = cameraRotation,
            Fov = _countdownCameraFov
        };
    }

    // --------------------------------------------------
    // ----- InitializeLevel -----
    // --------------------------------------------------
    public void InitializeLevel()
    {
        // カウントダウン非表示
        CutIn_03.Stop();
        CutIn_02.Stop();
        CutIn_01.Stop();

        // タイマー初期化
        _timer.ResetTimer();

        // カメラ初期配置
        _cameraController.SetControlMode(CameraControlMode.External);
        _cameraController.SetExternalPose(CalculateCountdownCameraPose());
    }

}
