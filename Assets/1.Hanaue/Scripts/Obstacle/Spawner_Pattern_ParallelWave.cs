/*
    Spawner_Pattern_ParallelWave.cs
    20261218  hanaue sho
    平行ウェーブパターンを生成する
    バースト射出対応
*/

using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class Spawner_Pattern_ParallelWave : MonoBehaviour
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
    [SerializeField] private int _count = 10;

    [Tooltip("Spawner同士の間隔（m）")]
    [SerializeField] private float _spacing = 5.0f;

    [Tooltip("配置方向（ローカル座標）")]
    [SerializeField] private Vector3 _layoutDirection = Vector3.right;

    [Tooltip("射出方向（ローカル座標）")]
    [SerializeField] private Vector3 _shootDirection = Vector3.forward;

    // --------------------------------------------------
    // ----- Spawn -----
    // --------------------------------------------------
    [Header("Spawn")]
    [SerializeField] private float _spawnInterval = 0.5f;
    [SerializeField] private float _moveSpeed = 10.0f;

    [Tooltip("隣接Spawnerとの射出タイミング差（秒）")]
    [SerializeField] private float _phaseInterval = 0.1f;

    // --------------------------------------------------
    // ----- Burst -----
    // --------------------------------------------------
    [Header("Burst")]
    [SerializeField] private int _burstCount = 4;

    [Tooltip("最後の射出から次のバーストまでの時間（秒）")]
    [SerializeField] private float _burstPause = 2.0f;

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
            _spacing <= 0.0f ||
            _layoutDirection.sqrMagnitude <= 0.0f ||
            _shootDirection.sqrMagnitude <= 0.0f ||
            _spawnInterval <= 0.0f ||
            _moveSpeed <= 0.0f ||
            _burstCount <= 0 ||
            _burstPause <= 0.0f ||
            _lifeTime < 0.0f)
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

        Vector3 layoutDirection = transform.TransformDirection(_layoutDirection.normalized);
        Vector3 shootDirection = transform.TransformDirection(_shootDirection.normalized);

        // 全体を中心揃え
        float startOffset = (_count - 1) * _spacing * -0.5f;

        // バースト全体の周期
        float burstCycle = (_burstCount - 1) * _spawnInterval + _burstPause;

        for (int i = 0; i < _count; i++)
        {
            // 配置位置
            Vector3 position = transform.position + layoutDirection * (startOffset + i * _spacing);

            // Spawnerごとの位相差
            float delay = Mathf.Repeat(i * _phaseInterval, burstCycle);

            // --------------------------------------------------
            // ----- Spawner Generate -----
            // --------------------------------------------------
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
            spawner.transform.rotation = Quaternion.LookRotation(shootDirection, Vector3.up);

            // --------------------------------------------------
            // ----- Spawner Setup -----
            // --------------------------------------------------
            Obstacle_Spwaner component = spawner.GetComponent<Obstacle_Spwaner>();

            if (component == null)
            {
                component = Undo.AddComponent<Obstacle_Spwaner>(spawner);
            }

            Undo.RecordObject(component, "Setup Spawner");

            component.SetupBurst(_obstaclePrefab, shootDirection, _moveSpeed, _lifeTime, delay, _burstCount, _spawnInterval, _burstPause);

            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
#endif
    }
}