using System;

public enum SkyshaftPlaybackMode { Timed, StartAndEndTriggers }
public enum SkyshaftBackgroundMode { WhitePlane, CharacterAndUIOnly }
public enum SkyshaftTriggerAction { Start, End }

// Unityの描画や物理から独立した再生状態。終了判定が早く来ても現在の白さから戻す。
public sealed class SkyshaftPlayback
{
    enum Phase { Idle, FadeIn, Hold, FadeOut }
    Phase phase;
    SkyshaftPlaybackMode mode;
    float durationIn, durationHold, durationOut, elapsed, releaseFrom;
    public float Opacity { get; private set; }
    public bool IsPlaying => phase != Phase.Idle;
    public bool ReachedWhite { get; private set; }
    public bool IsEnding => phase == Phase.FadeOut;
    public bool WaitsForEndTrigger => mode == SkyshaftPlaybackMode.StartAndEndTriggers;

    public void Start(SkyshaftPlaybackMode playbackMode, float fadeIn, float hold, float fadeOut)
    {
        mode = playbackMode;
        durationIn = Math.Max(0.01f, fadeIn);
        durationHold = Math.Max(0f, hold);
        durationOut = Math.Max(0.01f, fadeOut);
        phase = Phase.FadeIn;
        elapsed = Opacity = 0;
        ReachedWhite = false;
    }

    public bool End()
    {
        if (!IsPlaying || IsEnding) return false;
        releaseFrom = Opacity;
        elapsed = 0;
        phase = Phase.FadeOut;
        return true;
    }

    public void Reset()
    {
        phase = Phase.Idle;
        elapsed = Opacity = 0;
        ReachedWhite = false;
    }

    public void Tick(float deltaTime)
    {
        float remaining = Math.Max(0f, deltaTime);
        // 大きなフレーム時間でも、各段階を越えた余り時間を次の段階へ渡す。
        while (IsPlaying)
        {
            if (phase == Phase.Hold && mode == SkyshaftPlaybackMode.StartAndEndTriggers) return;
            float duration = phase == Phase.FadeIn ? durationIn : phase == Phase.Hold ? durationHold : durationOut;
            float step = Math.Min(remaining, Math.Max(0f, duration - elapsed));
            elapsed += step;
            remaining -= step;
            float t = duration > 0 ? Math.Min(1f, elapsed / duration) : 1f;
            float smooth = t * t * (3f - 2f * t);
            if (phase == Phase.FadeIn) Opacity = smooth;
            else if (phase == Phase.FadeOut) Opacity = releaseFrom * (1f - smooth);
            if (elapsed < duration) return;
            elapsed = 0;
            if (phase == Phase.FadeIn)
            {
                ReachedWhite = true;
                Opacity = 1;
                phase = Phase.Hold;
            }
            else if (phase == Phase.Hold) End();
            else { phase = Phase.Idle; Opacity = 0; }
            if (remaining <= 0) return;
        }
    }
}
