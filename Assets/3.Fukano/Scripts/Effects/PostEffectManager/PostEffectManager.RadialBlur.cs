// ==================================================
// File: PostEffectManager.RadialBlur.cs
// Created: 2026/11/11
// Author: Fukano
// Summary: RadialBlurの公開APIと実行時操作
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

    // intensity：正は中心から外へ、負は外から中心へ。時間指定は秒。
    public static void PlayRadialBlur(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float intensity,
        Vector2 center,
        float innerRadius = 0.1f,
        float outerRadius = 1.0f,
        int sampleCount = 12,
        float falloff = 0.15f,
        bool? keepPlaying = null)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartRadialBlurEffectInternal(
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            intensity,
            center,
            innerRadius,
            outerRadius,
            sampleCount,
            falloff,
            keepPlaying
        );
    }

    public static void StopRadialBlur()
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopRadialBlurEffectInternal();
    }


    // ==================================================
    // Radial Blur By ID Public API
    // ==================================================

    // ----- Play Radial Blur By ID -----

    public static void PlayRadialBlur(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float intensity,
        Vector2 center,
        float innerRadius = 0.1f,
        float outerRadius = 1.0f,
        int sampleCount = 12,
        float falloff = 0.15f,
        bool? keepPlaying = null)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartRadialBlurByIdInternal(
            effectId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            intensity,
            center,
            innerRadius,
            outerRadius,
            sampleCount,
            falloff,
            keepPlaying
        );
    }

    // ----- Stop Radial Blur By ID -----

    public static void StopRadialBlur(string effectId)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopRadialBlurByIdInternal(effectId);
    }

    // ----- Play Continuous Radial Blur -----
    public static bool PlayRadialBlurContinuous(string effectId, Vector2 center, float intensity = 0.0f, float innerRadius = 0.1f, float outerRadius = 1.0f, int sampleCount = 12, float falloff = 0.15f)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return false;

        return manager.StartRadialBlurContinuousInternal(effectId, intensity, center, innerRadius, outerRadius, sampleCount, falloff);
    }

    // ----- Set Radial Blur Intensity -----
    public static bool SetRadialBlurIntensity(string effectId, float intensity)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return false;

        if (manager._runtimeController == null)
            return false;

        return manager._runtimeController.SetIntensity<RadialBlurEffect>(effectId, intensity);
    }

    // ==================================================
    // Radial Blur Effect Control
    // ==================================================

    // ----- Start Default Radial Blur -----

    private void StartRadialBlurEffectInternal(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float intensity,
        Vector2 center,
        float innerRadius,
        float outerRadius,
        int sampleCount,
        float falloff,
        bool? keepPlaying)
    {
        StartRadialBlurByIdInternal(
            DefaultRadialBlurId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            intensity,
            center,
            innerRadius,
            outerRadius,
            sampleCount,
            falloff,
            keepPlaying
        );
    }

    // ----- Stop Default Radial Blur -----

    private void StopRadialBlurEffectInternal()
    {
        StopRadialBlurByIdInternal(DefaultRadialBlurId);
    }


    // ==================================================
    // Multiple Radial Blur Control
    // ==================================================

    // ----- Start Radial Blur By ID -----

    private void StartRadialBlurByIdInternal(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float intensity,
        Vector2 center,
        float innerRadius,
        float outerRadius,
        int sampleCount,
        float falloff,
        bool? keepPlaying)
    {
        // ----- Get Source Effect -----

        RadialBlurEffect sourceEffect = GetEffectInternal<RadialBlurEffect>();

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
                effect.SetRadialBlurParameters(
                    center,
                    innerRadius,
                    outerRadius,
                    sampleCount,
                    falloff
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

    // ----- Stop Radial Blur By ID -----

    private void StopRadialBlurByIdInternal(string effectId)
    {
        _runtimeController?.Stop<RadialBlurEffect>(effectId);
    }

    // ----- Start Continuous Radial Blur -----
    private bool StartRadialBlurContinuousInternal(string effectId, float intensity, Vector2 center, float innerRadius, float outerRadius, int sampleCount, float falloff)
    {
        RadialBlurEffect sourceEffect = GetEffectInternal<RadialBlurEffect>();

        if (sourceEffect == null || _runtimeController == null)
            return false;

        return _runtimeController.PlayContinuous(
            effectId, sourceEffect, Mathf.Clamp(intensity, -1.0f, 1.0f),
            effect =>
            {
                effect.SetRadialBlurParameters(center, innerRadius, outerRadius, sampleCount, falloff);
            },
            (effect, value) =>
            {
                effect.SetIntensity(value);
            }
        );
    }
}
