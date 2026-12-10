using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// カメラを重ねる前の背景深度を保存し、キャラ用カメラで失われた背景のFogを復元する。
public sealed class SkyshaftSceneDepthPass : ScriptableRenderPass
{
    sealed class PassData { public TextureHandle source; }

    public SkyshaftSceneDepthPass()
    {
        renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        ConfigureInput(ScriptableRenderPassInput.Depth);
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        var camera = frameData.Get<UniversalCameraData>();
        var resources = frameData.Get<UniversalResourceData>();
        if (!resources.cameraDepthTexture.IsValid()) return;
        var destination = SkyshaftCharacterView.PrepareSceneDepthCapture(camera.camera, camera.cameraTargetDescriptor);
        if (destination == null) return;

        var target = renderGraph.ImportTexture(destination);
        using var builder = renderGraph.AddRasterRenderPass<PassData>("Skyshaft Preserve Scene Depth", out var data);
        data.source = resources.cameraDepthTexture;
        builder.UseTexture(data.source, AccessFlags.Read);
        builder.SetRenderAttachment(target, 0, AccessFlags.Write);
        // 別カメラのRenderGraphで使うため、このコピーを未使用扱いで削除させない。
        builder.AllowPassCulling(false);
        builder.SetRenderFunc((PassData pass, RasterGraphContext context) =>
            Blitter.BlitTexture(context.cmd, pass.source, new Vector4(1, 1, 0, 0), 0, false));
        SkyshaftCharacterView.MarkSceneDepthCaptured(camera.camera);
    }
}
