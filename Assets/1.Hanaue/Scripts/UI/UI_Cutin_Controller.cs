/*
    UI_CutIn_Controller
    20261218  hanaue sho
*/
using UnityEngine;
using UnityEngine.UI;

public class UI_CutIn_Controller : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Parameter -----
    // --------------------------------------------------
    [Header("Reference")]
    [SerializeField] private Image _image;

    [Header("Time")]
    [SerializeField, Min(0.01f)] private float _duration = 1.2f;

    [Header("Movement")]
    [SerializeField] private float _startPositionX = 600.0f;
    [SerializeField] private float _endPositionX = -600.0f;

    [SerializeField]
    private AnimationCurve _positionCurve = new AnimationCurve(
        new Keyframe(0.0f, 0.0f),
        new Keyframe(0.15f, 0.45f),
        new Keyframe(0.85f, 0.55f),
        new Keyframe(1.0f, 1.0f)
    );

    [Header("Glitch")]
    [SerializeField]
    private AnimationCurve _glitchCurve = new AnimationCurve(
        new Keyframe(0.0f, 1.0f),
        new Keyframe(0.15f, 0.0f),
        new Keyframe(0.85f, 0.0f),
        new Keyframe(1.0f, 1.0f)
    );

    [Header("Alpha")]
    [SerializeField]
    private AnimationCurve _alphaCurve = new AnimationCurve(
        new Keyframe(0.0f, 0.0f),
        new Keyframe(0.15f, 1.0f),
        new Keyframe(0.85f, 1.0f),
        new Keyframe(1.0f, 0.0f)
    );

    private RectTransform _rectTransform;
    private Material _material;
    private Material _originalMaterial;

    private Vector2 _basePosition;

    private bool _isPlaying;
    private float _elapsedTime;

    public bool IsPlaying => _isPlaying;

    private static readonly int GlitchStrengthID = Shader.PropertyToID("_GlitchStrength");
    private static readonly int AlphaID = Shader.PropertyToID("_Alpha");
    private static readonly int UseCustomTimeID = Shader.PropertyToID("_UseCustomTime");
    private static readonly int EffectTimeID = Shader.PropertyToID("_EffectTime");


    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        _rectTransform = _image.rectTransform;
        _basePosition = _rectTransform.anchoredPosition;

        _originalMaterial = _image.material;
        _material = new Material(_originalMaterial);
        _image.material = _material;

        _material.SetFloat(UseCustomTimeID, 1.0f);

        _image.enabled = false;
    }
    private void Update()
    {
        if (!_isPlaying)
        {
            return;
        }

        _elapsedTime += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(_elapsedTime / _duration);

        UpdateCutIn(t);

        if (t >= 1.0f)
        {
            Stop();
        }
    }
    private void OnDisable()
    {
        Stop();
    }
    private void OnDestroy()
    {
        if (_material != null)
        {
            if (_image != null)
            {
                _image.material = _originalMaterial;
            }

            Destroy(_material);
        }
    }


    // --------------------------------------------------
    // ----- Public Method -----
    // --------------------------------------------------
    public void Play()
    {
        _elapsedTime = 0.0f;
        _isPlaying = true;

        UpdateCutIn(0.0f);

        _image.enabled = true;
    }
    public void Stop()
    {
        _isPlaying = false;

        if (_image != null)
        {
            _image.enabled = false;
        }
    }


    // --------------------------------------------------
    // ----- CutIn -----
    // --------------------------------------------------
    private void UpdateCutIn(float t)
    {
        // Movement
        float positionT = _positionCurve.Evaluate(t);
        float positionX = Mathf.LerpUnclamped(_startPositionX, _endPositionX, positionT);

        _rectTransform.anchoredPosition = _basePosition + Vector2.right * positionX;

        // Glitch
        float glitch = Mathf.Clamp01(_glitchCurve.Evaluate(t));
        _material.SetFloat(GlitchStrengthID, glitch);

        // Alpha
        float alpha = Mathf.Clamp01(_alphaCurve.Evaluate(t));
        _material.SetFloat(AlphaID, alpha);

        // Effect Time
        _material.SetFloat(EffectTimeID, _elapsedTime);
    }
}