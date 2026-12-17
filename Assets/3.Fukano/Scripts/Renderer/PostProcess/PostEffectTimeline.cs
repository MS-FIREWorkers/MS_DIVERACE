
// ==================================================
// File: PostEffectTimeline.cs
// Created: 2026/11/11
// Author: Fukano
// Summary: Time.deltaTimeを使用した秒単位の共通Fade制御
// ==================================================

using System;
using System.Collections;
using UnityEngine;

// ==================================================
// PostEffectTimeline
// ==================================================

public static class PostEffectTimeline
{
    // ==================================================
    // Custom Functions
    // ==================================================

    // ----- Play Timeline -----

    public static IEnumerator Play(
        float fadeInSeconds,
        float holdSeconds,
        float fadeOutSeconds,
        float maximumIntensity,
        Action<float> applyIntensity,
        bool keepPlaying = false)
    {
        if (applyIntensity == null)
        {
            Debug.LogError(
                "[Error] PostEffectTimeline: " +
                "Intensity callback is null.");
            yield break;
        }

        fadeInSeconds = Math.Max(0f, fadeInSeconds);
        holdSeconds = Math.Max(0f, holdSeconds);
        fadeOutSeconds = Math.Max(0f, fadeOutSeconds);
        double totalSeconds = keepPlaying ? fadeInSeconds : (double)fadeInSeconds + holdSeconds + fadeOutSeconds;
        double elapsedSeconds = 0;

        // 開始時点の値を適用。Fade Inが0なら即座に最大強度から始める。
        applyIntensity(keepPlaying && fadeInSeconds <= 0f ? maximumIntensity :
            PostEffectEnvelope.Evaluate(0, fadeInSeconds, holdSeconds, fadeOutSeconds, maximumIntensity));
        while (elapsedSeconds < totalSeconds)
        {
            yield return null;
            // 実際に経過したゲーム内秒数を加算。timeScaleが0なら演出も停止する。
            elapsedSeconds = Math.Min(totalSeconds, elapsedSeconds + Math.Max(0f, Time.deltaTime));
            applyIntensity(keepPlaying ? maximumIntensity * (float)(elapsedSeconds / fadeInSeconds) :
                PostEffectEnvelope.Evaluate(elapsedSeconds, fadeInSeconds, holdSeconds, fadeOutSeconds, maximumIntensity));
        }
        // 維持モードではコルーチンだけを終了し、強度は最大値のまま残す。
        applyIntensity(keepPlaying ? maximumIntensity : 0.0f);
    }
}
