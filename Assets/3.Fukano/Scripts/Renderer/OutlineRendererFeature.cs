// ==================================================
// File: OutlineRendererFeature.cs
// Created: 2026/10/14
// Author: 深野大輝
// Summary: URP RenderGraphで輪郭線を画面合成し、OutlineTargetの内側への描画を防ぐ。
// ==================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;

public class OutlineRendererFeature : ScriptableRendererFeature
{
    // ==================================================
    // ----- Variables -----
    // ==================================================

    [Header("Outline Settings")]
    [Tooltip("アウトラインを描画するレイヤー")]
    [SerializeField, FormerlySerializedAs("outlineLayer")]
    private LayerMask _outlineLayer = ~0;

    [SerializeField] private Shader _silhouetteCompositeShader;
    [SerializeField] private Shader _outlineTargetMaskShader;
    [SerializeField] private Color _silhouetteColor = Color.black;

    private Material _silhouetteComposite;
    private Material _outlineTargetInterior;
    private readonly Material[] _outlineTargetMasks = new Material[4];
    private OutlineRenderPass _outlinePass;
    private OutlineRenderPass _outlineCompositePass;

    // ==================================================
    // ----- Unity / URP Events -----
    // ==================================================

    public override void Create()
    {
        CoreUtils.Destroy(_silhouetteComposite);
        _silhouetteComposite = _silhouetteCompositeShader != null
            ? CoreUtils.CreateEngineMaterial(_silhouetteCompositeShader)
            : null;
        CoreUtils.Destroy(_outlineTargetInterior);
        _outlineTargetInterior = _outlineTargetMaskShader != null
            ? CoreUtils.CreateEngineMaterial(_outlineTargetMaskShader)
            : null;
        if (_outlineTargetInterior != null)
        {
            // 内側を除外するための投影マスク。部品同士の深度差で穴を作らない。
            _outlineTargetInterior.SetVector("_WidthCoverage", Vector4.one);
            _outlineTargetInterior.SetFloat("_ZTest", (float)CompareFunction.Always);
        }
        for (int i = 0; i < _outlineTargetMasks.Length; i++)
        {
            CoreUtils.Destroy(_outlineTargetMasks[i]);
            _outlineTargetMasks[i] = null;
            if (_outlineTargetMaskShader == null)
                continue;

            Vector4 coverage = Vector4.zero;
            coverage[i] = 1.0f;
            Material mask = CoreUtils.CreateEngineMaterial(_outlineTargetMaskShader);
            mask.SetVector("_WidthCoverage", coverage);
            _outlineTargetMasks[i] = mask;
        }
        _outlinePass = new OutlineRenderPass
        {
            // 深度が残っている段階で輪郭を記録し、ポストエフェクト後まで画像を保持する。
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents
        };
        _outlineCompositePass = new OutlineRenderPass(_outlinePass)
        {
            // AfterPostProcessingの末尾、最終Blit/UIより前に合成する。
            renderPassEvent = (RenderPassEvent)((int)RenderPassEvent.AfterRendering - 1)
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // 材質のプレビューや反射画像へ線を焼き込まず、ゲーム画面とSceneビューだけに出す。
        CameraType cameraType = renderingData.cameraData.cameraType;
        if (cameraType != CameraType.Game && cameraType != CameraType.SceneView)
            return;

        if (_outlinePass == null)
        {
            Debug.LogError("[Error] OutlineRenderPassが初期化されていません。");
            return;
        }

        Material composite = _silhouetteComposite;
        if (composite != null)
            composite.SetColor("_SilhouetteColor", _silhouetteColor);

        _outlinePass.Setup(_outlineLayer, composite, _outlineTargetMasks, _outlineTargetInterior);
        _outlineCompositePass.Setup(_outlineLayer, composite, _outlineTargetMasks, _outlineTargetInterior);
        renderer.EnqueuePass(_outlinePass);
        renderer.EnqueuePass(_outlineCompositePass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_silhouetteComposite);
        _silhouetteComposite = null;
        CoreUtils.Destroy(_outlineTargetInterior);
        _outlineTargetInterior = null;
        for (int i = 0; i < _outlineTargetMasks.Length; i++)
        {
            CoreUtils.Destroy(_outlineTargetMasks[i]);
            _outlineTargetMasks[i] = null;
        }
        _outlinePass = null;
        _outlineCompositePass = null;
    }

    // ==================================================
    // ----- Render Pass -----
    // ==================================================

    private class OutlineRenderPass : ScriptableRenderPass
    {
        private readonly OutlineRenderPass _capturePass;
        public OutlineRenderPass() { }
        public OutlineRenderPass(OutlineRenderPass capturePass) { _capturePass = capturePass; }

        private sealed class CapturedOutline
        {
            public TextureHandle mask, wideMask, geometry, interior;
        }

        // カメラごとのRenderGraph内でのみ共有し、次フレームや別カメラへ持ち越さない。
        private sealed class OutlineFrameData : ContextItem
        {
            public OutlineFrameData() { }
            public readonly Dictionary<OutlineRenderPass, CapturedOutline> captures = new();
            public override void Reset() { captures.Clear(); }
        }
        // ==================================================
        // ----- Variables -----
        // ==================================================

        private LayerMask _layerMask;
        private readonly ShaderTagId _outlineShaderTag = new("ToonOutline");
        private readonly ShaderTagId _silhouetteShaderTag = new("ToonSilhouetteMask");
        private Material _composite;
        private Material[] _targetMasks;
        private Material _targetInterior;
        private static readonly int WideMaskId = Shader.PropertyToID("_OutlineWideMask");
        private static readonly int HasWideMaskId = Shader.PropertyToID("_OutlineHasWideMask");
        private static readonly int GeometryId = Shader.PropertyToID("_OutlineGeometry");
        private static readonly int InteriorId = Shader.PropertyToID("_OutlineInteriorMask");
        private static readonly int HasInteriorId = Shader.PropertyToID("_OutlineHasInteriorMask");
        private readonly List<Renderer> _targetRenderers = new();
        private readonly List<Material> _sourceMaterials = new();

        private class TargetMaskPassData
        {
            public readonly List<(Renderer renderer, Material mask, int submesh)> draws = new();
        }

        private class PassData
        {
            public RendererListHandle rendererList;
        }

        private class CompositePassData
        {
            public TextureHandle mask;
            public TextureHandle wideMask;
            public TextureHandle geometry;
            public TextureHandle interior;
            public Material material;
        }

        // ==================================================
        // ----- Unity / URP Events -----
        // ==================================================

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            if (resourceData.isActiveTargetBackBuffer)
                return;

            if (_capturePass != null)
            {
                var outlines = frameData.GetOrCreate<OutlineFrameData>();
                if (_composite != null && outlines.captures.TryGetValue(_capturePass, out var captured))
                    RecordComposite(renderGraph, resourceData, captured);
                return;
            }

            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            FilteringSettings filteringSettings = new(RenderQueueRange.opaque, _layerMask);
            DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                _outlineShaderTag,
                renderingData,
                cameraData,
                lightData,
                cameraData.defaultOpaqueSortFlags
            );

            RendererListParams rendererListParams = new(
                renderingData.cullResults,
                drawingSettings,
                filteringSettings
            );

            if (_composite == null)
            {
                RecordGeometry(renderGraph, "Toon Outline Pass", resourceData.activeColorTexture,
                    resourceData.activeDepthTexture, rendererListParams);
                return;
            }

            // 膨張メッシュの線を画面へ直接描かず、最後の合成でキャラの内側を除外する。
            TextureDesc geometryDescriptor = renderGraph.GetTextureDesc(resourceData.activeColorTexture);
            geometryDescriptor.name = "Toon Outline Geometry";
            geometryDescriptor.format = GraphicsFormat.R16G16B16A16_SFloat;
            geometryDescriptor.clearBuffer = true;
            geometryDescriptor.clearColor = Color.clear;
            geometryDescriptor.bindTextureMS = false;
            TextureHandle geometry = renderGraph.CreateTexture(geometryDescriptor);
            RecordGeometry(renderGraph, "Draw Toon Outline Geometry", geometry,
                resourceData.activeDepthTexture, rendererListParams);

            drawingSettings.SetShaderPassName(0, _silhouetteShaderTag);
            rendererListParams = new RendererListParams(renderingData.cullResults, drawingSettings, filteringSettings);
            RecordSilhouette(renderGraph, resourceData, rendererListParams, cameraData.camera, geometry, frameData);
        }

