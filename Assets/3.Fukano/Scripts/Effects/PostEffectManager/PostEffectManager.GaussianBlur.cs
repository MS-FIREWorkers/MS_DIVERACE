// ==================================================
// File: PostEffectManager.GaussianBlur.cs
// Created: 2026/11/11
// Author: Fukano
// Summary: GaussianBlurの公開APIと実行時操作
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

    public static void PlayGaussianBlur(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float blurRadius,
        float blurStrength,
        int iterations = 1,
        bool? keepPlaying = null)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartGaussianBlurEffectInternal(
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            blurRadius,
            blurStrength,
            iterations,
            keepPlaying
        );
    }

    public static void StopGaussianBlur()
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopGaussianBlurEffectInternal();
    }


    // ==================================================
    // Gaussian Blur By ID Public API
    // ==================================================

    // ----- Play Gaussian Blur By ID -----

    public static void PlayGaussianBlur(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float blurRadius,
        float blurStrength,
        int iterations = 1,
        bool? keepPlaying = null)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartGaussianBlurByIdInternal(
            effectId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            blurRadius,
            blurStrength,
            iterations,
            keepPlaying
        );
    }

    // ----- Stop Gaussian Blur By ID -----

    public static void StopGaussianBlur(string effectId)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopGaussianBlurByIdInternal(effectId);
    }


    // ==================================================
    // Gaussian Blur Effect Control
    // ==================================================

    // ----- Start Default Gaussian Blur -----

    private void StartGaussianBlurEffectInternal(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float blurRadius,
        float blurStrength,
        int iterations,
        bool? keepPlaying)
    {
        StartGaussianBlurByIdInternal(
            DefaultGaussianBlurId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            blurRadius,
            blurStrength,
            iterations,
            keepPlaying
        );
    }

    // ----- Stop Default Gaussian Blur -----

    private void StopGaussianBlurEffectInternal()
    {
        _runtimeController?.Stop<GaussianBlurEffect>(DefaultGaussianBlurId);
    }



    // ==================================================
    // Multiple Gaussian Blur Control
    // ==================================================

    // ----- Start Gaussian Blur By ID -----

    private void StartGaussianBlurByIdInternal(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float blurRadius,
        float blurStrength,
        int iterations,
        bool? keepPlaying)
    {
        // ----- Get Source Effect -----

        GaussianBlurEffect sourceEffect =
            GetEffectInternal<GaussianBlurEffect>();

        if (sourceEffect == null || _runtimeController == null)
            return;

        // ----- Play Runtime Effect -----

        _runtimeController.Play(
            effectId,
            sourceEffect,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            Mathf.Clamp01(blurStrength),

            // ----- Setup Parameters -----

            effect =>
            {
                effect.SetBlurParameters(
                    blurRadius,
                    iterations
                );
            },

            // ----- Apply Strength -----

            (effect, value) =>
            {
                effect.SetBlurStrength(value);
            },
            keepPlaying
        );
    }

    // ----- Stop Gaussian Blur By ID -----

    private void StopGaussianBlurByIdInternal(string effectId)
    {
        _runtimeController?.Stop<GaussianBlurEffect>(effectId);
    }


}
