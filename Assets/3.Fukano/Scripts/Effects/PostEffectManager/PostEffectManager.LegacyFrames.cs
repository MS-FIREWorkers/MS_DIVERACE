using UnityEngine;

// 他フォルダの既存呼び出し用。新規呼び出しはfloat型の秒数（例：0.5f）を指定する。
public partial class PostEffectManager
{
    public const float LegacyTimingFramesPerSecond = 60f;

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayFog(
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        Color fogColor,
        float startDistance,
        float endDistance,
        float density,
        float intensity,
        FogEffect.FogMode fogMode = FogEffect.FogMode.Linear,
        bool? keepPlaying = null)
    {
        PlayFog(fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, fogColor, startDistance, endDistance, density, intensity, fogMode, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayFog(
        string effectId,
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        Color fogColor,
        float startDistance,
        float endDistance,
        float density,
        float intensity,
        FogEffect.FogMode fogMode = FogEffect.FogMode.Linear,
        bool? keepPlaying = null)
    {
        PlayFog(effectId, fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, fogColor, startDistance, endDistance, density, intensity, fogMode, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayGaussianBlur(
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        float blurRadius,
        float blurStrength,
        int iterations = 1,
        bool? keepPlaying = null)
    {
        PlayGaussianBlur(fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, blurRadius, blurStrength, iterations, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayGaussianBlur(
        string effectId,
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        float blurRadius,
        float blurStrength,
        int iterations = 1,
        bool? keepPlaying = null)
    {
        PlayGaussianBlur(effectId, fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, blurRadius, blurStrength, iterations, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayLensDistortion(
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        float intensity,
        Vector2 center,
        float scale = 1.0f,
        LensDistortionEffect.RangeMode rangeMode = LensDistortionEffect.RangeMode.Full,
        float rangeRadius = 0.5f,
        float innerRadius = 0.2f,
        float edgeSoftness = 0.05f,
        bool? keepPlaying = null)
    {
        PlayLensDistortion(fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, intensity, center, scale, rangeMode, rangeRadius, innerRadius, edgeSoftness, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayLensDistortion(
        string effectId,
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        float intensity,
        Vector2 center,
        float scale = 1.0f,
        LensDistortionEffect.RangeMode rangeMode =
            LensDistortionEffect.RangeMode.Full,
        float rangeRadius = 0.5f,
        float innerRadius = 0.2f,
        float edgeSoftness = 0.05f,
        bool? keepPlaying = null)
    {
        PlayLensDistortion(effectId, fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, intensity, center, scale, rangeMode, rangeRadius, innerRadius, edgeSoftness, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayOverlay(
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        Color overlayColor,
        float intensity,
        OverlayEffect.BlendMode blendMode =
            OverlayEffect.BlendMode.Normal,
        bool? keepPlaying = null)
    {
        PlayOverlay(fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, overlayColor, intensity, blendMode, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayOverlay(
        string effectId,
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        Color overlayColor,
        float intensity,
        OverlayEffect.BlendMode blendMode =
            OverlayEffect.BlendMode.Normal,
        bool? keepPlaying = null)
    {
        PlayOverlay(effectId, fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, overlayColor, intensity, blendMode, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayRadialBlur(
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        float intensity,
        Vector2 center,
        float innerRadius = 0.1f,
        float outerRadius = 1.0f,
        int sampleCount = 12,
        float falloff = 0.15f,
        bool? keepPlaying = null)
    {
        PlayRadialBlur(fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, intensity, center, innerRadius, outerRadius, sampleCount, falloff, keepPlaying);
    }

    // 既存の整数フレーム指定は60fps基準で秒へ変換し、同じdeltaTime制御へ渡す。
    public static void PlayRadialBlur(
        string effectId,
        int fadeInFrames,
        int holdFrames,
        int fadeOutFrames,
        float intensity,
        Vector2 center,
        float innerRadius = 0.1f,
        float outerRadius = 1.0f,
        int sampleCount = 12,
        float falloff = 0.15f,
        bool? keepPlaying = null)
    {
        PlayRadialBlur(effectId, fadeInFrames / LegacyTimingFramesPerSecond, holdFrames / LegacyTimingFramesPerSecond, fadeOutFrames / LegacyTimingFramesPerSecond, intensity, center, innerRadius, outerRadius, sampleCount, falloff, keepPlaying);
    }
}
