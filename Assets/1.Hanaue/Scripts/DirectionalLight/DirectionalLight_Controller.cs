/*
    DirectionalLight_Controller
    20261216  hanaue sho
*/
using System;
using System.Collections;
using UnityEngine;


[RequireComponent(typeof(Light))]
public class DirectionalLight_Controller : MonoBehaviour
{
    // --------------------------------------------------
    // ----- LightData -----
    // --------------------------------------------------
    [Serializable]
    private struct LightData
    {
        public Color Color;

        [Min(0f)]
        public float Intensity;
    }
    [Header("LightData")]
    [SerializeField] private LightData[] _lightDatas;

    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    [Header("TransitionParameter")]
    [SerializeField, Min(0f)] private float _transitionDuration = 3f;

    private Light _light;
    private int _currentIndex;
    private Coroutine _transitionCoroutine;


    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        _light = GetComponent<Light>();
        _currentIndex = 0;

        if (_lightDatas.Length > 0)
        {
            _light.color = _lightDatas[0].Color;
            _light.intensity = _lightDatas[0].Intensity;
        }
    }

    // --------------------------------------------------
    // ----- Change Color -----
    // --------------------------------------------------
    public void ChangeColor()
    {
        if (_currentIndex + 1 >= _lightDatas.Length)
        {
            return;
        }

        _currentIndex++;

        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
        }

        _transitionCoroutine = StartCoroutine(Transition(_lightDatas[_currentIndex]));
    }

    // --------------------------------------------------
    // ----- Transition -----
    // --------------------------------------------------
    private IEnumerator Transition(LightData targetData)
    {
        Color startColor = _light.color;
        float startIntensity = _light.intensity;

        float elapsedTime = 0f;

        while (elapsedTime < _transitionDuration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / _transitionDuration);

            _light.color = Color.Lerp(startColor, targetData.Color, t);
            _light.intensity = Mathf.Lerp(startIntensity, targetData.Intensity, t);

            yield return null;
        }

        _light.color = targetData.Color;
        _light.intensity = targetData.Intensity;

        _transitionCoroutine = null;
    }
}