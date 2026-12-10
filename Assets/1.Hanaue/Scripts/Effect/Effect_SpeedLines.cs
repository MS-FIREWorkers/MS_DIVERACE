/*
    Effect_SpeedLines
    20261209  hanaue sho
    Particle_SpeedLines につけます
*/
using UnityEngine;


[RequireComponent(typeof(ParticleSystem))]
public class Effect_SpeedLines : MonoBehaviour
{
    // ==================================================
    // ----- Conponent -----
    // ==================================================
    private ParticleSystem _particleSystem;
    private ParticleSystemRenderer _particleRenderer;

    // ==================================================
    // ----- Parameter -----
    // ==================================================
    [Header("落下速度範囲")]
    [SerializeField] private float _minFallSpeed = 20.0f;
    [SerializeField] private float _maxFallSpeed = 100.0f;

    [Header("発生量")]
    [SerializeField] private float _minEmissionRate = 0.0f;
    [SerializeField] private float _maxEmissionRate = 100.0f;

    [Header("パーティクル速度")]
    [SerializeField] private float _minStartSpeed = 20.0f;
    [SerializeField] private float _maxStartSpeed = 60.0f;

    [Header("透明度")]
    [SerializeField, Range(0.0f, 1.0f)] private float _minAlpha = 0.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float _maxAlpha = 1.0f;

    [Header("線の長さ")]
    [SerializeField] private float _minLengthScale = 3.0f;
    [SerializeField] private float _maxLengthScale = 10.0f;

    // ==================================================
    // ----- UnityEvents -----
    // ==================================================
    private void Awake()
    {
        _particleSystem = GetComponent<ParticleSystem>();
        _particleRenderer = GetComponent<ParticleSystemRenderer>();

        UpdateEffect(0.0f);
    }

    // ==================================================
    // ----- エフェクト更新 -----
    // ==================================================
    public void UpdateEffect(float fallSpeed)
    {
        float t = Mathf.InverseLerp(_minFallSpeed, _maxFallSpeed, fallSpeed);

        UpdateEmission(t);
        UpdateStartSpeed(t);
        UpdateAlpha(t);
        UpdateLengthScale(t);
    }

    // ==================================================
    // ----- 発生量 -----
    // ==================================================
    private void UpdateEmission(float t)
    {
        var emission = _particleSystem.emission;

        emission.rateOverTime = Mathf.Lerp(_minEmissionRate, _maxEmissionRate, t);
    }

    // ==================================================
    // ----- パーティクル速度 -----
    // ==================================================
    private void UpdateStartSpeed(float t)
    {
        var main = _particleSystem.main;

        main.startSpeed = Mathf.Lerp(_minStartSpeed, _maxStartSpeed, t);
    }

    // ==================================================
    // ----- 透明度 -----
    // ==================================================
    private void UpdateAlpha(float t)
    {
        var main = _particleSystem.main;

        Color color = main.startColor.color;
        color.a = Mathf.Lerp(_minAlpha, _maxAlpha, t);

        main.startColor = color;
    }

    // ==================================================
    // ----- 線の長さ -----
    // ==================================================
    private void UpdateLengthScale(float t)
    {
        _particleRenderer.lengthScale = Mathf.Lerp(_minLengthScale, _maxLengthScale, t);
    }
}