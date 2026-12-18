/*
    Spawner_Pattern_RadialRotation.cs
    20261218
    回転放射パターンを生成する
*/

using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class Spawner_Pattern_RadialRotation : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Prefab -----
    // --------------------------------------------------
    [Header("Prefab")]
    [SerializeField] private GameObject _obstaclePrefab;
    [SerializeField] private GameObject _spawnerPrefab;

    // --------------------------------------------------
    // ----- Pattern -----
    // --------------------------------------------------
    [Header("Pattern")]
    [SerializeField] private int _count = 8;

    [Tooltip("Spawnerの配置半径 (m)")]
    [SerializeField] private float _radius = 10.0f;

    [Tooltip("初期射出方向を放射方向からずらす角度")]
    [SerializeField] private float _angleOffset = 0.0f;

    // --------------------------------------------------
    // ----- Spawn -----
    // --------------------------------------------------
    [Header("Spawn")]
    [SerializeField] private float _spawnInterval = 0.2f;
    [SerializeField] private float _moveSpeed = 10.0f;

    [Tooltip("射出方向の回転速度 (度/秒)")]
    [SerializeField] private float _rotationSpeed = 30.0f;

    // --------------------------------------------------
    // ----- Destruction -----
    // --------------------------------------------------
    [Header("Destruction")]
    [SerializeField] private float _lifeTime = 5.0f;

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

        if (_obstaclePrefab == null ||
            _count <= 0 ||
            _radius < 0.0f ||
            _spawnInterval <= 0.0f ||
            _moveSpeed <= 0.0f ||
            _lifeTime < 0.0f)
        {
            Debug.LogWarning("Pattern Parameters are invalid.", this);
            return;
        }

        Transform oldRoot = transform.Find("GeneratedPattern");

        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot.gameObject);
        }

        GameObject root = new GameObject("GeneratedPattern");
        Undo.RegisterCreatedObjectUndo(root, "Generate Pattern");
        root.transform.SetParent(transform, false);

        float angleStep = Mathf.PI * 2.0f / _count;

        for (int i = 0; i < _count; i++)
        {
            float angle = angleStep * i;

            Vector3 localPosition = new Vector3(
                Mathf.Cos(angle) * _radius,
                0.0f,
                Mathf.Sin(angle) * _radius
            );

            // 配置位置
            Vector3 position = transform.TransformPoint(localPosition);

            // 初期射出方向
            Vector3 radialDirection = transform.TransformDirection(localPosition.normalized);

            if (_radius <= 0.0f)
            {
                radialDirection = transform.forward;
            }

            Vector3 direction = Quaternion.AngleAxis(_angleOffset, Vector3.up) * radialDirection;

            // Spawner生成
            GameObject spawner;

            if (_spawnerPrefab != null)
            {
                spawner = (GameObject)PrefabUtility.InstantiatePrefab(_spawnerPrefab, root.transform);
            }
            else
            {
                spawner = new GameObject();
                spawner.transform.SetParent(root.transform);
            }

            Undo.RegisterCreatedObjectUndo(spawner, "Generate Spawner");

            spawner.name = "Spawner_" + i.ToString("D2");
            spawner.transform.position = position;
            spawner.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            // Spawner設定
            Obstacle_Spwaner component = spawner.GetComponent<Obstacle_Spwaner>();

            if (component == null)
            {
                component = Undo.AddComponent<Obstacle_Spwaner>(spawner);
            }

            Undo.RecordObject(component, "Setup Spawner");

            component.SetupPattern(_obstaclePrefab, _spawnInterval, direction, _moveSpeed, _lifeTime, 0.0f, _rotationSpeed);

            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
#endif
    }
}