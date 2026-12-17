/*
    PlayerState_FreeFall
    20261004  hanaue sho
 */
using UnityEngine;

public class PlayerState_FreeFall : PlayerState_Base
{
    // --------------------------------------------------
    // ----- ControlData -----
    // --------------------------------------------------
    private readonly PlayerMovement_ControlData _controlData;

    // --------------------------------------------------
    // ----- Constructor -----
    // --------------------------------------------------
    public PlayerState_FreeFall(Player_CharacterController controller, PlayerMovement_ControlData controlData) : base(controller)
    {
        _controlData = controlData;
    }

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter() { }
    public override void Update()
    {
        // ----- 再接触壁の計測 -----
        _controller.StateMachine.StateWallSide.UpdateReentryBlock(Time.deltaTime);

        // ----- 入力を取得 -----
        Vector2 moveInput = _controller.InputHandler.MoveInput;
        float postureInput = _controller.InputHandler.PoseInput;
        float rotateInput = _controller.InputHandler.RotateInput;

        // ----- 速度更新 -----
        _controller.Movement.UpdateVelocity(moveInput, postureInput, _controlData,  Time.deltaTime);
        _controller.Movement.RotateYaw(rotateInput, _controlData, Time.deltaTime);
        _controller.CollisionDetector.ResolvePenetration();

        // ----- 移動予定量 -----
        Vector3 displace = _controller.Movement.GetDisplacement(Time.deltaTime);

        // ----- 衝突判定 -----
        if (_controller.CollisionDetector.CheckCollision(displace, out PlayerImpactInfo impactInfo))
        {
            // ----- NearMiss -----
            if (impactInfo.ImpactType == PlayerImpactType.Top ||
                impactInfo.ImpactType == PlayerImpactType.TopEdge ||
                impactInfo.ImpactType == PlayerImpactType.TopEdgeGraze)
            {
                PlayerState_NearMiss nearMissState = _controller.StateMachine.StateNearMiss;

                if (nearMissState.CanEnter(impactInfo, displace, out PlayerImpactInfo nearMissImpactInfo, out Vector3 approachDisplacement, out Vector3 escapeDisplacement))
                {
                    nearMissState.SetImpactInfo(nearMissImpactInfo, approachDisplacement, escapeDisplacement);

                    _controller.StateMachine.ChangeState(nearMissState);
                    return;
                }
            }

            // ----- BarrierSlop -----
            if (impactInfo.ImpactType == PlayerImpactType.BarrierSlope)
            {
                SlideOnBarrierSlope(impactInfo, displace, postureInput, moveInput);
                return;
            }

            // ----- TopEdgeGraze -----
            if (impactInfo.ImpactType == PlayerImpactType.TopEdgeGraze)
            {
                // 障害物の外側へ抜けるための補正量
                Vector3 correction = _controller.CollisionDetector.CalculateTopEdgeGrazeCorrection(impactInfo, displace);

                // 移動予定量に補正を加える
                Vector3 correctedDisplacement = displace + correction;

                // 速度を変更せずに移動
                _controller.Movement.ApplyMovement(correctedDisplacement);
                return;
            }

            // ----- Side → WallSide -----
            if (impactInfo.ImpactType == PlayerImpactType.Side || impactInfo.ImpactType == PlayerImpactType.BarrierSide)
            {
                PlayerState_WallSide wallSideState = _controller.StateMachine.StateWallSide;

                if (wallSideState.CanEnter(impactInfo) && wallSideState.CheckWallInput(impactInfo.Normal))
                {
                    _controller.Movement.CancelBoost();

                    wallSideState.SetImpactInfo(impactInfo);
                    _controller.StateMachine.ChangeState(wallSideState);
                    return;
                }
            }

            // ----- Damage -----
            _controller.Movement.CancelBoost();

            // イベント発火
            _controller.NotifyObstacleCollision(impactInfo.ImpactType);

            _controller.StateMachine.StateDamage.SetImpactInfo(impactInfo);
            _controller.StateMachine.ChangeState(_controller.StateMachine.StateDamage);
            
            return;
        }

        // WallSide 判定
        if (_controller.CollisionDetector.TryGetWallSideCandidate(out PlayerImpactInfo wallImpactInfo))
        {
            PlayerState_WallSide wallSideState = _controller.StateMachine.StateWallSide;

            if (wallSideState.CanEnter(wallImpactInfo) && wallSideState.CheckWallInput(wallImpactInfo.Normal))
            {
                // 壁面情報を渡す
                wallSideState.SetImpactInfo(wallImpactInfo);

                // WallSideへ遷移
                _controller.StateMachine.ChangeState(wallSideState);
                return;
            }
        }


        // ----- 通常移動 -----
        _controller.Movement.ApplyMovement(displace);

        // ----- Animation -----
        _controller.Animation.RotateTo(postureInput);
        _controller.Animation.TiltTo(-moveInput.x);
        _controller.Animation.SetPose(postureInput);
    }
    public override void Exit() { }


    // ==================================================
    // ----- Slide On Barrier Slope -----
    // ==================================================
    private void SlideOnBarrierSlope(PlayerImpactInfo impactInfo, Vector3 displacement, float postureInput, Vector2 moveInput)
    {
        // ----- 衝突法線 -----
        Vector3 normal = impactInfo.Normal.normalized;

        // ----- 斜面に沿った移動量 -----
        Vector3 slideDisplacement = Vector3.ProjectOnPlane(displacement, normal);

        // ----- 移動 -----
        _controller.Movement.ApplyMovement(slideDisplacement);

        // ----- Animation -----
        _controller.Animation.RotateTo(postureInput);
        _controller.Animation.TiltTo(-moveInput.x);
        _controller.Animation.SetPose(postureInput);
    }

}
