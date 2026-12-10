/*
    Effect_AirConeMesh
    20261209  hanaue sho
*/
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Effect_AirConeMesh : MonoBehaviour
{
    [Header("メッシュ形状")]
    [SerializeField, Min(0.01f)] private float _radius = 2.0f;
    [SerializeField, Min(0.01f)] private float _height = 6.0f;
    [SerializeField, Range(0.2f, 1.5f)] private float _curvePower = 0.5f;

    [Header("メッシュ分割数")]
    [SerializeField, Range(3, 128)] private int _radialSegments = 32;
    [SerializeField, Range(1, 128)] private int _heightSegments = 16;

    private MeshFilter _meshFilter;
    private Mesh _mesh;
    private bool _needsRebuild = true;

    private void OnEnable()
    {
        GenerateMesh();
    }
    private void OnValidate()
    {
        _needsRebuild = true;
    }
    private void Update()
    {
        if (_needsRebuild)
        {
            GenerateMesh();
        }
    }
    private void OnDestroy()
    {
        ReleaseMesh();
    }

    // ==================================================
    // ----- メッシュ生成 -----
    // ==================================================
    private void GenerateMesh()
    {
        _needsRebuild = false;

        if (_meshFilter == null)
        {
            _meshFilter = GetComponent<MeshFilter>();
        }

        if (_mesh == null)
        {
            _mesh = new Mesh();
            _mesh.name = "AirCone_Mesh";
            _mesh.hideFlags = HideFlags.HideAndDontSave;
        }

        int ringVertexCount = _radialSegments + 1;
        int tipVertexCount = _radialSegments;

        int vertexCount = tipVertexCount + _heightSegments * ringVertexCount;
        int triangleCount = _radialSegments * (2 * _heightSegments - 1);

        Vector3[] vertices = new Vector3[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        Vector2[] uvs = new Vector2[vertexCount];
        int[] triangles = new int[triangleCount * 3];

        // ==================================================
        // ----- 先端頂点生成 -----
        // ==================================================

        for (int r = 0; r < _radialSegments; r++)
        {
            float u = (r + 0.5f) / _radialSegments;

            vertices[r] = Vector3.zero;
            normals[r] = Vector3.down;
            uvs[r] = new Vector2(u, 0.0f);
        }

        // ==================================================
        // ----- 頂点リング生成 -----
        // ==================================================

        for (int y = 1; y <= _heightSegments; y++)
        {
            float t = (float)y / _heightSegments;

            float currentHeight = _height * t;
            float currentRadius = _radius * Mathf.Pow(t, _curvePower);

            float radiusDerivative = _radius * _curvePower * Mathf.Pow(t, _curvePower - 1.0f);

            for (int r = 0; r <= _radialSegments; r++)
            {
                float u = (float)r / _radialSegments;
                float angle = u * Mathf.PI * 2.0f;

                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                int index = tipVertexCount + (y - 1) * ringVertexCount + r;

                vertices[index] = new Vector3(currentRadius * cos, currentHeight, currentRadius * sin);
                normals[index] = new Vector3(_height * cos, -radiusDerivative, _height * sin).normalized;
                uvs[index] = new Vector2(u, t);
            }
        }

        // ==================================================
        // ----- 先端の三角形生成 -----
        // ==================================================

        int triangleIndex = 0;

        for (int r = 0; r < _radialSegments; r++)
        {
            int tip = r;
            int left = tipVertexCount + r;
            int right = left + 1;

            triangles[triangleIndex++] = tip;
            triangles[triangleIndex++] = left;
            triangles[triangleIndex++] = right;
        }

        // ==================================================
        // ----- リング間の三角形生成 -----
        // ==================================================

        for (int y = 0; y < _heightSegments - 1; y++)
        {
            for (int r = 0; r < _radialSegments; r++)
            {
                int lowerLeft = tipVertexCount + y * ringVertexCount + r;
                int lowerRight = lowerLeft + 1;

                int upperLeft = lowerLeft + ringVertexCount;
                int upperRight = upperLeft + 1;

                triangles[triangleIndex++] = lowerLeft;
                triangles[triangleIndex++] = upperLeft;
                triangles[triangleIndex++] = lowerRight;

                triangles[triangleIndex++] = lowerRight;
                triangles[triangleIndex++] = upperLeft;
                triangles[triangleIndex++] = upperRight;
            }
        }

        // ==================================================
        // ----- メッシュ適用 -----
        // ==================================================

        _mesh.Clear();

        _mesh.vertices = vertices;
        _mesh.normals = normals;
        _mesh.uv = uvs;
        _mesh.triangles = triangles;

        _mesh.RecalculateBounds();

        _meshFilter.sharedMesh = _mesh;
    }

    // ==================================================
    // ----- メッシュ破棄 -----
    // ==================================================
    private void ReleaseMesh()
    {
        if (_mesh == null)
        {
            return;
        }

        if (_meshFilter != null && _meshFilter.sharedMesh == _mesh)
        {
            _meshFilter.sharedMesh = null;
        }

        if (Application.isPlaying)
        {
            Destroy(_mesh);
        }
        else
        {
            DestroyImmediate(_mesh);
        }

        _mesh = null;
    }
}