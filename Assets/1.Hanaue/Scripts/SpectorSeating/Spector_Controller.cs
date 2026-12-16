/*
    Spector_Controller
    20261216  hanaue sho
*/
using UnityEngine;

public class Spectator_Controller : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Paramters -----
    // --------------------------------------------------
    [SerializeField] private Vector2 _jumpHeightRange = new Vector2(0.1f, 0.3f);
    [SerializeField] private Vector2 _jumpFrequencyRange = new Vector2(0.8f, 1.5f);

    private struct SpectatorData
    {
        public Transform Transform;
        public Vector3 InitialPosition;
        public float JumpHeight;
        public float Frequency;
        public float Phase;
    }

    private SpectatorData[] _spectators;

    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();

        _spectators = new SpectatorData[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            Transform target = renderers[i].transform;

            _spectators[i] = new SpectatorData
            {
                Transform = target,
                InitialPosition = target.localPosition,
                JumpHeight = Random.Range(_jumpHeightRange.x, _jumpHeightRange.y),
                Frequency = Random.Range(_jumpFrequencyRange.x, _jumpFrequencyRange.y),
                Phase = Random.Range(0f, Mathf.PI * 2f)
            };
        }
    }
    private void Update()
    {
        float time = Time.time;

        for (int i = 0; i < _spectators.Length; i++)
        {
            SpectatorData data = _spectators[i];

            float wave = Mathf.Sin(time * data.Frequency * Mathf.PI * 2f + data.Phase);
            float height = Mathf.Max(0f, wave) * data.JumpHeight;

            data.Transform.localPosition = data.InitialPosition + Vector3.up * height;
        }
    }
}