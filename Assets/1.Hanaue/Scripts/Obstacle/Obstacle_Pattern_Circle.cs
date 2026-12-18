/*
    Obstacle_PatternCircle.cs
    20261218  hanaue sho
    円周上に障害物を配置し、幾何学模様を生成する
*/
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class Obstacle_Pattern_Circle : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Prefab -----
    // --------------------------------------------------
    [Header("Prefab")]
    [SerializeField] private GameObject _obstaclePrefab;

    // --------------------------------------------------
    // ----- Pattern -----
    // --------------------------------------------------
    [Header("Pattern")]
    [SerializeField] private int _count = 12;
    [SerializeField] private float _radius = 20.0f;

    [Tooltip("円周上で何個先の位置へ移動するか")]
    [SerializeField] private int _targetOffset = 5;

    [Tooltip("障害物の移動速度 (m/s)")]
    [SerializeField] private float _speed = 5.0f;

    // --------------------------------------------------
    // ----- Generate -----
    // --------------------------------------------------
    [ContextMenu("Generate Pattern")]
    private void GeneratePattern()
    {
#if UNITY_EDITOR
        if (Application.isPlaying)
        {
            return;
        }

        if (_obstaclePrefab == null || _count < 2 || _radius <= 0.0f ||
            _speed <= 0.0f || _targetOffset <= 0 || _targetOffset >= _count)
        {
            Debug.LogWarning("Pattern Parameters are invalid.", this);
            return;
        }

        // 以前生成したものを削除
        Transform oldRoot = transform.Find("GeneratedPattern");

        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot.gameObject);
        }

        // 生成物の親
        GameObject root = new GameObject("GeneratedPattern");
        Undo.RegisterCreatedObjectUndo(root, "Generate Pattern");

        root.transform.SetParent(transform, false);

        float angleStep = Mathf.PI * 2.0f / _count;

        for (int i = 0; i < _count; i++)
        {
            // 開始位置
            float startAngle = angleStep * i;

            Vector3 startLocal = new Vector3(
                Mathf.Cos(startAngle) * _radius,
                0.0f,
                Mathf.Sin(startAngle) * _radius
            );

            // 目標位置
            int targetIndex = (i + _targetOffset) % _count;
            float targetAngle = angleStep * targetIndex;

            Vector3 targetLocal = new Vector3(
                Mathf.Cos(targetAngle) * _radius,
                0.0f,
                Mathf.Sin(targetAngle) * _radius
            );

            // ワールド座標へ変換
            Vector3 startPosition = transform.TransformPoint(startLocal);
            Vector3 targetPosition = transform.TransformPoint(targetLocal);

            Vector3 direction = (targetPosition - startPosition).normalized;
            float distance = Vector3.Distance(startPosition, targetPosition);

            // プレファブ生成
            GameObject obstacle = (GameObject)PrefabUtility.InstantiatePrefab(_obstaclePrefab, root.transform);

            Undo.RegisterCreatedObjectUndo(obstacle, "Generate Obstacle");

            obstacle.transform.position = startPosition;

            // 移動処理を設定
            Obstacle_LinearMovement movement = obstacle.GetComponent<Obstacle_LinearMovement>();

            if (movement == null)
            {
                movement = Undo.AddComponent<Obstacle_LinearMovement>(obstacle);
            }

            Undo.RecordObject(movement, "Setup Movement");
            movement.SetupPingPong(direction, _speed, distance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(movement);
        }
#endif
    }
}