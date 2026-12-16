// ==================================================
// File: PostEffectManager.Overlay.cs
// Created: 2026/11/11
// Author: Fukano
// Summary: Overlayの公開APIと実行時操作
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

    public static void PlayOverlay(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        Color overlayColor,
        float intensity,
        OverlayEffect.BlendMode blendMode =
            OverlayEffect.BlendMode.Normal,
        bool? keepPlaying = null)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartOverlayEffectInternal(
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            overlayColor,
            intensity,
            blendMode,
            keepPlaying
        );
    }

    public static void PlayOverlay(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        Color overlayColor,
        float intensity,
        OverlayEffect.BlendMode blendMode =
            OverlayEffect.BlendMode.Normal,
        bool? keepPlaying = null)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StartOverlayByIdInternal(
            effectId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            overlayColor,
            intensity,
            blendMode,
            keepPlaying
        );
    }

    public static void StopOverlay()
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopOverlayEffectInternal();
    }

    public static void StopOverlay(string effectId)
    {
        if (!TryGetManager(out PostEffectManager manager))
            return;

        manager.StopOverlayByIdInternal(effectId);
    }

    private void StopOverlayEffectInternal()
    {
        StopOverlayByIdInternal(DefaultOverlayId);
    }

    private void StopOverlayByIdInternal(string effectId)
    {
        _runtimeController?.Stop<OverlayEffect>(effectId);
    }

    // ==================================================
    // Overlay Effect Control
    // ==================================================

    private void StartOverlayEffectInternal(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        Color overlayColor,
        float intensity,
        OverlayEffect.BlendMode blendMode,
        bool? keepPlaying)
    {
        StartOverlayByIdInternal(
            DefaultOverlayId,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            overlayColor,
            intensity,
            blendMode,
            keepPlaying
        );
    }

    private void StartOverlayByIdInternal(
        string effectId,
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        Color overlayColor,
        float intensity,
        OverlayEffect.BlendMode blendMode,
        bool? keepPlaying)
    {
        OverlayEffect sourceEffect =
            GetEffectInternal<OverlayEffect>();

        if (sourceEffect == null || _runtimeController == null)
            return;

        _runtimeController.Play(
            effectId,
            sourceEffect,
            fadeInSeconds,
            holdSeconds,
            fadeOutSeconds,
            Mathf.Clamp01(intensity),

            // ----- Setup Parameters -----

            effect =>
            {
                effect.SetOverlayParameters(
                    overlayColor,
                    blendMode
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

}
