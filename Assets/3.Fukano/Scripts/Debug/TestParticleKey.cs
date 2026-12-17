using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TestParticleKey : MonoBehaviour
{
    [System.Serializable]
    private sealed class CustomPreview
    {
        public GameObject effect = null;
        public Key key = Key.None;
    }

    [SerializeField] private CustomPreview[] _customEffects = System.Array.Empty<CustomPreview>();

    private readonly Dictionary<GameObject, GameObject> _instances = new();
    private readonly HashSet<GameObject> _scenePreviews = new();

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (Pressed(keyboard, Key.Digit0))
        {
            StopPreview();
            return;
        }

        foreach (var entry in _customEffects)
        {
            if (!entry.effect || !Pressed(keyboard, entry.key)) continue;
            Preview(entry.effect);
        }
    }

    private static bool Pressed(Keyboard keyboard, Key key) =>
        key != Key.None && keyboard[key].wasPressedThisFrame;

    public void PlayCustom(int index)
    {
        if (!Application.isPlaying || !isActiveAndEnabled || (uint)index >= _customEffects.Length) return;
        var effect = _customEffects[index].effect;
        if (effect) Preview(effect);
    }

    public void PlayAllCustom()
    {
        if (!Application.isPlaying || !isActiveAndEnabled) return;
        // 同じPrefabに複数のショートカットがある場合は一度だけ再生する。
        var played = new HashSet<GameObject>();
        foreach (var entry in _customEffects)
            if (entry.effect && played.Add(entry.effect)) Preview(entry.effect);
    }

    private void Preview(GameObject target)
    {
        if (target.scene.IsValid())
        {
            _scenePreviews.Add(target);
            SetPlayback(target, true);
            return;
        }

        var view = Camera.main?.transform;
        if (!view)
        {
            Debug.LogWarning("MainCamera タグ付きのカメラが必要です。", this);
            return;
        }
        if (!_instances.TryGetValue(target, out var instance) || !instance)
        {
            instance = Instantiate(target, transform);
            _instances[target] = instance;
        }
        float distance = target.TryGetComponent<DayFireworkFlight>(out _) ? 10.5f : 6f;
        instance.transform.SetPositionAndRotation(view.position + view.forward * distance,
            view.rotation * target.transform.localRotation);
        instance.SetActive(true);
        SetPlayback(instance, true);
    }

    private static void SetPlayback(GameObject target, bool play)
    {
        if (target.TryGetComponent(out GoalEffectController controller))
        {
            if (play) controller.Play();
            else controller.Stop();
            return;
        }
        if (target.TryGetComponent(out CelebrationEffect effect))
        {
            if (play) effect.Play();
            else effect.Stop();
            return;
        }

        var systems = target.GetComponentsInChildren<ParticleSystem>();
        if (play && systems.Length == 0)
            Debug.LogWarning("対象に再生できる Particle System がありません。", target);
        foreach (var ps in systems)
        {
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (play) ps.Play(false);
        }
    }

    public void StopPreview()
    {
        foreach (var target in _scenePreviews)
            if (target) SetPlayback(target, false);
        _scenePreviews.Clear();
        foreach (var instance in _instances.Values)
        {
            if (!instance) continue;
            SetPlayback(instance, false);
            instance.SetActive(false);
            Destroy(instance);
        }
        _instances.Clear();
    }

    private void OnDisable() => StopPreview();
}
