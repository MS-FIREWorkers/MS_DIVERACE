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
        PreCountdown,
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
    private float _launchDuration = 1.0f;       // 飛び降り時間
    private float _launchForwardSpeed = 1.0f;   // 飛び降り前初速度
    private float _launchUpwardSpeed = 5.0f;    // 飛び降り上初速度
    private float _launchGravity = 50.0f;       // 飛び降り重力加速度

    // --------------------------------------------------
    // ----- Camera Runtime -----
    // --------------------------------------------------
    private Vector3 _countdownCameraOffset;
    private Quaternion _launchStartCameraRotation;
    private float _launchStartCameraFov;

    // --------------------------------------------------
    // ----- RaceSignal -----
    // --------------------------------------------------
    private RaceSignal_Controller _raceSignalController;
    private int _lastCountdown = -1;

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter() 
    {
        Debug.Log("Countdown Start");

        // シグナル取得
        _raceSignalController = Object.FindFirstObjectByType<RaceSignal_Controller>();

        // カウントダウン処理開始
        ChangePhase(CountdownPhase.PreCountdown);
    }
    public override void Update() 
    {
        _elapsedTime += Time.deltaTime;

        switch (_currentPhase)
        {
            case CountdownPhase.PreCountdown:
                UpdatePreCountdown();
                break;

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
        _controller.CutIn_03.Stop();
        _controller.CutIn_02.Stop();
        _controller.CutIn_01.Stop();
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
            case CountdownPhase.PreCountdown:
                EnterPreCountdown();
                break;

            case CountdownPhase.Countdown:
                EnterCountdown();
                break;

            case CountdownPhase.Launch:
                EnterLaunch();
                break;
        }
    }

    // --------------------------------------------------
    // ----- PreCountdown -----
    // --------------------------------------------------
    private void EnterPreCountdown()
    {
        // プレイヤーの通常制御を停止
        _controller.Player.PausePlay();
        _controller.Player.Movement.SetVelocity(Vector3.zero);
        _controller.Player.Movement.CancelBoost();

        // タイマー初期化
        _controller.Timer.ResetTimer();

        // カウントダウン非表示
        _lastCountdown = -1;
        StopCountdownCutIns();

        // シグナル初期化
        _raceSignalController?.ResetSignals();

        // カメラ初期化
        InitializeCountdownCamera();

        // TODO : 待機アニメーション
    }
    private void UpdatePreCountdown()
    {
        if (_elapsedTime >= _preCountdownDuration)
        {
            ChangePhase(CountdownPhase.Countdown);
        }
    }

    // --------------------------------------------------
    // ----- Countdown -----
    // --------------------------------------------------
    private void EnterCountdown()
    {
        // カウントダウン表示
        PlayCountdownCutIn(Mathf.CeilToInt(_countdownDuration));

        // シグナルアニメーション開始
        _raceSignalController?.StartCountdown(_countdownDuration);
    }
    private void UpdateCountdown()
    {
        if (_elapsedTime >= _countdownDuration)
        {
            ChangePhase(CountdownPhase.Launch);
            return;
        }

        // 残り時間を整数に変換
        int count = Mathf.CeilToInt(_countdownDuration - _elapsedTime);    
        
        // カウントが変化した場合のみ再生
        if (count != _lastCountdown)
        {
            PlayCountdownCutIn(count);
        }
    }
    private void InitializeCountdownCamera()
    {
        _controller.CameraController.SetControlMode(CameraControlMode.External);

        CameraTargetData targetData = _controller.Player.GetCameraTargetData();

        CameraPose pose = _controller.CalculateCountdownCameraPose();

        // 飛び降り時のカメラ補間用
        _countdownCameraOffset = pose.Position - targetData.Position;

        _controller.CameraController.SetExternalPose(pose);
    }

    // --------------------------------------------------
    // ----- Launch -----
    // --------------------------------------------------
    private void EnterLaunch()
    {
        // スタート表示
        StopCountdownCutIns();
        _controller.CutIn_Go.Play();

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

    // --------------------------------------------------
    // ----- CutIn -----
    // --------------------------------------------------
    private void PlayCountdownCutIn(int count)
    {
        StopCountdownCutIns();

        _lastCountdown = count;

        switch (count)
        {
            case 3:
                _controller.CutIn_03.Play();
                break;
            case 2:
                _controller.CutIn_02.Play();
                break;
            case 1:
                _controller.CutIn_01.Play();
                break;
        }
    }
    private void StopCountdownCutIns()
    {
        _controller.CutIn_03.Stop();
        _controller.CutIn_02.Stop();
        _controller.CutIn_01.Stop();
        _controller.CutIn_Go.Stop();
    }
}
