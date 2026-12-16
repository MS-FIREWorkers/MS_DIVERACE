// ==================================================
// File: CustomPostProcessExclusionMaskPass.cs
// Created: 2026/10/29
// Author:
// Summary: Render Graphでポストプロセス除外マスクを生成
// ==================================================

using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// ==================================================
// CustomPostProcessExclusionMaskPass
// ==================================================

public static class CustomPostProcessExclusionMaskPass
{
    // ==================================================
    // Variables
    // ==================================================

    // ----- Shader Tags -----

    private static readonly ShaderTagId[] ShaderTags =
    {
        new ShaderTagId("UniversalForward"),
        new ShaderTagId("UniversalForwardOnly"),
        new ShaderTagId("SRPDefaultUnlit")
    };

    // ----- Pass Data -----

    private class PassData
    {
        public RendererListHandle rendererList;
        public readonly List<Renderer> remappedRenderers = new();
        public readonly List<(Renderer renderer, int submesh)> remappedDraws = new();
        public Material material;
    }

    // ==================================================
    // Custom Functions
    // ==================================================

    // ----- Mask Generation -----

    public static TextureHandle CreateMask(
        RenderGraph renderGraph,
        ContextContainer frameData,
        RenderTextureDescriptor descriptor,
        TextureHandle depth,
        LayerMask excludedLayers,
        Material maskMaterial,
        HashSet<Renderer> additionalTargets = null)
    {
        if (maskMaterial == null || !depth.IsValid() ||
            (excludedLayers.value == 0 && (additionalTargets == null || additionalTargets.Count == 0)))
        {
            return TextureHandle.nullHandle;
        }

        UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
        UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();

        // ----- Create Mask Texture -----

        RenderTextureDescriptor maskDescriptor = descriptor;

        maskDescriptor.colorFormat = RenderTextureFormat.ARGB32;
        maskDescriptor.depthBufferBits = 0;
        maskDescriptor.msaaSamples = 1;

        TextureHandle mask =
            UniversalRenderer.CreateRenderGraphTexture(
                renderGraph,
                maskDescriptor,
                "MS41_ExclusionMask",
                true
            );

        // ----- Drawing Settings -----

        SortingSettings sortingSettings = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.CommonOpaque };
        DrawingSettings drawingSettings = new DrawingSettings(ShaderTags[0], sortingSettings);

        for (int i = 1; i < ShaderTags.Length; i++)
        {
            drawingSettings.SetShaderPassName(i, ShaderTags[i]);
        }

        drawingSettings.overrideMaterial = maskMaterial;
        drawingSettings.overrideMaterialPassIndex = 0;

        // ----- Filtering Settings -----

        FilteringSettings filteringSettings =
            new FilteringSettings(
                RenderQueueRange.opaque,
                excludedLayers
            );

        // ----- Renderer List -----

        RendererListParams rendererListParams =
            new RendererListParams(
                renderingData.cullResults,
                drawingSettings,
                filteringSettings
            );

        RendererListHandle rendererList =
            excludedLayers.value != 0 ? renderGraph.CreateRendererList(rendererListParams) : default;

        // ----- Raster Pass -----

        using (var builder = renderGraph.AddRasterRenderPass<PassData>("MS41 Exclusion Mask", out PassData passData))
        {
            passData.rendererList = rendererList;
            passData.material = maskMaterial;
            passData.remappedRenderers.Clear();
            passData.remappedDraws.Clear();
            SkyshaftCharacterView.CollectRemappedExcludedRenderers(cameraData.camera, excludedLayers.value, passData.remappedRenderers);
            // 効果ごとの対象を Layer 除外と同じマスクに描く。
            if (additionalTargets != null)
                passData.remappedRenderers.AddRange(additionalTargets);
            var materials = new List<Material>();
            foreach (var target in passData.remappedRenderers)
            {
                Mesh mesh = target is SkinnedMeshRenderer skinned ? skinned.sharedMesh :
                    target is MeshRenderer && target.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (mesh == null || target.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                target.GetSharedMaterials(materials);
                int count = Mathf.Min(mesh.subMeshCount, materials.Count);
                for (int i = 0; i < count; i++)
                    if (materials[i] != null && materials[i].renderQueue <= 2500)
                        passData.remappedDraws.Add((target, i));
            }
            if (rendererList.IsValid())
                builder.UseRendererList(rendererList);

            builder.SetRenderAttachment(
                mask,
                0,
                AccessFlags.Write
            );

            builder.SetRenderAttachmentDepth(
                depth,
                AccessFlags.Read
            );

            builder.SetRenderFunc(
                (PassData data, RasterGraphContext context) =>
                {
                    if (data.rendererList.IsValid())
                        context.cmd.DrawRendererList(data.rendererList);
                    // キャラ用カメラの一時レイヤー変更に左右されず、元の除外設定を維持する。
                    foreach (var draw in data.remappedDraws)
                        context.cmd.DrawRenderer(draw.renderer, data.material, draw.submesh, 0);
                }
            );
        }

        return mask;
    }
}
