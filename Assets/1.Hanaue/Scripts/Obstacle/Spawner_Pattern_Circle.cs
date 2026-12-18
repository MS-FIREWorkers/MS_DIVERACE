/*
    Spawner_Pattern_Circle.cs
    20261218  hanaeu sho
    円周上に直線射出Spawnerを配置する
*/
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class Spawner_Pattern_Circle : MonoBehaviour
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
    [SerializeField] private int _count = 12;
    [SerializeField] private float _radius = 20.0f;

    [Tooltip("円周上で何個先の位置へ射出するか")]
    [SerializeField] private int _targetOffset = 5;

    // --------------------------------------------------
    // ----- Spawn -----
    // --------------------------------------------------
    [Header("Spawn")]
    [SerializeField] private float _spawnInterval = 0.5f;
    [SerializeField] private float _moveSpeed = 10.0f;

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
            _count < 2 ||
            _radius <= 0.0f ||
            _targetOffset <= 0 ||
            _targetOffset >= _count ||
            _spawnInterval <= 0.0f ||
            _moveSpeed <= 0.0f)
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

            // --------------------------------------------------
            // ----- Spawner生成 -----
            // --------------------------------------------------
            GameObject spawner;

            if (_spawnerPrefab != null)
            {
                // プレファブから生成
                spawner = (GameObject)PrefabUtility.InstantiatePrefab(_spawnerPrefab, root.transform);
            }
            else
            {
                // 空のGameObjectから生成
                spawner = new GameObject();
                spawner.transform.SetParent(root.transform);
            }

            Undo.RegisterCreatedObjectUndo(spawner, "Generate Spawner");

            spawner.name = "Spawner_" + i.ToString("D2");
            spawner.transform.position = startPosition;
            spawner.transform.rotation = transform.rotation;

            // --------------------------------------------------
            // ----- Spawner設定 ----
            // --------------------------------------------------
            Obstacle_Spwaner component = spawner.GetComponent<Obstacle_Spwaner>();

            if (component == null)
            {
                component = Undo.AddComponent<Obstacle_Spwaner>(spawner);
            }

            Undo.RecordObject(component, "Setup Spawner");

            component.Setup(_obstaclePrefab, _spawnInterval, direction, _moveSpeed, _lifeTime);

            PrefabUtility.RecordPrefabInstancePropertyModifications(component);

            component.Setup(
                _obstaclePrefab,
                _spawnInterval,
                direction,
                _moveSpeed,
                _lifeTime
            );

            EditorUtility.SetDirty(component);
        }
#endif
    }
}