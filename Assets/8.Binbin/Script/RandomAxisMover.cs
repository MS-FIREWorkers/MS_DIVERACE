/*
    RandomAxisMover.cs
    20261201  hanaue sho
    一定範囲内のランダムな座標に繰り返し移動するスクリプト
    起動時の座標を基準にする
 */
using UnityEngine;


public class RandomAxisMover : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    [Header("各軸の移動範囲（最小値、最大値）")]
    [SerializeField] private Vector2 _rangeX = new Vector2(-5.0f, 5.0f);
    [SerializeField] private Vector2 _rangeY = new Vector2(0.0f, 0.0f);
    [SerializeField] private Vector2 _rangeZ = new Vector2(0.0f, 0.0f);

    [Header("移動速度")]
    [SerializeField] private float _moveSpeed = 3.0f;

    [Header("ランダムシード値")]
    [SerializeField] private int _seed = 12345;

    // --------------------------------------------------
    // ----- Runtime -----
    // --------------------------------------------------
    private Vector3 _initialPosition;
    private Vector3 _targetPosition;
    private System.Random _random;

    // ==================================================
    // ----- UnityEvents -----
    // ==================================================
    private void Start()
    {
        // ランダムシード値生成
        _random = new System.Random(_seed);

        _initialPosition = transform.position;
        SetRandomTargetPosition();
    }

    private void Update()
    {
        // 目標座標へ移動
        transform.position = Vector3.MoveTowards(transform.position, _targetPosition, _moveSpeed * Time.deltaTime);

        // 目標座標に到達したら次の目標座標を設定
        if (transform.position == _targetPosition)
        {
            SetRandomTargetPosition();
        }
    }

    private void OnValidate()
    {
        _rangeX.y = Mathf.Max(_rangeX.x, _rangeX.y);
        _rangeY.y = Mathf.Max(_rangeY.x, _rangeY.y);
        _rangeZ.y = Mathf.Max(_rangeZ.x, _rangeZ.y);

        _moveSpeed = Mathf.Max(0.0f, _moveSpeed);
    }

    // ==================================================
    // ----- 目標座標の設定 -----
    // ==================================================
    private void SetRandomTargetPosition()
    {
        // 各軸のオフセットをランダムに取得
        float offsetX = Mathf.Lerp(_rangeX.x, _rangeX.y, (float)_random.NextDouble());
        float offsetY = Mathf.Lerp(_rangeY.x, _rangeY.y, (float)_random.NextDouble());
        float offsetZ = Mathf.Lerp(_rangeZ.x, _rangeZ.y, (float)_random.NextDouble());

        _targetPosition = _initialPosition + new Vector3(offsetX, offsetY, offsetZ);
    }
}