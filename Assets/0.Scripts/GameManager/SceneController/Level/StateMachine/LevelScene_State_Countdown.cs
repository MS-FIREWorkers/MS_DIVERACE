/*
    LevelScene_State_Countdown
    20261119  hanaue sho
    カウントダウンステート
 */
using UnityEngine;

public class LevelScene_State_Countdown : LevelScene_State_Base
{
    // --------------------------------------------------
    // ----- Constructor -----
    // --------------------------------------------------
    public LevelScene_State_Countdown(SceneController_Level controller) : base(controller)
    {
        _controller = controller;
    }

    // --------------------------------------------------
    // ----- Phase -----
    // --------------------------------------------------
    private enum CountdownPhase
    {
        Countdown,
        Launch
    }
    private CountdownPhase _currentPhase;
    private float _elapsedTime;

    private float _preCountdownDuration = 1.0f;
    private float _countdownDuration = 3.0f;

    // --------------------------------------------------
    // ----- Parameter -----
    // --------------------------------------------------
    private const float COUNTDOWN_TIME = 3.0f;
    private float _launchDuration = 1.0f;       // 飛び降り時間
    private float _launchForwardSpeed = 1.0f;   // 飛び降り前初速度
    private float _launchUpwardSpeed = 5.0f;    // 飛び降り上初速度
    private float _launchGravity = 50.0f;       // 飛び降り重力加速度

    // --------------------------------------------------
    // ----- Camera Parameter -----
    // --------------------------------------------------
    private float _countdownCameraDistance = 3.0f;  // カメラ距離
    private float _countdownCameraHeight = 0.8f;    // カメラ高さ
    private float _countdownCameraFov = 50.0f;      // カメラFOV
    private float _countdownLookHeight = 1.0f;      // 注視点高さ

    // --------------------------------------------------
    // ----- Camera Runtime -----
    // --------------------------------------------------
    private Vector3 _countdownCameraOffset;
    private Quaternion _launchStartCameraRotation;
    private float _launchStartCameraFov;

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter() 
    {
        Debug.Log("Countdown Start");

        // カウントダウン処理開始
        ChangePhase(CountdownPhase.Countdown);

        // シグナルアニメーション開始
        RaceSignal_Controller signal = Object.FindFirstObjectByType<RaceSignal_Controller>();
        signal?.StartCountdown(COUNTDOWN_TIME);
    }
    public override void Update() 
    {
        _elapsedTime += Time.deltaTime;

        switch (_currentPhase)
        {
            case CountdownPhase.Countdown:
                UpdateCountdown();
                break;

            case CountdownPhase.Launch:
                UpdateLaunch();
                break;
        }
    }
    public override void Exit()
    {
        // カウントダウン非表示
        _controller.CountdownText.gameObject.SetActive(false);
    }

    // --------------------------------------------------
    // ----- ChangePhase -----
    // --------------------------------------------------
    private void ChangePhase(CountdownPhase phase)
    {
        _currentPhase = phase;
        _elapsedTime = 0.0f;

        switch (_currentPhase)
        {
            case CountdownPhase.Countdown:
                EnterCountdown();
                break;

            case CountdownPhase.Launch:
                EnterLaunch();
                break;
        }
    }
    // --------------------------------------------------
    // ----- Countdown -----
    // --------------------------------------------------
    private void EnterCountdown()
    {
        // プレイヤーの通常制御を停止
        _controller.Player.PausePlay();
        _controller.Player.Movement.SetVelocity(Vector3.zero);
        _controller.Player.Movement.CancelBoost();

        // タイマー初期化
        _controller.Timer.ResetTimer();

        // カウントダウン表示
        _controller.CountdownText.gameObject.SetActive(true);
        _controller.CountdownText.SetText("{0}", COUNTDOWN_TIME);

        // カメラ初期化
        InitializeCountdownCamera();

        // TODO : 待機アニメーション

        // TODO : カウントダウン用カメラ配置
    }
    private void UpdateCountdown()
    {
        if (_elapsedTime >= COUNTDOWN_TIME)
        {
            ChangePhase(CountdownPhase.Launch);
            return;
        }

        // 残り時間を整数に変換
        int count = Mathf.CeilToInt(COUNTDOWN_TIME - _elapsedTime);
        _controller.CountdownText.SetText("{0}", count);
    }
    private void InitializeCountdownCamera()
    {
        _controller.CameraController.SetControlMode(CameraControlMode.External);
        CameraTargetData targetData = _controller.Player.GetCameraTargetData();

        // 水平方向のForward
        Vector3 forward = Vector3.ProjectOnPlane(targetData.Forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.forward;
        }

        // プレイヤーからの相対位置
        _countdownCameraOffset = -forward * _countdownCameraDistance + Vector3.up * _countdownCameraHeight;

        // カメラ位置
        Vector3 cameraPosition = targetData.Position + _countdownCameraOffset;

        // 注視点
        Vector3 lookTarget = targetData.Position + Vector3.up * _countdownLookHeight;

        // カメラ回転
        Quaternion cameraRotation = Quaternion.LookRotation(lookTarget - cameraPosition, Vector3.up);

        CameraPose pose = new CameraPose
        {
            Position = cameraPosition,
            Rotation = cameraRotation,
            Fov = _countdownCameraFov
        };

        Debug.Log("[Debug]fov: " + pose.Fov);

        _controller.CameraController.SetExternalPose(pose);
    }

