/*
    RaceSignal_Controller
    20261207  hanaue sho
    カウントダウンのシグナルを管理するスクリプト
*/
using UnityEngine;

public class RaceSignal_Controller : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Signales -----
    // --------------------------------------------------
    [Header("Signals")]
    [SerializeField] private Renderer[] _signals;

    // --------------------------------------------------
    // ----- Colors -----
    // --------------------------------------------------
    [Header("Colors")]
    [SerializeField, ColorUsage(true, true)] private Color _idleColor = Color.gray;
    [SerializeField, ColorUsage(true, true)] private Color _countdownColor = Color.blue;
    [SerializeField, ColorUsage(true, true)] private Color _startColor = Color.red;

    private static readonly int _colorID = Shader.PropertyToID("_Color");

    private MaterialPropertyBlock _propertyBlock;

    private bool _isCounting;
    private float _duration;
    private float _elapsedTime;

    private int _litCount;

    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        _propertyBlock = new MaterialPropertyBlock();

        ResetSignals();
    }
    private void Update()
    {
        if (!_isCounting)
        {
            return;
        }

        UpdateCountdown(Time.deltaTime);
    }

    // --------------------------------------------------
    // ----- Countdown -----
    // --------------------------------------------------
    public void StartCountdown(float duration)
    {
        ResetSignals();

        if (duration <= 0.0f)
        {
            FinishCountdown();
            return;
        }

        _duration = duration;
        _elapsedTime = 0.0f;
        _isCounting = true;

        UpdateCountdown(0.0f);
    }
    private void UpdateCountdown(float dt)
    {
        _elapsedTime += dt;

        // カウントダウン終了
        if (_elapsedTime >= _duration)
        {
            FinishCountdown();
            return;
        }

        // 現在の点灯数を計算
        float progress = _elapsedTime / _duration;

        int targetLitCount = Mathf.FloorToInt(progress * _signals.Length) + 1;

        targetLitCount = Mathf.Clamp(targetLitCount, 0, _signals.Length);

        // シグナルを順番に点灯
        while (_litCount < targetLitCount)
        {
            SetSignalColor(_litCount, _countdownColor);

            _litCount++;

            // SE
            AudioManager.Instance.PlaySE(AudioId.Countdown_BeepPoint);
        }
    }
    private void FinishCountdown()
    {
        _isCounting = false;

        SetAllSignalColors(_startColor);

        // SE
        AudioManager.Instance.PlaySE(AudioId.Countdown_Buzzer);
    }

    // --------------------------------------------------
    // ----- Reset -----
    // --------------------------------------------------

    public void ResetSignals()
    {
        _isCounting = false;
        _elapsedTime = 0.0f;
        _litCount = 0;

        SetAllSignalColors(_idleColor);
    }

    // --------------------------------------------------
    // ----- Color -----
    // --------------------------------------------------
    private void SetSignalColor(int index, Color color)
    {
        Renderer target = _signals[index];

        if (target == null)
        {
            return;
        }

        target.GetPropertyBlock(_propertyBlock);

        _propertyBlock.SetColor(_colorID, color);

        target.SetPropertyBlock(_propertyBlock);
    }
    private void SetAllSignalColors(Color color)
    {
        for (int i = 0; i < _signals.Length; i++)
        {
            SetSignalColor(i, color);
        }
    }
}