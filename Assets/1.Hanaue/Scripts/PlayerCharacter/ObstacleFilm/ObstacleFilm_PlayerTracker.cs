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
    }
    private void OnDisable()
    {
        Shader.SetGlobalFloat(PlayerValidID, 0.0f);
    }
}