/*
   Move.cs
   Based on ObstacleMovement.cs (2026-10-22)
   Rigidbody-driven object movement with straight ping-pong, waypoints,
   full orbit, semicircle ping-pong, and optional self rotation.
*/
using UnityEngine;
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class Move : MonoBehaviour
{
    public enum MoveMode
    {
        None,
        PingPong,
        Waypoints,
        Orbit,
        Semicircle
    }
    public enum MovePlane { XY, XZ, YZ }
    public enum WaypointSource { LocalOffsets, SceneTransforms }
    public enum WaypointMode { Loop, PingPong, Once }
    // ==================================================
    // Common Settings
    // ==================================================
    [Header("移動方式")]
    [Tooltip("None / 直線往復 / 複数地点 / 円運動 / 半円往復")]
    [SerializeField] private MoveMode _moveMode = MoveMode.PingPong;
    [Tooltip("移動開始までの待機時間（秒）")]
    [Min(0f)]
    [SerializeField] private float _startDelay = 0f;
    [Tooltip("直線移動と経由地点移動の速度（ワールド単位／秒）")]
    [Min(0.01f)]
    [SerializeField] private float _moveSpeed = 5f;
    // ==================================================
    // Straight Ping-Pong
    // ==================================================
    [Header("直線往復移動 / PingPong")]
    [Tooltip("ローカル座標での移動方向")]
    [SerializeField] private Vector3 _moveDirection = Vector3.right;
    [Tooltip("始点からの移動距離")]
    [Min(0f)]
    [SerializeField] private float _moveDistance = 5f;
    [Tooltip("端点でスムーズに折り返す")]
    [SerializeField] private bool _smoothTurn = false;
    // ==================================================
    // Waypoints
    // ==================================================
    [Header("複数地点移動 / Waypoints")]
    [Tooltip("LocalOffsets: 初期位置からの相対座標 / SceneTransforms: シーンの空オブジェクト")]
    [SerializeField] private WaypointSource _waypointSource = WaypointSource.LocalOffsets;
    [Tooltip("開始位置を基準とするローカル相対座標。Sizeを増やして地点を追加")]
    [SerializeField]
    private Vector3[] _waypoints =
    {
       Vector3.zero,
       new Vector3(5f, 0f, 0f),
       new Vector3(5f, 0f, 5f)
   };
    [Tooltip("SceneTransformsモード専用。動く物体の子ではないTransformを指定する")]
    [SerializeField] private Transform[] _waypointTransforms = new Transform[0];
    [Tooltip("Loop: 最後から最初へ / PingPong: 逆順に戻る / Once: 最後で停止")]
    [SerializeField] private WaypointMode _waypointMode = WaypointMode.PingPong;
    [Tooltip("各地点での停止時間（秒）")]
    [Min(0f)]
    [SerializeField] private float _waypointWaitTime = 0f;
    // ==================================================
    // Full Orbit
    // ==================================================
    [Header("円運動 / Orbit")]
    [SerializeField] private MovePlane _orbitPlane = MovePlane.XY;
    [Min(0f)]
    [SerializeField] private float _orbitRadius = 5f;
    [Tooltip("円運動の角速度（度／秒）。負数で逆回転")]
    [SerializeField] private float _orbitSpeed = 90f;
    [Tooltip("円運動の開始角度（度）")]
    [SerializeField] private float _orbitStartAngle = 0f;
    // ==================================================
    // Semicircle Ping-Pong
    // ==================================================
    [Header("半円往復 / Semicircle")]
    [Tooltip("半円を描く平面")]
    [SerializeField] private MovePlane _semicirclePlane = MovePlane.XY;
    [Tooltip("半円の半径。両端点間の距離は直径の2倍")]
    [Min(0f)]
    [SerializeField] private float _semicircleRadius = 5f;
    [Tooltip("角速度（度／秒）。180度進んだら同じ軌道で戻る")]
    [Min(0.01f)]
    [SerializeField] private float _semicircleSpeed = 90f;
    [Tooltip("半円の開始角度。90で縦向きなど方向を調節")]
    [SerializeField] private float _semicircleStartAngle = 0f;
    [Tooltip("半円を描く方向を反転する")]
    [SerializeField] private bool _semicircleReverse = false;
    [Tooltip("半円の両端で滑らかに折り返す")]
    [SerializeField] private bool _semicircleSmoothTurn = false;
    // ==================================================
    // Self Rotation
    // ==================================================
    [Header("自転")]
    [SerializeField] private bool _isRotating = false;
    [Tooltip("ローカル軸ごとの回転速度（度／秒）")]
    [SerializeField] private Vector3 _rotationSpeed = new Vector3(0f, 90f, 0f);
    // ==================================================
    // Runtime
    // ==================================================
    private Rigidbody _rb;
    private Vector3 _startLocalPosition;
    private Quaternion _startLocalRotation;
    private Vector3 _currentLocalPosition;
    private float _elapsedTime;
    private float _delayRemaining;
    private float _waitRemaining;
    private int _targetWaypointIndex;
    private int _waypointDirection = 1;
    private bool _pathFinished;
    private bool _warnedMissingWaypoint;
    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.isKinematic = true;
        _rb.useGravity = false;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _startLocalPosition = transform.localPosition;
        _startLocalRotation = transform.localRotation;
        _currentLocalPosition = _startLocalPosition;
        _delayRemaining = _startDelay;
        if (GetComponentInChildren<Collider>() == null)
            Debug.LogWarning("[Move] Collider not found.", this);
    }
    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (_delayRemaining > 0f)
        {
            _delayRemaining = Mathf.Max(0f, _delayRemaining - dt);
            return;
        }
        _elapsedTime += dt;
        switch (_moveMode)
        {
            case MoveMode.PingPong:
                UpdatePingPong(dt);
                break;
            case MoveMode.Waypoints:
                UpdateWaypoints(dt);
                break;
            case MoveMode.Orbit:
                _currentLocalPosition = _startLocalPosition +
                    GetArcOffset(_orbitPlane, _orbitRadius, _orbitStartAngle,
                        _elapsedTime * _orbitSpeed);
                break;
            case MoveMode.Semicircle:
                UpdateSemicircle();
                break;
        }
        if (_moveMode != MoveMode.None)
            _rb.MovePosition(LocalToWorld(_currentLocalPosition));
        if (_isRotating)
        {
            Quaternion localRotation = _startLocalRotation *
                Quaternion.Euler(_rotationSpeed * _elapsedTime);
            Quaternion worldRotation = transform.parent == null
                ? localRotation
                : transform.parent.rotation * localRotation;
            _rb.MoveRotation(worldRotation);
        }
    }
    private void UpdatePingPong(float dt)
    {
        if (_moveDistance <= 0f || _moveDirection.sqrMagnitude < 0.0001f)
            return;
        // 以實際世界距離換算時間；父物件縮放後速度仍一致
        Vector3 localOffset = _moveDirection.normalized * _moveDistance;
        float worldDistance = Vector3.Distance(
            LocalToWorld(_startLocalPosition),
            LocalToWorld(_startLocalPosition + localOffset));
        if (worldDistance <= 0.0001f)
            return;
        float t = Mathf.PingPong(_elapsedTime * _moveSpeed / worldDistance, 1f);
        if (_smoothTurn)
            t = Mathf.SmoothStep(0f, 1f, t);
        _currentLocalPosition = _startLocalPosition + localOffset * t;
    }
    private void UpdateSemicircle()
    {
        if (_semicircleRadius <= 0f)
            return;
        float sweep = Mathf.PingPong(
            _elapsedTime * _semicircleSpeed, 180f);
        if (_semicircleSmoothTurn)
            sweep = 180f * Mathf.SmoothStep(0f, 1f, sweep / 180f);
        if (_semicircleReverse)
            sweep = -sweep;
        _currentLocalPosition = _startLocalPosition +
            GetArcOffset(_semicirclePlane, _semicircleRadius,
                _semicircleStartAngle, sweep);
    }
    private void UpdateWaypoints(float dt)
    {
        int count = GetWaypointCount();
        if (_pathFinished || count == 0)
            return;
        if (_waitRemaining > 0f)
        {
            _waitRemaining = Mathf.Max(0f, _waitRemaining - dt);
            return;
        }
        if (_targetWaypointIndex < 0 || _targetWaypointIndex >= count)
            _targetWaypointIndex = 0;
        Vector3 targetWorld;
        if (!TryGetWaypointWorld(_targetWaypointIndex, out targetWorld))
        {
            if (!_warnedMissingWaypoint)
            {
                Debug.LogWarning("[Move] Waypoint is null; skipping invalid points.", this);
                _warnedMissingWaypoint = true;
            }
            AdvanceWaypoint(count);
            return;
        }
        Vector3 currentWorld = LocalToWorld(_currentLocalPosition);
        Vector3 nextWorld = Vector3.MoveTowards(
            currentWorld, targetWorld, _moveSpeed * dt);
        _currentLocalPosition = WorldToLocal(nextWorld);
        if ((nextWorld - targetWorld).sqrMagnitude <= 0.000001f)
        {
            _waitRemaining = _waypointWaitTime;
            AdvanceWaypoint(count);
        }
    }
    private void AdvanceWaypoint(int count)
    {
        if (count <= 1)
        {
            _pathFinished = true;
            return;
        }
        switch (_waypointMode)
        {
            case WaypointMode.Loop:
                _targetWaypointIndex = (_targetWaypointIndex + 1) % count;
                break;
            case WaypointMode.PingPong:
                if (_targetWaypointIndex >= count - 1)
                    _waypointDirection = -1;
                else if (_targetWaypointIndex <= 0)
                    _waypointDirection = 1;
                _targetWaypointIndex += _waypointDirection;
                break;
            case WaypointMode.Once:
                if (_targetWaypointIndex >= count - 1)
                    _pathFinished = true;
                else
                    _targetWaypointIndex++;
                break;
        }
    }
    private int GetWaypointCount()
    {
        if (_waypointSource == WaypointSource.SceneTransforms)
            return _waypointTransforms == null ? 0 : _waypointTransforms.Length;
        return _waypoints == null ? 0 : _waypoints.Length;
    }
    private bool TryGetWaypointWorld(int index, out Vector3 point)
    {
        point = LocalToWorld(_startLocalPosition);
        if (index < 0 || index >= GetWaypointCount())
            return false;
        if (_waypointSource == WaypointSource.SceneTransforms)
        {
            Transform target = _waypointTransforms[index];
            if (target == null)
                return false;
            point = target.position;
            return true;
        }
        point = LocalToWorld(_startLocalPosition + _waypoints[index]);
        return true;
    }
    // 圓與半圓均從物件原本的位置開始，不會在第一幀跳到圓上其他位置。
    private static Vector3 GetArcOffset(
        MovePlane plane, float radius, float startAngleDeg, float deltaAngleDeg)
    {
        float start = startAngleDeg * Mathf.Deg2Rad;
        float angle = (startAngleDeg + deltaAngleDeg) * Mathf.Deg2Rad;
        float u = (Mathf.Cos(angle) - Mathf.Cos(start)) * radius;
        float v = (Mathf.Sin(angle) - Mathf.Sin(start)) * radius;
        switch (plane)
        {
            case MovePlane.XZ: return new Vector3(u, 0f, v);
            case MovePlane.YZ: return new Vector3(0f, u, v);
            default: return new Vector3(u, v, 0f);
        }
    }
    private Vector3 LocalToWorld(Vector3 localPosition)
    {
        return transform.parent == null
            ? localPosition
            : transform.parent.TransformPoint(localPosition);
    }
    private Vector3 WorldToLocal(Vector3 worldPosition)
    {
        return transform.parent == null
            ? worldPosition
            : transform.parent.InverseTransformPoint(worldPosition);
    }
    // ==================================================
    // Scene Gizmos
    // ==================================================
    private void OnDrawGizmosSelected()
    {
        Vector3 origin = Application.isPlaying
            ? _startLocalPosition
            : transform.localPosition;
        Gizmos.color = Color.cyan;
        if (_moveMode == MoveMode.PingPong)
        {
            Vector3 end = origin;
            if (_moveDirection.sqrMagnitude > 0.0001f)
                end += _moveDirection.normalized * _moveDistance;
            Gizmos.DrawLine(LocalToWorld(origin), LocalToWorld(end));
            Gizmos.DrawWireSphere(LocalToWorld(origin), 0.3f);
            Gizmos.DrawWireSphere(LocalToWorld(end), 0.3f);
        }
        else if (_moveMode == MoveMode.Waypoints)
        {
            int count = GetWaypointCount();
            Vector3 first, previous = LocalToWorld(origin);
            bool hasFirst = false;
            first = previous;
            for (int i = 0; i < count; i++)
            {
                Vector3 current;
                bool valid;
                if (_waypointSource == WaypointSource.SceneTransforms)
                {
                    valid = _waypointTransforms[i] != null;
                    current = valid ? _waypointTransforms[i].position : Vector3.zero;
                }
                else
                {
                    valid = true;
                    current = LocalToWorld(origin + _waypoints[i]);
                }
                if (!valid)
                    continue;
                if (!hasFirst)
                {
                    first = current;
                    hasFirst = true;
                }
                Gizmos.DrawLine(previous, current);
                Gizmos.DrawWireSphere(current, 0.3f);
                previous = current;
            }
            if (_waypointMode == WaypointMode.Loop && count > 1 && hasFirst)
                Gizmos.DrawLine(previous, first);
        }
        else if (_moveMode == MoveMode.Orbit || _moveMode == MoveMode.Semicircle)
        {
            bool semicircle = _moveMode == MoveMode.Semicircle;
            MovePlane plane = semicircle ? _semicirclePlane : _orbitPlane;
            float radius = semicircle ? _semicircleRadius : _orbitRadius;
            float startAngle = semicircle ? _semicircleStartAngle : _orbitStartAngle;
            float total = semicircle ? (_semicircleReverse ? -180f : 180f) : 360f;
            const int segments = 48;
            Vector3 previous = LocalToWorld(origin);
            Gizmos.DrawWireSphere(previous, 0.3f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = total * i / segments;
                Vector3 current = LocalToWorld(origin +
                    GetArcOffset(plane, radius, startAngle, angle));
                Gizmos.DrawLine(previous, current);
                previous = current;
            }
            Gizmos.DrawWireSphere(previous, 0.3f);
        }
    }
}