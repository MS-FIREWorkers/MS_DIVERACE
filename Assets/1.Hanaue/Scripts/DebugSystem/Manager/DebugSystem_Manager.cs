/*
    DebugSystem_Manager
    20261205  hanaue sho
    本番用のデバッグシステムを管理するスクリプト
    基本的に DebugSystem => PlayerCharacter の方向
 */
using UnityEngine;
using UnityEngine.SceneManagement;

public class DebugSystem_Manager : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Switch -----
    // --------------------------------------------------
    [SerializeField] private bool _isActive = false;

    // --------------------------------------------------
    // ----- DebugSystem -----
    // --------------------------------------------------
    private DebugSystem_PlayerCharacter _debugsystemPlayerCharacter;

    // --------------------------------------------------
    // ----- Property -----
    // --------------------------------------------------
    private Player_CharacterController _characterController;
    [SerializeField] private Canvas _debugCanvas;

    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        _debugsystemPlayerCharacter = GetComponent<DebugSystem_PlayerCharacter>();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // --------------------------------------------------
    // ----- OnSceneLoaded -----
    // --------------------------------------------------
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // プレイヤーキャラクターを探す
        if (_characterController == null)
        {
            _characterController = FindAnyObjectByType<Player_CharacterController>();
            _debugsystemPlayerCharacter?.SetParameterData();
        }
    }




}
