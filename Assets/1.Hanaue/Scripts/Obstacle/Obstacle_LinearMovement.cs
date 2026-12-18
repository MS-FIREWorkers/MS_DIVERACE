/*
    Debug_LinearMovement.cs
    20261218  hanaue sho
    直線移動・往復移動
*/

using UnityEngine;

public class Obstacle_LinearMovement : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    public enum MovementMode
    {
        Linear,
        PingPong
    }
    [Header("Movement")]
    [SerializeField] private MovementMode _mode = MovementMode.PingPong;
    [Tooltip("ワールド座標基準の移動方向")]
    [SerializeField] private Vector3 _direction = Vector3.right;
    [Tooltip("移動速度 (m/s)")]
    [SerializeField] private float _speed = 5.0f;
    [Tooltip("初期位置から片方向への最大移動距離 (m)")]
    [SerializeField] private float _distance = 10.0f;

    // --------------------------------------------------
    // ----- Runtime -----
    // --------------------------------------------------
    private Vector3 _startPosition;
    private float _currentDistance;
    private int _moveSign = 1;


    // --------------------------------------------------
    // ----- Unity Events -----
    // --------------------------------------------------
    private void Start()
    {
        _startPosition = transform.position;
        _direction = _direction.normalized;
    }
    private void Update()
    {
        float moveDistance = _speed * Time.deltaTime;

        switch (_mode)
        {
            case MovementMode.Linear:
                transform.position += _direction * moveDistance;
                break;

            case MovementMode.PingPong:
                UpdatePingPong(moveDistance);
                break;
        }
    }

    // --------------------------------------------------
    // ----- PingPong -----
    // --------------------------------------------------
    private void UpdatePingPong(float moveDistance)
    {
        if (_distance <= 0.0f)
        {
            return;
        }

        _currentDistance += moveDistance * _moveSign;

        if (_currentDistance >= _distance)
        {
            _currentDistance = _distance;
            _moveSign = -1;
        }
        else if (_currentDistance <= 0.0f)
        {
            _currentDistance = 0.0f;
            _moveSign = 1;
        }

        transform.position = _startPosition + _direction * _currentDistance;
    }

    // --------------------------------------------------
    // ----- Setup -----
    // --------------------------------------------------
    public void SetupPingPong(Vector3 direction, float speed, float distance)
    {
        _mode = MovementMode.PingPong;
        _direction = direction.normalized;
        _speed = speed;
        _distance = distance;
    }
    public void SetupLinear(Vector3 direction, float speed)
    {
        _mode = MovementMode.Linear;
        _direction = direction.normalized;
        _speed = speed;
    }

    // --------------------------------------------------
    // ----- Gizmos -----
    // --------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        if (_mode != MovementMode.PingPong)
        {
            return;
        }

        Vector3 direction = _direction.normalized;
        Vector3 start = Application.isPlaying ? _startPosition : transform.position;
        Vector3 end = start + direction * _distance;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(start, 0.3f);
        Gizmos.DrawWireSphere(end, 0.3f);
    }
}