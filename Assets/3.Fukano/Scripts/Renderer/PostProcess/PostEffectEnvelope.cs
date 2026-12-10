using System;

// 秒単位の共通フェード。経過時間から直接求め、低fps時も段階をまたいだ時間を捨てない。
public static class PostEffectEnvelope
{
    public static float Evaluate(double elapsedSeconds, float fadeInSeconds, float holdSeconds,
        float fadeOutSeconds, float maximumIntensity)
    {
        double fadeIn = Math.Max(0f, fadeInSeconds);
        double hold = Math.Max(0f, holdSeconds);
        double fadeOut = Math.Max(0f, fadeOutSeconds);
        double elapsed = Math.Max(0d, elapsedSeconds);
        if (elapsed >= fadeIn + hold + fadeOut) return 0f;
        if (elapsed < fadeIn) return maximumIntensity * (float)(elapsed / fadeIn);
        elapsed -= fadeIn;
        if (elapsed < hold) return maximumIntensity;
        return fadeOut > 0 ? maximumIntensity * (float)(1d - (elapsed - hold) / fadeOut) : 0f;
    }
}