        private static void RecordGeometry(RenderGraph renderGraph, string passName, TextureHandle color,
            TextureHandle depth, RendererListParams rendererListParams)
        {
            using var builder = renderGraph.AddRasterRenderPass<PassData>(passName, out var passData);
            passData.rendererList = renderGraph.CreateRendererList(rendererListParams);
            builder.UseRendererList(passData.rendererList);
            builder.SetRenderAttachment(color, 0);
            builder.SetRenderAttachmentDepth(depth, AccessFlags.Read);
            builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                context.cmd.DrawRendererList(data.rendererList));
        }

        private void RecordSilhouette(RenderGraph renderGraph, UniversalResourceData resources,
            RendererListParams rendererListParams, Camera camera, TextureHandle geometry, ContextContainer frameData)
        {
            TextureDesc maskDescriptor = renderGraph.GetTextureDesc(resources.activeColorTexture);
            maskDescriptor.name = "Toon Silhouette Mask";
            maskDescriptor.format = GraphicsFormat.R8G8B8A8_UNorm;
            maskDescriptor.clearBuffer = true;
            maskDescriptor.clearColor = Color.clear;
            maskDescriptor.bindTextureMS = false;
            TextureHandle mask = renderGraph.CreateTexture(maskDescriptor);

            RecordGeometry(renderGraph, "Draw Toon Silhouette Mask", mask,
                resources.activeDepthTexture, rendererListParams);
            RecordOutlineTargets(renderGraph, mask, resources.activeDepthTexture, camera, false);

            TextureHandle wideMask = default;
            if (_targetMasks[0] != null && OutlineTarget.HasWideTargets())
            {
                maskDescriptor.name = "Wide Outline Target Mask";
                wideMask = renderGraph.CreateTexture(maskDescriptor);
                RecordOutlineTargets(renderGraph, wideMask, resources.activeDepthTexture, camera, true);
            }

            TextureHandle interior = default;
            if (_targetInterior != null)
            {
                // 全サブメッシュ・全Rendererを同じマスクに統合。材質の境界を輪郭扱いしない。
                maskDescriptor.name = "Outline Target Interior Mask";
                interior = renderGraph.CreateTexture(maskDescriptor);
                RecordOutlineTargets(renderGraph, interior, default, camera, false, true);
            }

            frameData.GetOrCreate<OutlineFrameData>().captures[this] = new CapturedOutline
            { mask = mask, wideMask = wideMask, geometry = geometry, interior = interior };
        }

        private void RecordComposite(RenderGraph renderGraph, UniversalResourceData resources, CapturedOutline captured)
        {
            // 色合成・Fog・Blur・Volumeの後に線を重ね、線自体を再びぼかしたり染めたりしない。
            using var builder = renderGraph.AddRasterRenderPass<CompositePassData>(
                "Composite Toon Silhouette", out var passData);
            passData.mask = captured.mask;
            passData.wideMask = captured.wideMask;
            passData.geometry = captured.geometry;
            passData.interior = captured.interior;
            passData.material = _composite;
            builder.UseTexture(captured.mask, AccessFlags.Read);
            builder.UseTexture(captured.geometry, AccessFlags.Read);
            if (captured.interior.IsValid())
                builder.UseTexture(captured.interior, AccessFlags.Read);
            if (captured.wideMask.IsValid())
                builder.UseTexture(captured.wideMask, AccessFlags.Read);
            builder.AllowGlobalStateModification(true);
            builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
            builder.SetRenderFunc((CompositePassData data, RasterGraphContext context) =>
            {
                bool hasWideMask = data.wideMask.IsValid();
                context.cmd.SetGlobalFloat(HasWideMaskId, hasWideMask ? 1.0f : 0.0f);
                if (hasWideMask)
                    context.cmd.SetGlobalTexture(WideMaskId, data.wideMask);
                context.cmd.SetGlobalTexture(GeometryId, data.geometry);
                context.cmd.SetGlobalFloat(HasInteriorId, data.interior.IsValid() ? 1.0f : 0.0f);
                if (data.interior.IsValid())
                    context.cmd.SetGlobalTexture(InteriorId, data.interior);
                Blitter.BlitTexture(context.cmd, data.mask, new Vector4(1, 1, 0, 0), data.material, 0);
            });
        }

        private void RecordOutlineTargets(RenderGraph renderGraph, TextureHandle mask, TextureHandle depth,
            Camera camera, bool wide, bool interior = false)
        {
            // 内側マスクは対象0件でもクリア用Passを記録し、前フレームの絵を残さない。
            if (interior ? _targetInterior == null : (_targetMasks[0] == null || !OutlineTarget.HasActiveTargets))
                return;

            using var builder = renderGraph.AddRasterRenderPass<TargetMaskPassData>(
                "Draw Outline Targets", out var passData);
            passData.draws.Clear();
            foreach (OutlineTarget target in OutlineTarget.RegisteredTargets)
            {
                if (target == null || !target.EnableOutline || (!interior && (target.WidthPixels > 4) != wide))
                    continue;

                Transform targetRoot = target.TargetRoot;
                if (targetRoot == null)
                    continue;

                Material maskMaterial = interior ? _targetInterior : _targetMasks[(target.WidthPixels - 1) % _targetMasks.Length];
                targetRoot.GetComponentsInChildren(false, _targetRenderers);
                foreach (Renderer renderer in _targetRenderers)
                {
                    if (!renderer.enabled || renderer.forceRenderingOff ||
                        renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                        (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0)
                        continue;

#if UNITY_EDITOR
                    if (camera.cameraType == CameraType.SceneView &&
                        UnityEditor.SceneVisibilityManager.instance.IsHidden(renderer.gameObject))
                        continue;
#endif

                    Mesh mesh = renderer is SkinnedMeshRenderer skinned
                        ? skinned.sharedMesh
                        : renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter)
                            ? filter.sharedMesh
                            : null;
                    if (mesh == null)
                        continue;

                    renderer.GetSharedMaterials(_sourceMaterials);
                    int count = Mathf.Min(mesh.subMeshCount, _sourceMaterials.Count);
                    for (int submesh = 0; submesh < count; submesh++)
                    {
                        if (_sourceMaterials[submesh] != null)
                            passData.draws.Add((renderer, maskMaterial, submesh));
                    }
                }
            }
            _targetRenderers.Clear();
            _sourceMaterials.Clear();

            builder.SetRenderAttachment(mask, 0, wide || interior ? AccessFlags.Write : AccessFlags.ReadWrite);
            if (!interior)
                builder.SetRenderAttachmentDepth(depth, AccessFlags.Read);
            builder.SetRenderFunc((TargetMaskPassData data, RasterGraphContext context) =>
            {
                foreach (var draw in data.draws)
                    context.cmd.DrawRenderer(draw.renderer, draw.mask, draw.submesh, 0);
            });
        }

        // ==================================================
        // ----- Custom Methods -----
        // ==================================================

        public void Setup(LayerMask layer, Material composite, Material[] targetMasks, Material targetInterior)
        {
            _layerMask = layer;
            _composite = composite;
            _targetMasks = targetMasks;
            _targetInterior = targetInterior;
            requiresIntermediateTexture = composite != null;
        }
    }
}
