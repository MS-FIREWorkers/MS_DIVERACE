/*
    PlayerState_Damage
    20261010  hanaue sho
    障害物に触れたステート
 */
using UnityEngine;

public class PlayerState_Damage : PlayerState_Base
{
    // --------------------------------------------------
    // ----- ControlData -----
    // --------------------------------------------------
    private readonly PlayerMovement_ControlData _controlData;

    // --------------------------------------------------
    // ----- PlayerImpactInfo -----
    // --------------------------------------------------
    private PlayerImpactInfo _impactInfo;

    // --------------------------------------------------
    // ----- ElapsedTime Propaty -----
    // --------------------------------------------------
    private float _elapsedTime = 0.0f;
    private float _damageDuration = 0.5f;

    // --------------------------------------------------
    // ----- AdditionalVelocity Propaty -----
    // --------------------------------------------------
    private Vector3 _additionalVelocity = Vector3.zero;

    // --------------------------------------------------
    // ----- DamageRotate Parameters -----
    // --------------------------------------------------
    private float _topDamageRotationSpeedMultiplier = 2.0f;

    // --------------------------------------------------
    // ----- Collision Ignore Parameter -----
    // --------------------------------------------------
    private Vector3 _impactColliderPosition;
    private Quaternion _impactColliderRotation;
    private readonly float _colliderMoveThreshold = 0.001f;
    private readonly float _colliderRotateThreshold = 0.01f;

    // --------------------------------------------------
    // ----- Constructor -----
    // --------------------------------------------------
    public PlayerState_Damage(Player_CharacterController controller, PlayerMovement_ControlData controlData) : base(controller)
    {
        _controlData = controlData;
    }

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter()
    {
        // 初期化
        _elapsedTime = 0.0f;
        // 速度を与える
        switch (_impactInfo.ImpactType)
        {
            case PlayerImpactType.Top:
                //Debug.Log("Top");
                CalculateVelocityOnTop();
                _controller.Animation.PlayTopDamage();
                break;
            case PlayerImpactType.TopEdge:
                //Debug.Log("TopEdge");
                CalculateVelocityOnTopEdge();
                break;
            case PlayerImpactType.Side:
            case PlayerImpactType.BarrierSide:
                //Debug.Log("Side");
                CalculateVelocityOnSide();
                _controller.Animation.PlaySideDamage(_impactInfo.Normal);
                break;
        }

        // 追加速度を適用
        _controller.Movement.ApplyImpulse(_additionalVelocity);
        // 次回の衝突に持ち越さない
        _additionalVelocity = Vector3.zero;
    }
    public override void Update() 
    {
        // ----- 時間計測 -----
        _elapsedTime += Time.deltaTime;

        // ----- 衝突除外対象 -----
        Collider ignoreCollider = GetIgnoreCollider();

        // ----- 入力を取得 -----
        Vector2 moveInput = _controller.InputHandler.MoveInput;
        float postureInput = _controller.InputHandler.PoseInput;
        float rotateInput = _controller.InputHandler.RotateInput;

        // ----- 速度更新 -----
        _controller.Movement.UpdateVelocity(moveInput, postureInput, _controlData, Time.deltaTime);
        _controller.Movement.RotateYaw(rotateInput, _controlData, Time.deltaTime);
        _controller.CollisionDetector.ResolvePenetration(ignoreCollider);

        // ----- 移動予定量 -----
        Vector3 displace = _controller.Movement.GetDisplacement(Time.deltaTime);

        // ----- 衝突判定 -----
        if (_controller.CollisionDetector.CheckCollision(displace, out PlayerImpactInfo impactInfo, ignoreCollider))
        {
            // イベント発火
            _controller.NotifyObstacleCollision(impactInfo.ImpactType);

            // ----- BarrierSlope -----
            if (impactInfo.ImpactType == PlayerImpactType.BarrierSlope)
            {
                Vector3 normal = impactInfo.Normal.normalized;
                Vector3 slideDisplacement = Vector3.ProjectOnPlane(displace, normal);

                _controller.Movement.ApplyMovement(slideDisplacement);

                _controller.Animation.RotateTo(postureInput);
                _controller.Animation.TiltTo(-moveInput.x);
                _controller.Animation.SetPose(postureInput);

                CheckDamageExit();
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

            // 通常の衝突処理
            _controller.StateMachine.StateDamage.SetImpactInfo(impactInfo);
            _controller.StateMachine.ChangeState(_controller.StateMachine.StateDamage);
            return;
        }

        // ----- 通常移動 -----
        _controller.Movement.ApplyMovement(displace);

        // ----- Animation -----
        UpdateAnimation(postureInput, moveInput);

        // ----- Damage終了判定 -----
        CheckDamageExit();
    }
    public override void Exit() { }


    // --------------------------------------------------
    // ----- Setter -----
    // --------------------------------------------------
    public void SetImpactInfo(PlayerImpactInfo impactInfo)
    {
        SetImpactInfo(impactInfo, new Vector3(0, 0, 0));
    }
    public void SetImpactInfo(PlayerImpactInfo impactInfo, Vector3 additionalVelocity)
    {
        _impactInfo = impactInfo;
        _additionalVelocity = additionalVelocity;

        // 衝突時の障害物の座標を保存
        if (impactInfo.Collider != null)
        {
            _impactColliderPosition = impactInfo.Collider.transform.position;
            _impactColliderRotation = impactInfo.Collider.transform.rotation;
        }
    }

    // --------------------------------------------------
    // ----- CalculateVelocity -----
    // --------------------------------------------------
    private void CalculateVelocityOnTop()
    {
        // 真上へ返すだけ
        _controller.Movement.SetVelocity(new Vector3(0.0f, 40.0f, 0.0f));
    }
    private void CalculateVelocityOnTopEdge()
    {
        // ----- Parameter -----
        float upwardSpeed = 5.0f;
        float outwardSpeed = 12.0f;

        // ----- 現在速度 -----
        Vector3 currentVelocity = _controller.Movement.CurrentVelocity;

        // ----- 水平速度 -----
        Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0.0f, currentVelocity.z);

        // ----- 外向き速度を加算 -----
        Vector3 outwardVelocity = _impactInfo.EdgeDirection * outwardSpeed;

        horizontalVelocity += outwardVelocity;

        // ----- 垂直速度 -----
        float verticalVelocity = upwardSpeed;

        // ----- 速度を設定 -----
        Vector3 newVelocity = new Vector3(horizontalVelocity.x, verticalVelocity, horizontalVelocity.z);

        _controller.Movement.SetVelocity(newVelocity);
    }
    private void CalculateVelocityOnSide()
    {
        // ----- Parameter -----
        float minReflectionSpeed = 8.0f;

        // 衝突のNormal方向を軸に、現在速度を回転
        Vector3 currentVelocity = _controller.Movement.CurrentVelocity;

        // 水平速度だけ取り出す
        Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0.0f, currentVelocity.z);

