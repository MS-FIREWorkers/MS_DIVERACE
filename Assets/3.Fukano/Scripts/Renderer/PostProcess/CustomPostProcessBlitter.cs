// ==================================================
// File: CustomPostProcessBlitter.cs
// Created: 2026/10/22
// Author: Fukano
// Summary: Render Graph用フルスクリーン描画ユーティリティ
// ==================================================

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// ==================================================
// CustomPostProcessBlitter
// ==================================================

public static class CustomPostProcessBlitter
{
    private static readonly int EffectDepthId = Shader.PropertyToID("_MS41EffectDepthTexture");
    private static readonly int SceneDepthId = Shader.PropertyToID("_MS41SceneDepthFallback");
    private static readonly int HasSceneDepthId = Shader.PropertyToID("_MS41HasSceneDepthFallback");
    // ==================================================
    // Variables
    // ==================================================

    private class PassData
    {
        public TextureHandle source;
        public Material material;
        public int materialPass;
        public TextureHandle depth;
        public TextureHandle sceneDepthFallback;
        public bool requiresDepth;
    }

    // ==================================================
    // Custom Functions
    // ==================================================

    // 通常のColor専用Blit
    public static TextureHandle AddBlitPass(
        RenderGraph renderGraph,
        TextureHandle source,
        RenderTextureDescriptor descriptor,
        Material material,
        int materialPass,
        string passName)
    {
        return AddBlitPassInternal(
            renderGraph,
            source,
            default,
            default,
            false,
            descriptor,
            material,
            materialPass,
            passName
        );
    }

    // Depth対応Blit
    public static TextureHandle AddBlitPass(
        RenderGraph renderGraph,
        TextureHandle source,
        TextureHandle depth,
        RenderTextureDescriptor descriptor,
        Material material,
        int materialPass,
        string passName)
    {
        return AddBlitPassInternal(
            renderGraph,
            source,
            depth,
            default,
            true,
            descriptor,
            material,
            materialPass,
            passName
        );
    }

    // ==================================================
    // Internal Blit
    // ==================================================

    public static TextureHandle AddBlitPass(RenderGraph renderGraph, TextureHandle source,
        TextureHandle depth, TextureHandle sceneDepthFallback, RenderTextureDescriptor descriptor,
        Material material, int materialPass, string passName)
    {
        return AddBlitPassInternal(renderGraph, source, depth, sceneDepthFallback, true,
            descriptor, material, materialPass, passName);
    }

    private static TextureHandle AddBlitPassInternal(
        RenderGraph renderGraph,
        TextureHandle source,
        TextureHandle depth,
        TextureHandle sceneDepthFallback,
        bool requiresDepth,
        RenderTextureDescriptor descriptor,
        Material material,
        int materialPass,
        string passName)
    {
        if (!source.IsValid() || material == null)
            return source;

        if (materialPass < 0 ||
            materialPass >= material.passCount)
            return source;

        if (requiresDepth && !depth.IsValid())
            return source;

        TextureHandle destination =
            UniversalRenderer.CreateRenderGraphTexture(
                renderGraph,
                descriptor,
                passName + "_Texture",
                false
            );

        using (var builder =
            renderGraph.AddRasterRenderPass<PassData>(
                passName,
                out var passData))
        {
            passData.source = source;
            passData.material = material;
            passData.materialPass = materialPass;
            passData.depth = depth;
            passData.sceneDepthFallback = sceneDepthFallback;
            passData.requiresDepth = requiresDepth;

            builder.UseTexture(
                source,
                AccessFlags.Read
            );

            if (requiresDepth)
            {
                builder.AllowGlobalStateModification(true);
                builder.UseTexture(
                    depth,
                    AccessFlags.Read
                );
                if (sceneDepthFallback.IsValid())
                    builder.UseTexture(sceneDepthFallback, AccessFlags.Read);
            }

            builder.SetRenderAttachment(
                destination,
                0,
                AccessFlags.Write
            );

            builder.SetRenderFunc(
                (PassData data, RasterGraphContext context) =>
                {
                    if (data.requiresDepth)
                    {
                        // 依存関係の宣言だけでなく、実際にShaderが読む深度も明示する。
                        // URP共通の_CameraDepthTextureは上書きせず、Fog専用の入力を使う。
                        context.cmd.SetGlobalTexture(EffectDepthId, data.depth);
                        bool hasFallback = data.sceneDepthFallback.IsValid();
                        context.cmd.SetGlobalTexture(SceneDepthId, hasFallback ? data.sceneDepthFallback : data.depth);
                        context.cmd.SetGlobalFloat(HasSceneDepthId, hasFallback ? 1f : 0f);
                    }
                    Blitter.BlitTexture(
                        context.cmd,
                        data.source,
                        new Vector4(1, 1, 0, 0),
                        data.material,
                        data.materialPass
                    );
                }
            );
        }

        return destination;
    }
}
