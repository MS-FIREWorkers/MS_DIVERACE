using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GoalEffectController : MonoBehaviour
{
    [System.Serializable]
    private class Settings
    {
        public CelebrationEffect effect = null;
        public bool enabled = true;
        [Min(0)] public float delay = 0f;
        [Tooltip("開始待ち、再生、繰り返しをすべて実時間で進めます。")]
        public bool useUnscaledTime;
        public bool loop = false;
        [Tooltip("再生開始から次の開始までの秒数。残っている粒子は再開始時に消えます。")]
        [Min(0.1f)] public float interval = 3f;
    }

    [SerializeField] private Settings _confetti = new Settings { interval = 5f };
    [SerializeField] private Settings _fireworks = new Settings { useUnscaledTime = true };
    [SerializeField] private Settings _smoke = new Settings { useUnscaledTime = true, interval = 3.2f };

    [ContextMenu("Play")]
    public void Play()
    {
        if (!Application.isPlaying || !isActiveAndEnabled) return;
        Stop();
        StartCoroutine(PlayEffect(_confetti));
        StartCoroutine(PlayEffect(_fireworks));
        StartCoroutine(PlayEffect(_smoke));
    }

    private static IEnumerator PlayEffect(Settings settings)
    {
        if (!settings.enabled || !settings.effect) yield break;
        bool realtime = settings.useUnscaledTime;
        if (settings.delay > 0)
            yield return Wait(settings.delay, realtime);

        while (settings.enabled && settings.effect)
        {
            settings.effect.SetUseUnscaledTime(realtime);
            settings.effect.Play();
            if (!settings.loop) yield break;
            yield return Wait(Mathf.Max(0.1f, settings.interval), realtime);
            if (!settings.loop) yield break;
        }
    }

    private static object Wait(float seconds, bool realtime)
    {
        if (realtime) return new WaitForSecondsRealtime(seconds);
        return new WaitForSeconds(seconds);
    }

    [ContextMenu("Stop")]
    public void Stop()
    {
        if (!Application.isPlaying) return;
        StopAllCoroutines();
        if (_confetti.effect) _confetti.effect.Stop();
        if (_fireworks.effect) _fireworks.effect.Stop();
        if (_smoke.effect) _smoke.effect.Stop();
    }

    private void OnDisable() => Stop();
}
