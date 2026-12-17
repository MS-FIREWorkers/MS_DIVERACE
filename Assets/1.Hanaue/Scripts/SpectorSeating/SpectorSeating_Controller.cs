/*
    SpectorSeating_Controller
    20261216  hanaue sho
*/
using UnityEngine;

public class SpectorSeating_Controller : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Paramters -----
    // --------------------------------------------------
    [SerializeField, Min(0f)] private float _amplitude = 0.5f;
    [SerializeField, Min(0f)] private float _frequency = 0.15f;

    private Vector3 _initialPosition;
    private float _phase;

    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        _initialPosition = transform.localPosition;
        _phase = Random.Range(0f, Mathf.PI * 2f);
    }
    private void Update()
    {
        float wave = Mathf.Sin(Time.time * _frequency * Mathf.PI * 2f + _phase);
        float height = wave * _amplitude;

        transform.localPosition = _initialPosition + Vector3.up * height;
    }
}