    // --------------------------------------------------
    // ----- Launch -----
    // --------------------------------------------------
    private void EnterLaunch()
    {
        // スタート表示
        _controller.CountdownText.SetText("START!");

        // 計測開始
        _controller.Timer.StartTimer();

        // 飛び出し方向
        Vector3 forward = _controller.Player.transform.forward;
        forward.y = 0.0f;
        forward.Normalize();

        // 飛び出し初速度
        Vector3 launchVelocity = forward * _launchForwardSpeed + Vector3.up * _launchUpwardSpeed;

        _controller.Player.Movement.SetVelocity(launchVelocity);

        // カメラ補間開始
        InitializeLaunchCamera();

        // TODO : 飛び降りアニメーション

        // TODO : カメラ補間開始
    }
    private void UpdateLaunch()
    {
        float dt = Time.deltaTime;

        // 重力による加速
        _controller.Player.Movement.ApplyImpulse(Vector3.down * _launchGravity * dt);

        // 座標移動
        Vector3 displacement = _controller.Player.Movement.GetDisplacement(dt);
        _controller.Player.Movement.ApplyMovement(displacement);

        // カメラ補間
        UpdateLaunchCamera();

        // 飛び降り演出終了
        if (_elapsedTime >= _launchDuration)
        {
            FinishLaunchCamera();
            _controller.StateMachine.ChangeState(LevelScene_StateMachine.StateType.Racing);
        }
    }
    private void InitializeLaunchCamera()
    {
        CameraPose pose = _controller.CameraController.GetCurrentPose();

        _launchStartCameraRotation = pose.Rotation;
        _launchStartCameraFov = pose.Fov;
    }
    private void UpdateLaunchCamera()
    {
        // ----- Blend Ratio -----
        float t = _launchDuration > 0.0f ? Mathf.Clamp01(_elapsedTime / _launchDuration) : 1.0f;
        t = Mathf.SmoothStep(0.0f, 1.0f, t);

        // ----- Target Data -----
        CameraTargetData targetData = _controller.Player.GetCameraTargetData();

        // ----- Follow Pose -----
        CameraPose followPose = _controller.CameraController.CalculateFollowPose();

        // ----- Position -----
        Vector3 followOffset = followPose.Position - targetData.Position;
        Vector3 cameraOffset = Vector3.Slerp(_countdownCameraOffset, followOffset, t);
        Vector3 cameraPosition = targetData.Position + cameraOffset;

        // ----- Rotation -----
        Quaternion cameraRotation = Quaternion.Slerp(_launchStartCameraRotation, followPose.Rotation, t);

        // ----- FOV -----
        float cameraFov = Mathf.Lerp(_launchStartCameraFov, followPose.Fov, t);

        // ----- Apply -----
        CameraPose pose = new CameraPose
        {
            Position = cameraPosition,
            Rotation = cameraRotation,
            Fov = cameraFov
        };

        _controller.CameraController.SetExternalPose(pose);
    }
    private void FinishLaunchCamera()
    {
        _controller.CameraController.SetControlMode(CameraControlMode.Follow);
    }


}
