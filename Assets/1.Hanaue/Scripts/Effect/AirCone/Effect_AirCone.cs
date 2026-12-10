/*
    Effect_AirCone
    20261210  hanaue sho
*/
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class Effect_AirCone : MonoBehaviour
{
    // ==================================================
    // ----- Components -----
    // ==================================================
    private MeshRenderer _meshRenderer;
    private MaterialPropertyBlock _propertyBlock;

    // ==================================================
    // ----- parameter -----
    // ==================================================
    private float _scrollOffset;

    [Header("落下速度範囲")]
    [SerializeField] private float _minFallSpeed = 20.0f;
    [SerializeField] private float _maxFallSpeed = 100.0f;

    [Header("エフェクト強度")]
    [SerializeField, Range(0.0f, 1.0f)] private float _minIntensity = 0.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float _maxIntensity = 1.0f;

    [Header("スクロール速度")]
    [SerializeField] private float _minScrollSpeed = 0.5f;
    [SerializeField] private float _maxScrollSpeed = 5.0f;

    private static readonly int IntensityID = Shader.PropertyToID("_Intensity");
    private static readonly int ScrollOffsetID = Shader.PropertyToID("_ScrollOffset");


    // ==================================================
    // ----- UnityEvents -----
    // ==================================================
    private void Awake()
    {
        _meshRenderer = GetComponent<MeshRenderer>();
        _propertyBlock = new MaterialPropertyBlock();

        UpdateEffect(0.0f, 0.0f);
    }

    // ==================================================
    // ----- エフェクト更新 -----
    // ==================================================
    public void UpdateEffect(float fallSpeed, float dt)
    {
        float t = Mathf.InverseLerp(_minFallSpeed, _maxFallSpeed, fallSpeed);

        float intensity = Mathf.Lerp(_minIntensity, _maxIntensity, t);
        float scrollSpeed = Mathf.Lerp(_minScrollSpeed, _maxScrollSpeed, t);

        _scrollOffset += scrollSpeed * dt;

        _meshRenderer.GetPropertyBlock(_propertyBlock);

        _propertyBlock.SetFloat(IntensityID, intensity);
        _propertyBlock.SetFloat(ScrollOffsetID, _scrollOffset);

        _meshRenderer.SetPropertyBlock(_propertyBlock);
    }
}