/*
    Obstacle_Spwaner.cs
    20261218  hanaue sho
    一定間隔でプレファブを生成
    射出遅延・回転射出・バースト射出に対応
*/

using UnityEngine;

public class Obstacle_Spwaner : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    [Header("Spawn")]
    [SerializeField] private GameObject _prefab;
    [SerializeField] private float _interval = 2.0f;
    [SerializeField] private bool _spawnOnStart = true;
    [SerializeField] private bool _parentToSpawner = false;

    // --------------------------------------------------
    // ----- Movement -----
    // --------------------------------------------------
    [Header("Movement")]
    [SerializeField] private bool _configureMovement = false;
    [SerializeField] private Vector3 _direction = Vector3.forward;
    [SerializeField] private float _speed = 5.0f;

    // --------------------------------------------------
    // ----- Destruction -----
    // --------------------------------------------------
    [Header("Destruction")]
    [SerializeField] private bool _autoDestruction = false;
    [SerializeField] private float _lifeTime = 5.0f;

    // --------------------------------------------------
    // ----- Pattern -----
    // --------------------------------------------------
    [Header("Pattern")]
    [Tooltip("-1ならSpawnOnStart設定を使用")]
    [SerializeField] private float _initialDelay = -1.0f;

    [Tooltip("射出方向の回転速度（度/秒）")]
    [SerializeField] private float _rotationSpeed = 0.0f;

    // --------------------------------------------------
    // ----- Burst -----
    // --------------------------------------------------
    [Header("Burst")]
    [SerializeField] private bool _useBurst = false;

    [Tooltip("1回のバーストで射出する数")]
    [SerializeField] private int _burstCount = 4;

    [Tooltip("バースト内の射出間隔（秒）")]
    [SerializeField] private float _burstInterval = 0.5f;

    [Tooltip("最後の射出から次のバーストまでの時間（秒）")]
    [SerializeField] private float _burstPause = 2.0f;

    // --------------------------------------------------
    // ----- Runtime -----
    // --------------------------------------------------
    private float _elapsedTime;
    private float _nextSpawnTime;
    private int _shotsInBurst;

    // --------------------------------------------------
    // ----- Unity Events -----
    // --------------------------------------------------
    private void Start()
    {
        if (_prefab == null ||
            _interval <= 0.0f ||
            (_useBurst && (_burstCount <= 0 || _burstInterval <= 0.0f || _burstPause <= 0.0f)))
        {
            Debug.LogError("Spawn Parameters are invalid.", this);
            enabled = false;
            return;
        }

        _elapsedTime = 0.0f;
        _shotsInBurst = 0;

        // 初回射出時間
        if (_initialDelay >= 0.0f)
        {
            _nextSpawnTime = _initialDelay;
        }
        else
        {
            _nextSpawnTime = _spawnOnStart ? 0.0f : _interval;
        }

        // 即時射出
        if (_nextSpawnTime <= 0.0f)
        {
            Spawn(0.0f);
            AdvanceSpawnTime();
        }
    }

    private void Update()
    {
        _elapsedTime += Time.deltaTime;

        while (_elapsedTime >= _nextSpawnTime)
        {
            Spawn(_nextSpawnTime);
            AdvanceSpawnTime();
        }
    }

    // --------------------------------------------------
    // ----- Setup -----
    // --------------------------------------------------
    public void Setup(GameObject prefab, float interval, Vector3 direction, float speed, float lifeTime)
    {
        _prefab = prefab;
        _interval = interval;

        _configureMovement = true;
        _direction = direction.normalized;
        _speed = speed;

        _parentToSpawner = false;

        _autoDestruction = true;
        _lifeTime = lifeTime;

        _initialDelay = -1.0f;
        _rotationSpeed = 0.0f;

        _useBurst = false;
    }

    public void SetupPattern(GameObject prefab, float interval, Vector3 direction, float speed, float lifeTime, float initialDelay, float rotationSpeed)
    {
        Setup(prefab, interval, direction, speed, lifeTime);

        _initialDelay = Mathf.Max(0.0f, initialDelay);
        _rotationSpeed = rotationSpeed;
    }

    public void SetupBurst(GameObject prefab, Vector3 direction, float speed, float lifeTime, float initialDelay, int burstCount, float burstInterval, float burstPause)
    {
        SetupPattern(prefab, burstInterval, direction, speed, lifeTime, initialDelay, 0.0f);

        _useBurst = true;
        _burstCount = burstCount;
        _burstInterval = burstInterval;
        _burstPause = burstPause;
    }

    // --------------------------------------------------
    // ----- Spawn Timing -----
    // --------------------------------------------------
    private void AdvanceSpawnTime()
    {
        if (!_useBurst)
        {
            _nextSpawnTime += _interval;
            return;
        }

        _shotsInBurst++;

        if (_shotsInBurst >= _burstCount)
        {
            _shotsInBurst = 0;
            _nextSpawnTime += _burstPause;
        }
        else
        {
            _nextSpawnTime += _burstInterval;
        }
    }

    // --------------------------------------------------
    // ----- Spawn -----
    // --------------------------------------------------
    private void Spawn(float spawnTime)
    {
        Transform parent = _parentToSpawner ? transform : null;

        GameObject obstacle = Instantiate(_prefab, transform.position, transform.rotation, parent);

        // 移動処理
        if (_configureMovement)
        {
            Obstacle_LinearMovement movement = obstacle.GetComponent<Obstacle_LinearMovement>();

            if (movement == null)
            {
                movement = obstacle.AddComponent<Obstacle_LinearMovement>();
            }

            // 射出時刻によって方向を回転
            Quaternion rotation = Quaternion.AngleAxis(_rotationSpeed * spawnTime, Vector3.up);
            Vector3 direction = rotation * _direction;

            movement.SetupLinear(direction, _speed);
        }

        // 寿命処理
        if (_autoDestruction)
        {
            Obstacle_SelfDestruction destruction = obstacle.GetComponent<Obstacle_SelfDestruction>();

            if (destruction == null)
            {
                destruction = obstacle.AddComponent<Obstacle_SelfDestruction>();
                destruction.Setup(_lifeTime);
            }
        }
    }
}