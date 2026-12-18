/*
    Obstacle_SpawnerActivation.cs
    20261218  hanaue sho
    プレイヤーの高度に応じてSpawnerを起動・停止
*/

using UnityEngine;

public class Obstacle_SpawnerActivation : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Player -----
    // --------------------------------------------------
    [Header("Player")]
    [SerializeField] private Transform _player;

    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    [Header("Parameters")]
    [Tooltip("プレイヤーが何m上まで近づいたら起動するか")]
    [SerializeField] private float _startDistance = 100.0f;

    [Tooltip("プレイヤーが何m下まで通過したら停止するか")]
    [SerializeField] private float _stopDistance = 30.0f;

    // --------------------------------------------------
    // ----- Runtime -----
    // --------------------------------------------------
    private Obstacle_Spwaner[] _spawners;

    private bool _isStarted;
    private bool _isFinished;

    // --------------------------------------------------
    // ----- Unity Events -----
    // --------------------------------------------------
    private void Awake()
    {
        // プレイヤーを取得
        Player_CharacterController player = FindAnyObjectByType<Player_CharacterController>();
        if (player == null)
        {
            Debug.LogError("Player_CharacterController が見つかりません。", this);
            enabled = false;
            return;
        }
        _player = player.transform;

        // 子階層のSpawnerをすべて取得
        _spawners = GetComponentsInChildren<Obstacle_Spwaner>(true);

        // 初期状態は停止
        SetSpawnersActive(false);
    }

    private void Update()
    {
        if (_player == null || _isFinished)
        {
            return;
        }

        // プレイヤーとパターン中心の高度差
        float distanceY = _player.position.y - transform.position.y;

        // 終了判定
        if (distanceY < -_stopDistance)
        {
            SetSpawnersActive(false);

            _isFinished = true;
            enabled = false;
            return;
        }

        // 起動判定
        if (!_isStarted && distanceY <= _startDistance)
        {
            SetSpawnersActive(true);

            _isStarted = true;
        }
    }

    // --------------------------------------------------
    // ----- Spawner -----
    // --------------------------------------------------
    private void SetSpawnersActive(bool active)
    {
        if (_spawners == null)
        {
            return;
        }

        foreach (Obstacle_Spwaner spawner in _spawners)
        {
            if (spawner != null)
            {
                spawner.enabled = active;
            }
        }
    }
}