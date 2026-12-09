/*
    ObstacleFilm_PlayerTracker
    20261115  hanaue sho
 */
using UnityEngine;
using UnityEngine.InputSystem.XR;

public class ObstacleFilm_PlayerTracker : MonoBehaviour
{
    // --------------------------------------------------
    // ----- CharacterController -----
    // --------------------------------------------------
    private Player_CharacterController _characterController;

    // ==================================================
    // ----- Shader Properties -----
    // ==================================================
    private static readonly int PlayerPositionID = Shader.PropertyToID("_PlayerPositionWS");
    private static readonly int PlayerValidID = Shader.PropertyToID("_PlayerPositionValid");
    private static readonly int PlayerRightID = Shader.PropertyToID("_PlayerRightWS");
    private static readonly int PlayerPostureID = Shader.PropertyToID("_PlayerPosture");

    // ----- Player Collider -----
    private static readonly int PlayerColliderCenterID = Shader.PropertyToID("_PlayerColliderCenterWS");
    private static readonly int PlayerColliderHalfSizeID = Shader.PropertyToID("_PlayerColliderHalfSize");
    private static readonly int PlayerColliderRightID = Shader.PropertyToID("_PlayerColliderRightWS");
    private static readonly int PlayerColliderUpID = Shader.PropertyToID("_PlayerColliderUpWS");
    private static readonly int PlayerColliderForwardID = Shader.PropertyToID("_PlayerColliderForwardWS");

    // ----- NearMiss -----
    private static readonly int PlayerNearMissMarginID = Shader.PropertyToID("_PlayerNearMissMargin");

    // ==================================================
    // ----- Unity Events -----
    // ==================================================
    private void Awake()
    {
        _characterController = GetComponent<Player_CharacterController>();
    }
    private void LateUpdate()
    {
        // プレイヤーの位置を送る
        Shader.SetGlobalVector(PlayerPositionID, transform.position);
        Shader.SetGlobalFloat(PlayerValidID, 1.0f);

        // プレイヤーの右方向（ワールド座標）
        Shader.SetGlobalVector(PlayerRightID, transform.right);

        // 現在の姿勢入力（0=水平、1=鉛直）
        Shader.SetGlobalFloat(PlayerPostureID, _characterController.InputHandler.PoseInput);

        // ----- Player Collider -----
        UpdateColliderData();

        // ----- NearMiss -----
        UpdateNearMissData();
    }
    private void OnDisable()
    {
        Shader.SetGlobalFloat(PlayerValidID, 0.0f);
    }

    // --------------------------------------------------
    // ----- Update Collider Data -----
    // --------------------------------------------------
    private void UpdateColliderData()
    {
        BoxCollider box = _characterController.CollisionDetector.PlayerBoxCollider;

        Transform colliderTransform = box.transform;

        // ----- Collider Center -----
        Vector3 center = colliderTransform.TransformPoint(box.center);

        // ----- Collider HalfSize -----
        Vector3 scale = colliderTransform.lossyScale;
        Vector3 absScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));

        Vector3 halfSize = Vector3.Scale(box.size * 0.5f, absScale);

        // ----- Collider Direction -----
        Quaternion rotation = colliderTransform.rotation;

        Vector3 right = rotation * Vector3.right;
        Vector3 up = rotation * Vector3.up;
        Vector3 forward = rotation * Vector3.forward;

        // ----- Shader -----
        Shader.SetGlobalVector(PlayerColliderCenterID, center);
        Shader.SetGlobalVector(PlayerColliderHalfSizeID, halfSize);

        Shader.SetGlobalVector(PlayerColliderRightID, right);
        Shader.SetGlobalVector(PlayerColliderUpID, up);
        Shader.SetGlobalVector(PlayerColliderForwardID, forward);
    }
    // --------------------------------------------------
    // ----- Update NearMiss Data -----
    // --------------------------------------------------
    private void UpdateNearMissData()
    {
        // ----- 落下速度 -----
        float fallSpeed = Mathf.Max(0.0f, -_characterController.Movement.CurrentVelocity.y);

        // ----- NearMiss許容距離 -----
        float margin = _characterController.CollisionDetector.GetNearMissAllowedMargin(fallSpeed);

        // ----- Shader -----
        Shader.SetGlobalFloat(PlayerNearMissMarginID, margin);
    }

}