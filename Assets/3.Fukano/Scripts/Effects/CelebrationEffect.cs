using UnityEngine;
using UnityEngine.InputSystem.XR;

[DisallowMultipleComponent]
public sealed class CelebrationEffect : MonoBehaviour
{
    [Tooltip("ONでスローや一時停止に関係なく実時間で再生。OFFでゲームの時間に追従。")]
    [SerializeField] private bool _useUnscaledTime;
    [Tooltip("再生ごとに子の発生位置を各軸で±指定値だけずらします。0で固定。")]
    [SerializeField] private Vector3 _positionJitter = Vector3.zero;
    [SerializeField] private bool _onAwake = false;

    private ParticleSystem[] _particles;
    private Vector3[] _basePositions;
    private bool _appliedUnscaledTime;

    private void Awake()
    {
        SetUseUnscaledTime(_useUnscaledTime);
    }
    private void Start()
    {
        if (_onAwake)
        {
            Play();
        }
    }

#if UNITY_EDITOR
    private void Update()
    {
        // 再生中のInspector操作も反映する。
        if (_appliedUnscaledTime != _useUnscaledTime)
            SetUseUnscaledTime(_useUnscaledTime);
    }
#endif

    private void OnTriggerEnter(Collider other)
    {
        // プレイヤーキャラクター判定
        Player_CharacterController player = other.GetComponentInParent<Player_CharacterController>();
        if (player == null)
        {
            return;
        }

        // 再生
        Play();
    }

    public void SetUseUnscaledTime(bool value)
    {
        _useUnscaledTime = value;
        _particles ??= GetComponentsInChildren<ParticleSystem>(true);
        foreach (var particle in _particles)
        {
            var main = particle.main;
            main.useUnscaledTime = value;
        }
        _appliedUnscaledTime = value;
    }

    [ContextMenu("Play")]
    public void Play()
    {
        SetUseUnscaledTime(_useUnscaledTime);
        Stop();
        if (Application.isPlaying && _positionJitter != Vector3.zero)
        {
            _basePositions ??= System.Array.ConvertAll(_particles, p => p.transform.localPosition);
            for (int i = 0; i < _particles.Length; i++)
            {
                var child = _particles[i].transform;
                if (child == transform) continue;
                var offset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                child.localPosition = _basePositions[i] + Vector3.Scale(offset, _positionJitter);
            }
        }
        foreach (var particle in _particles)
            particle.Play(false);
        if (Application.isPlaying && TryGetComponent(out DayFireworkFlight flight)) flight.Begin();
    }

    [ContextMenu("Stop")]
    public void Stop()
    {
        _particles ??= GetComponentsInChildren<ParticleSystem>(true);
        foreach (var particle in _particles)
            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (_basePositions == null) return;
        for (int i = 0; i < _particles.Length; i++)
        {
            var child = _particles[i].transform;
            if (child != transform) child.localPosition = _basePositions[i];
        }
    }
}