        // 法線を水平化
        Vector3 horizontalNormal = _impactInfo.Normal;
        horizontalNormal.y = 0.0f;
        if (horizontalNormal.sqrMagnitude > Mathf.Epsilon)
        {
            horizontalNormal.Normalize();
        }

        // 法線を基準に水平速度を反射
        Vector3 reflectionHorizontalVelocity = horizontalVelocity;
        // 障害物に向かっている場合のみ反射
        if (Vector3.Dot(horizontalVelocity, horizontalNormal) < 0.0f)
        {
            reflectionHorizontalVelocity = Vector3.Reflect(horizontalVelocity, horizontalNormal);
        }

        // ----- 最低反発速度の保証 -----
        float reflectionSpeed = Vector3.Dot(reflectionHorizontalVelocity, horizontalNormal);
        if (reflectionSpeed < minReflectionSpeed)
        {
            reflectionHorizontalVelocity += horizontalNormal * (minReflectionSpeed - reflectionSpeed);
        }

        // 垂直速度は減衰
        float verticalVelocity = currentVelocity.y * 0.5f;

        // 合成
        Vector3 reflectedVelocity = new Vector3(reflectionHorizontalVelocity.x, verticalVelocity, reflectionHorizontalVelocity.z);

        _controller.Movement.SetVelocity(reflectedVelocity);
    }

    // --------------------------------------------------
    // ----- UpdateTime -----
    // --------------------------------------------------
    private void UpdateDamageTime(float deltaTime)
    {
        _elapsedTime += deltaTime;
        if (_elapsedTime > _damageDuration)
        {
            _controller.StateMachine.ChangeState(_controller.StateMachine.StateFreeFall);
        }
    }

    private void UpdateAnimation(float postureInput, Vector2 moveInput)
    {
        if (_impactInfo.ImpactType == PlayerImpactType.Top)
        {
            _controller.Animation.RotateTo(0.0f, _topDamageRotationSpeedMultiplier);
            _controller.Animation.TiltTo(0.0f);
            _controller.Animation.SetPose(0.0f);
        }
        else
        {
            _controller.Animation.RotateTo(postureInput);
            _controller.Animation.TiltTo(-moveInput.x);
            _controller.Animation.SetPose(postureInput);
        }
    }

    // --------------------------------------------------
    // ----- Check Damage Exit -----
    // --------------------------------------------------
    private void CheckDamageExit()
    {
        // ダメージ時間が経過していない
        if (_elapsedTime < _damageDuration)
        {
            return;
        }

        // 衝突した障害物とまだ重なっている
        if (_controller.CollisionDetector.IsOverlapping(GetIgnoreCollider()))
        {
            return;
        }

        // FreeFallへ遷移
        _controller.StateMachine.ChangeState(_controller.StateMachine.StateFreeFall);
    }

    // --------------------------------------------------
    // ----- Get Ignore Collider -----
    // --------------------------------------------------
    private Collider GetIgnoreCollider()
    {
        Collider target = _impactInfo.Collider;
        if (target == null)
        {
            return null;
        }

        // バリアは無視しない
        if (_impactInfo.ImpactType == PlayerImpactType.BarrierSide ||
            _impactInfo.ImpactType == PlayerImpactType.BarrierSlope)
        {
            return null;
        }

        // ----- 座標変化の確認 -----
        Vector3 positionDifference = target.transform.position - _impactColliderPosition;
        bool hasMoved = positionDifference.sqrMagnitude > _colliderMoveThreshold * _colliderMoveThreshold;

        // ----- 回転変化の確認 -----
        float rotationDifference = Quaternion.Angle(_impactColliderRotation, target.transform.rotation);
        bool hasRotated = rotationDifference > _colliderRotateThreshold;

        // 座標・回転のどちらも変化していない場合は除外しない
        if (!hasMoved && !hasRotated)
        {
            return null;
        }

        // 座標が変化している場合は除外
        return target;
    }
}
