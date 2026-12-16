// ==================================================
// File: PostEffectManager.LensDistortion.cs
// Created: 2026/11/11
// Author: Fukano
// Summary: LensDistortionの公開APIと実行時操作
// ==================================================

using UnityEngine;

// ==================================================
// PostEffectManager
// ==================================================

public partial class PostEffectManager
{
    // ==================================================
    // Static Public API
    // ==================================================

    public static void PlayLensDistortion(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float intensity,
        Vector2 center,
        float scale = 1.0f,
        LensDistortionEffect.RangeMode rangeMode = LensDistortionEffect.RangeMode.Full,
        float rangeRadius = 0.5f,
        float innerRadius = 0.2f,
        float edgeSoftness = 0.05f,
        bool? keepPlaying = null)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartLensDistortionEffectInternal(
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            intensity,
            center,
            scale,
            rangeMode,
            rangeRadius,
            innerRadius,
            edgeSoftness,
            keepPlaying
        );
    }

    public static void StopLensDistortion()
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopLensDistortionEffectInternal();
    }


    // ==================================================
    // Lens Distortion By ID Public API
    // ==================================================

    // ----- Play Lens Distortion By ID -----

    public static void PlayLensDistortion(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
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
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartLensDistortionByIdInternal(
            effectId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            intensity,
            center,
            scale,
            rangeMode,
            rangeRadius,
            innerRadius,
            edgeSoftness,
            keepPlaying
        );
    }

    // ----- Stop Lens Distortion By ID -----

    public static void StopLensDistortion(string effectId)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopLensDistortionByIdInternal(effectId);
    }


    // ==================================================
    // Lens Distortion Effect Control
    // ==================================================

    // ----- Start Default Lens Distortion -----

    private void StartLensDistortionEffectInternal(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float intensity,
        Vector2 center,
        float scale,
        LensDistortionEffect.RangeMode rangeMode,
        float rangeRadius,
        float innerRadius,
        float edgeSoftness,
        bool? keepPlaying)
    {
        StartLensDistortionByIdInternal(
            DefaultLensDistortionId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            intensity,
            center,
            scale,
            rangeMode,
            rangeRadius,
            innerRadius,
            edgeSoftness,
            keepPlaying
        );
    }

    // ----- Stop Default Lens Distortion -----

    private void StopLensDistortionEffectInternal()
    {
        StopLensDistortionByIdInternal(DefaultLensDistortionId);
    }



    // ==================================================
    // Multiple Lens Distortion Control
    // ==================================================

    // ----- Start Lens Distortion By ID -----

    private void StartLensDistortionByIdInternal(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float intensity,
        Vector2 center,
        float scale,
        LensDistortionEffect.RangeMode rangeMode,
        float rangeRadius,
        float innerRadius,
        float edgeSoftness,
        bool? keepPlaying)
    {
        // ----- Get Source Effect -----

        LensDistortionEffect sourceEffect =
            GetEffectInternal<LensDistortionEffect>();

        if (sourceEffect == null || _runtimeController == null)
            return;

        // ----- Play Runtime Effect -----

        _runtimeController.Play(
            effectId,
            sourceEffect,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            Mathf.Clamp(intensity, -1.0f, 1.0f),

            // ----- Setup Parameters -----

            effect =>
            {
                effect.SetLensDistortionParameters(
                    center,
                    scale,
                    rangeMode,
                    rangeRadius,
                    innerRadius,
                    edgeSoftness
                );
            },

            // ----- Apply Intensity -----

            (effect, value) =>
            {
                effect.SetIntensity(value);
            },
            keepPlaying
        );
    }

    // ----- Stop Lens Distortion By ID -----

    private void StopLensDistortionByIdInternal(string effectId)
    {
        _runtimeController?.Stop<LensDistortionEffect>(effectId);
    }

}
