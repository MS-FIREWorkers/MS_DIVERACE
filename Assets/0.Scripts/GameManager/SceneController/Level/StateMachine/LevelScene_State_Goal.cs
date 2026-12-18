/*
    LevelScene_State_Goal
    20261119  hanaue sho
    ゴールステート
 */
using UnityEngine;

public class LevelScene_State_Goal : LevelScene_State_Base
{
    // --------------------------------------------------
    // ----- Constructor -----
    // --------------------------------------------------
    public LevelScene_State_Goal(SceneController_Level controller) : base(controller)
    {
        _controller = controller;
    }

    // --------------------------------------------------
    // ----- Phase -----
    // --------------------------------------------------
    private enum GoalPhase
    {
        SlowMotion,
        LookAt,
        Transition
    }

    private GoalPhase _currentPhase;
    private float _elapsedTime;

    // --------------------------------------------------
    // ----- Parameter -----
    // --------------------------------------------------
    private float _slowMotionDuration = 1.5f;
    private float _lookAtDuration = 2.0f;
    private float _slowMotionTimeScale = 0.01f;
    private float _timeScaleRecoveryDuration = 1.0f;

    private float _cameraSideDistance = 0.5f;
    private float _cameraHeight = -4.5f;
    private float _cameraFov = 45.0f;

    // --------------------------------------------------
    // ----- Runtime -----
    // --------------------------------------------------
    private float _originalTimeScale;
    private Vector3 _cameraSideDirection;
    private Vector3 _fixedCameraPosition;
    private CameraPose _cameraPose;


    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter()
    {
        _elapsedTime = 0.0f;
        _originalTimeScale = Time.timeScale;

        // 入力値を固定
        _controller.Player.SetInputLocked(true);

        _controller.RaceResultData.SetResult(_controller.Timer.ElapsedTime);
        Debug.Log("Goal" + _controller.Timer.ElapsedTime);

        // ゴール演出
        _controller.CutIn_Goal.Play();

        // ChangePhase
        ChangePhase(GoalPhase.SlowMotion);
    }
    public override void Update() 
    {
        _elapsedTime += Time.unscaledDeltaTime;

        switch (_currentPhase)
        {
            case GoalPhase.SlowMotion:
                UpdateSlowMotion();
                break;

            case GoalPhase.LookAt:
                UpdateLookAt();
                break;

            case GoalPhase.Transition:
                break;
        }
    }
    public override void Exit() 
    {
        Time.timeScale = _originalTimeScale;
    }

    // --------------------------------------------------
    // ----- ChangePhase -----
    // --------------------------------------------------
    private void ChangePhase(GoalPhase phase)
    {
        _currentPhase = phase;
        _elapsedTime = 0.0f;

        switch (_currentPhase)
        {
            case GoalPhase.SlowMotion:
                EnterSlowMotion();
                break;

            case GoalPhase.LookAt:
                EnterLookAt();
                break;

            case GoalPhase.Transition:
                EnterTransition();
                break;
        }
    }


    // --------------------------------------------------
    // ----- SlowMotion -----
    // --------------------------------------------------
    private void EnterSlowMotion()
    {
        Time.timeScale = _slowMotionTimeScale;

        // 外部カメラ制御開始
        _controller.CameraController.SetControlMode(CameraControlMode.External);

        // カメラの配置方向を決定
        CameraTargetData targetData = _controller.Player.GetCameraTargetData();

        _cameraSideDirection = Vector3.ProjectOnPlane(targetData.Right, Vector3.up).normalized;

        if (_cameraSideDirection.sqrMagnitude < 0.001f)
        {
            _cameraSideDirection = Vector3.right;
        }

        // カメラの初期配置
        UpdateSlowMotionCamera();

        // SE
        AudioManager.Instance.PlaySE(AudioId.Goal_Wistle);
    }
    private void UpdateSlowMotion()
    {
        // カメラの位置・回転をプレイヤーに追従

        if (_elapsedTime >= _slowMotionDuration)
        {
            ChangePhase(GoalPhase.LookAt);
        }
    }
    private void UpdateSlowMotionCamera()
    {
        Vector3 playerPosition = _controller.Player.GetCameraTargetData().Position;

        // カメラ位置
        Vector3 cameraPosition = playerPosition + _cameraSideDirection * _cameraSideDistance + Vector3.up * _cameraHeight;

        // カメラ回転
        Vector3 lookDirection = playerPosition - cameraPosition;
        Quaternion cameraRotation = Quaternion.LookRotation(lookDirection, Vector3.up);

        // カメラ情報
        _cameraPose = new CameraPose
        {
            Position = cameraPosition,
            Rotation = cameraRotation,
            Fov = _cameraFov
        };

        _controller.CameraController.SetExternalPose(_cameraPose);
    }


    // --------------------------------------------------
    // ----- LookAt -----
    // --------------------------------------------------
    private void EnterLookAt()
    {
        // カメラ位置を固定
        _fixedCameraPosition = _cameraPose.Position;

        // SE
        AudioManager.Instance.PlaySE(AudioId.Goal_Wistle);
    }
    private void UpdateLookAt()
    {
        // タイムスケールの補間
        UpdateTimeScaleRecovery();


        Vector3 playerPosition = _controller.Player.GetCameraTargetData().Position;

        // カメラの位置は固定し、回転のみ追従
        Vector3 lookDirection = playerPosition - _fixedCameraPosition;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            _cameraPose.Rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }

        _cameraPose.Position = _fixedCameraPosition;
        _controller.CameraController.SetExternalPose(_cameraPose);
        if (_elapsedTime >= _lookAtDuration)
        {
            ChangePhase(GoalPhase.Transition);
        }
    }
    private void UpdateTimeScaleRecovery()
    {
        float t = _timeScaleRecoveryDuration > 0.0f ? Mathf.Clamp01(_elapsedTime / _timeScaleRecoveryDuration) : 1.0f;

        Time.timeScale = Mathf.Lerp(_slowMotionTimeScale, _originalTimeScale, t);
    }

    // --------------------------------------------------
    // ----- Transition -----
    // --------------------------------------------------
    private void EnterTransition()
    {
        Time.timeScale = _originalTimeScale;

        // シーン遷移処理
        _controller.ChangeSceneResult();
    }

}
