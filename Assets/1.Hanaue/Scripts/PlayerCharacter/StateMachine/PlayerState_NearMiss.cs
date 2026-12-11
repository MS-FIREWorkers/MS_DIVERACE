/*
    PlayerState_NearMiss
    ギリギリ回避ステート
    20261208  hanaue sho
*/
using UnityEngine;


public class PlayerState_NearMiss : PlayerState_Base
{
    // --------------------------------------------------
    // ----- Parameter -----
    // --------------------------------------------------
    private float _escapeSpeed = 10.0f;
    private float _additionalFallSpeed = 10.0f;

    // --------------------------------------------------
    // ----- Slow Motion Parameter -----
    // --------------------------------------------------
    private float _slowTimeScale = 0.2f;

    private float _slowInDuration = 0.08f;
    private float _slowHoldDuration = 0.12f;
    private float _slowOutDuration = 0.10f;

    // --------------------------------------------------
    // ----- Slow Motion -----
    // --------------------------------------------------
    private float _slowElapsedTime;
    private float _previousTimeScale;
    private bool _isSlowMotion;

    // --------------------------------------------------
    // ----- Impact Info -----
    // --------------------------------------------------
    private PlayerImpactInfo _impactInfo;
    private Vector3 _approachDisplacement;
    private Vector3 _escapeDisplacement;

    // --------------------------------------------------
    // ----- Escape Position -----
    // --------------------------------------------------
    private Vector3 _targetPosition;

    // --------------------------------------------------
    // ----- Saved Velocity -----
    // --------------------------------------------------
    private Vector3 _savedVelocity;

    // --------------------------------------------------
    // ----- Saved Input -----
    // --------------------------------------------------
    private Vector2 _savedMoveInput;
    private float _savedPostureInput;
    private float _savedRotateInput;

    // --------------------------------------------------
    // ----- Constructor -----
    // --------------------------------------------------
    public PlayerState_NearMiss(Player_CharacterController controller) : base(controller)
    {
    }

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter()
    {
        // ----- 速度を保存 -----
        _savedVelocity = _controller.Movement.CurrentVelocity;

        // ----- 入力を保存 -----
        _savedMoveInput = _controller.InputHandler.MoveInput;
        _savedPostureInput = _controller.InputHandler.PoseInput;
        _savedRotateInput = _controller.InputHandler.RotateInput;

        // ----- 落下停止 -----
        _controller.Movement.SetVelocity(Vector3.zero);

        // ----- 衝突直前まで移動 -----
        _controller.Movement.ApplyMovement(_approachDisplacement);

        // ----- 目標位置を設定 -----
        _targetPosition = _controller.transform.position + _escapeDisplacement;

        // ----- スローモーション開始 -----
        StartSlowMotion();

        // ----- 回避アニメーション -----
        _controller.Animation.PlayNearMissRotation(_impactInfo.EdgeDirection);

        // ----- NearMiss開始イベント -----
        _controller.NotifyNearMissStarted(_impactInfo.EdgeDirection);
    }

    public override void Update()
    {
        Vector3 currentPosition = _controller.transform.position;

        // ----- スローモーション更新 -----
        UpdateSlowMotion();

        // ----- 次の移動先を算出 -----
        Vector3 nextPosition = Vector3.MoveTowards(currentPosition, _targetPosition, _escapeSpeed * Time.deltaTime);

        Vector3 displacement = nextPosition - currentPosition;

        // ----- 回避中の衝突判定 -----
        if (_controller.CollisionDetector.CheckCollision(displacement, out PlayerImpactInfo impactInfo, _impactInfo.Collider))
        {
            OnEscapeFailed(impactInfo);
            return;
        }

        // ----- 位置補正 -----
        _controller.Movement.ApplyMovement(displacement);

        // ----- NearMiss移動量の通知 -----
        Vector3 actualDisplacement = _controller.transform.position - currentPosition;
        _controller.NotifyNearMissMoved(actualDisplacement);


        // ----- 終了判定 -----
        if ((_targetPosition - _controller.transform.position).sqrMagnitude <= 0.000001f)
        {
            // 回避対象とのめり込みを確認
            if (_controller.CollisionDetector.IsOverlapping(_impactInfo.Collider))
            {
                OnEscapeFailed(_impactInfo);
                return;
            }

            OnEscapeSucceeded();
        }
    }

    public override void Exit()
    {
        EndSlowMotion();
    }

    // --------------------------------------------------
    // ----- Escape Succeeded -----
    // --------------------------------------------------
    private void OnEscapeSucceeded()
    {
        // ----- 発動前の速度 -----
        Vector3 velocity = _savedVelocity;

        // ----- 回避方向 -----
        Vector3 escapeDirection = _impactInfo.EdgeDirection;
        escapeDirection.y = 0.0f;
        escapeDirection.Normalize();

        // ----- 障害物に向かう速度成分を除去 -----
        float outwardSpeed = Vector3.Dot(velocity, escapeDirection);
        if (outwardSpeed < 0.0f)
        {
            velocity -= escapeDirection * outwardSpeed;
        }

        // ----- 補正した速度を復元 -----
        _controller.Movement.SetVelocity(velocity);

        // ----- 落下方向への追加速度 -----
        _controller.Movement.ApplyImpulse(Vector3.down * _additionalFallSpeed);

        // ----- NearMiss成功イベント -----
        _controller.NotifyNearMissSucceeded();

        // ----- FreeFallへ遷移 -----
        _controller.StateMachine.ChangeState(_controller.StateMachine.StateFreeFall);
    }

    // --------------------------------------------------
    // ----- Escape Failed -----
    // --------------------------------------------------
    private void OnEscapeFailed(PlayerImpactInfo impactInfo)
    {
        // 発動前の速度を復元
        _controller.Movement.SetVelocity(_savedVelocity);

        _controller.Movement.CancelBoost();

        // DamageStateが対応している衝突種類に変換
        if (impactInfo.ImpactType == PlayerImpactType.TopEdgeGraze)
        {
            impactInfo.ImpactType = PlayerImpactType.TopEdge;
        }
        else if (impactInfo.ImpactType == PlayerImpactType.BarrierSlope)
        {
            impactInfo.ImpactType = PlayerImpactType.Top;
        }

        // 衝突イベント
        _controller.NotifyObstacleCollision(impactInfo.ImpactType);

        // ----- NearMiss失敗イベント -----
        _controller.NotifyNearMissFailed();

        // Damageへ遷移
        _controller.StateMachine.StateDamage.SetImpactInfo(impactInfo);
        _controller.StateMachine.ChangeState(_controller.StateMachine.StateDamage);
    }

    // --------------------------------------------------
    // ----- Can Enter -----
    // --------------------------------------------------
    public bool CanEnter(PlayerImpactInfo impactInfo, Vector3 displacement, out PlayerImpactInfo nearMissImpactInfo, out Vector3 approachDisplacement, out Vector3 escapeDisplacement)
    {
        nearMissImpactInfo = impactInfo;
        approachDisplacement = Vector3.zero;
        escapeDisplacement = Vector3.zero;

        // ----- 現在の落下速度 -----
        float fallSpeed = Mathf.Max(0.0f, -_controller.Movement.CurrentVelocity.y);

        // ----- 速度に応じたNearMiss判定 -----
        if (!_controller.CollisionDetector.TryGetNearMissImpactInfo(impactInfo, displacement, fallSpeed, out nearMissImpactInfo))
        {
            return false;
        }
        // ----- 回避移動量の算出・経路確認 -----
        if (!_controller.CollisionDetector.TryGetNearMissDisplacement(nearMissImpactInfo, displacement, out approachDisplacement, out escapeDisplacement))
        {
            return false;
        }

        return true;
    }

    // --------------------------------------------------
    // ----- Set Impact Info -----
    // --------------------------------------------------
    public void SetImpactInfo(PlayerImpactInfo impactInfo, Vector3 approachDisplacement, Vector3 escapeDisplacement)
    {
        _impactInfo = impactInfo;
        _approachDisplacement = approachDisplacement;
        _escapeDisplacement = escapeDisplacement;
    }

    // --------------------------------------------------
    // ----- Slow Motion -----
    // --------------------------------------------------
    private void StartSlowMotion()
    {
        _previousTimeScale = Time.timeScale;
        _slowElapsedTime = 0.0f;
        _isSlowMotion = true;
    }
    private void UpdateSlowMotion()
    {
        if (!_isSlowMotion)
        {
            return;
        }

        // 時間計測
        _slowElapsedTime += Time.unscaledDeltaTime;

        float slowInEnd = _slowInDuration;
        float slowHoldEnd = slowInEnd + _slowHoldDuration;
        float slowOutEnd = slowHoldEnd + _slowOutDuration;

        // ----- SlowIn -----
        if (_slowElapsedTime < slowInEnd)
        {
            float t = _slowElapsedTime / _slowInDuration;

            Time.timeScale = Mathf.SmoothStep(_previousTimeScale, _slowTimeScale, t);
        }
        // ----- SlowHold -----
        else if (_slowElapsedTime < slowHoldEnd)
        {
            Time.timeScale = _slowTimeScale;
        }
        // ----- SlowOut -----
        else if (_slowElapsedTime < slowOutEnd)
        {
            float t = (_slowElapsedTime - slowHoldEnd) / _slowOutDuration;

            Time.timeScale = Mathf.SmoothStep(_slowTimeScale, _previousTimeScale, t);
        }
        // ----- End -----
        else
        {
            EndSlowMotion();
        }
    }
    private void EndSlowMotion()
    {
        if (!_isSlowMotion)
        {
            return;
        }

        Time.timeScale = _previousTimeScale;
        _isSlowMotion = false;
    }

}