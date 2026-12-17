using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

// 背景 → 全画面の白 → キャラとUI、の順に描く。専用シェーダーは使わない。
// レイヤー変更は描画コールバック内だけで行い、物理更新時のレイヤーを変更しない。
public sealed class SkyshaftCharacterView
{
    static SkyshaftCharacterView owner;
    Camera source, whiteCamera, characterCamera;
    UniversalAdditionalCameraData sourceData;
    GameObject root;
    Transform character, whiteQuad;
    Material whiteMaterial;
    Renderer whiteRenderer;
    int renderLayer;
    float opacity;
    bool warned;
    bool preservePostEffects;
    RTHandle sceneDepth;
    int sceneDepthFrame = -1;
    readonly Dictionary<GameObject, int> layers = new Dictionary<GameObject, int>();
    readonly Dictionary<Renderer, bool> hidden = new Dictionary<Renderer, bool>();
    readonly Dictionary<Canvas, Camera> canvasCameras = new Dictionary<Canvas, Camera>();
    Canvas[] canvases = new Canvas[0];
    struct CameraState
    {
        public int mask;
        public CameraClearFlags clearFlags;
        public Color background;
        public UniversalAdditionalCameraData data;
        public bool postProcessing;
    }
    readonly Dictionary<Camera, CameraState> cameraStates = new Dictionary<Camera, CameraState>();

    public bool Update(Camera camera, Transform player, float whiteOpacity, bool keepPostEffects)
    {
        if (camera == null || player == null) { Release(); return false; }
        if (owner != null && owner != this) return false;
        if (source != camera || root == null)
        {
            Release();
            if (!Create(camera)) return false;
        }
        character = player;
        opacity = Mathf.Clamp01(whiteOpacity);
        preservePostEffects = keepPostEffects;
        CopyCamera(whiteCamera);
        CopyCamera(characterCamera);
        // Volumeのグレースケール等も、キャラを描いた後の最終カメラで一度だけ適用する。
        var finalData = characterCamera.GetUniversalAdditionalCameraData();
        finalData.renderPostProcessing = preservePostEffects && sourceData.renderPostProcessing;
        finalData.volumeLayerMask = sourceData.volumeLayerMask;
        finalData.volumeTrigger = sourceData.volumeTrigger;
        finalData.antialiasing = sourceData.antialiasing;
        finalData.antialiasingQuality = sourceData.antialiasingQuality;
        whiteMaterial.SetColor("_BaseColor", new Color(1, 1, 1, opacity));

        // カメラの投影に合わせて白い板を全画面へ配置。壁より手前かどうかには依存しない。
        float distance = Mathf.Clamp(source.nearClipPlane + 0.1f, source.nearClipPlane, source.farClipPlane);
        Vector3 lower = source.ViewportToWorldPoint(new Vector3(0, 0, distance));
        Vector3 right = source.ViewportToWorldPoint(new Vector3(1, 0, distance));
        Vector3 upper = source.ViewportToWorldPoint(new Vector3(0, 1, distance));
        whiteQuad.position = (right + upper) * 0.5f;
        whiteQuad.rotation = source.transform.rotation;
        whiteQuad.localScale = new Vector3(Vector3.Distance(lower, right) * 1.02f, Vector3.Distance(lower, upper) * 1.02f, 1);

        // 演出中に新しく生成されたUIも、次の描画から白い背景の上へ出す。
        RefreshCanvases();
        return true;
    }

    bool Create(Camera camera)
    {
        var data = camera.GetComponent<UniversalAdditionalCameraData>();
        if (data == null || data.renderType != CameraRenderType.Base || data.cameraStack == null)
            return Fail("Character And UI Onlyは、URPのCamera Stackingに対応したBase Cameraが必要です。");

        // 空いている番号を一時描画に使う。ProjectSettingsや既存オブジェクトの設定は保存変更しない。
        int used = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            used |= 1 << t.gameObject.layer;
        renderLayer = -1;
        for (int i = 31; i >= 8; i--)
            if ((used & (1 << i)) == 0) { renderLayer = i; break; }
        if (renderLayer < 0) return Fail("一時描画用の未使用レイヤーがありません。");

        source = camera;
        sourceData = data;
        root = new GameObject("Skyshaft Character/UI View") { hideFlags = HideFlags.HideAndDontSave };
        whiteCamera = NewCamera("White Overlay");
        characterCamera = NewCamera("Character UI Overlay");
        // 異なるRenderer同士のスタックは避け、安全に従来方式へ戻す。
        if (whiteCamera.GetUniversalAdditionalCameraData().scriptableRenderer != data.scriptableRenderer)
        { Release(); return Fail("メインカメラと標準Rendererが異なります。Character And UI Onlyでは標準のUniversal Rendererを使用してください。"); }

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Full Screen White";
        quad.hideFlags = HideFlags.HideAndDontSave;
        quad.layer = renderLayer;
        quad.transform.SetParent(root.transform, false);
        Object.Destroy(quad.GetComponent<Collider>());
        whiteQuad = quad.transform;
        whiteRenderer = quad.GetComponent<Renderer>();
        whiteRenderer.shadowCastingMode = ShadowCastingMode.Off;
        whiteRenderer.receiveShadows = false;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) { Release(); return Fail("URP Unlitが見つかりません。"); }
        whiteMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        whiteMaterial.SetFloat("_Surface", 1);
        whiteMaterial.SetFloat("_Cull", (float)CullMode.Off);
        whiteMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        whiteMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        whiteMaterial.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        whiteMaterial.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        whiteMaterial.SetFloat("_ZWrite", 0);
        whiteMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        whiteMaterial.SetOverrideTag("RenderType", "Transparent");
        whiteMaterial.renderQueue = 3000;
        whiteRenderer.sharedMaterial = whiteMaterial;

        // 既存スタックを保持し、その後ろに白とキャラの2カメラを追加する。
        sourceData.cameraStack.Add(whiteCamera);
        sourceData.cameraStack.Add(characterCamera);
        owner = this;
        RenderPipelineManager.beginCameraRendering += BeginCamera;
        RenderPipelineManager.endCameraRendering += EndCamera;
        RefreshCanvases();
        return true;
    }

    Camera NewCamera(string name)
    {
        var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
        go.transform.SetParent(root.transform, false);
        var camera = go.AddComponent<Camera>();
        CopyCamera(camera);
        var data = camera.GetUniversalAdditionalCameraData();
        data.renderType = CameraRenderType.Overlay;
        // 新規AdditionalCameraDataのclearDepthは既定でtrue（読み取り専用）。
        data.renderPostProcessing = false;
        return camera;
    }

    void CopyCamera(Camera camera)
    {
        camera.CopyFrom(source);
        camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        camera.cullingMask = 1 << renderLayer;
        camera.useOcclusionCulling = false;
        camera.clearFlags = CameraClearFlags.Depth;
        camera.enabled = true;
    }

    void RefreshCanvases()
    {
        canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceCamera) continue;
            // Camera方式のUIも白より後に描く。Screen Space OverlayのUIは元から最後に描画される。
            var original = canvas.worldCamera;
            if (original != source && (sourceData.cameraStack == null || !sourceData.cameraStack.Contains(original))) continue;
            if (original == whiteCamera || original == characterCamera) continue;
            if (!canvasCameras.ContainsKey(canvas)) canvasCameras.Add(canvas, original);
            canvas.worldCamera = characterCamera;
        }
    }

    void BeginCamera(ScriptableRenderContext context, Camera camera)
    {
        if (camera == source)
        {
            // 通常カメラ側のキャラを消し、最後のキャラ専用カメラで一度だけ描画する。
            if (character != null)
                foreach (var renderer in character.GetComponentsInChildren<Renderer>())
                { hidden[renderer] = renderer.forceRenderingOff; renderer.forceRenderingOff = true; }
        }
        bool originalCamera = camera == source ||
            (camera != whiteCamera && camera != characterCamera && sourceData.cameraStack.Contains(camera));
        if (originalCamera && (opacity >= 1f || preservePostEffects))
        {
            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            cameraStates[camera] = new CameraState { mask = camera.cullingMask, clearFlags = camera.clearFlags,
                background = camera.backgroundColor, data = data, postProcessing = data != null && data.renderPostProcessing };
            // 完全な白の間だけ背景ジオメトリを止める。Fade中は元の景色へ白を重ねる。
            // Fogを維持する場合は元の背景深度が必要。色は後段の全画面の白で隠す。
            if (opacity >= 1f && !preservePostEffects)
            {
                camera.cullingMask = 0;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.white;
            }
            // 元カメラ＋最終カメラで同じVolumeが二重に掛かるのを防ぐ。
            if (preservePostEffects && data != null) data.renderPostProcessing = false;
        }
        if (camera != characterCamera) return;
        // URPではBaseのEnd通知はOverlay描画後に届くため、ここでキャラの非表示を戻す。
        RestoreHidden();
        whiteRenderer.forceRenderingOff = true;
        if (character != null)
            foreach (var renderer in character.GetComponentsInChildren<Renderer>()) SetLayer(renderer.gameObject);
        foreach (var canvas in canvases)
        {
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) continue;
            if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera != characterCamera) continue;
            foreach (var t in canvas.GetComponentsInChildren<Transform>()) SetLayer(t.gameObject);
        }
    }

    void SetLayer(GameObject go)
    {
        if (layers.ContainsKey(go)) return;
        layers.Add(go, go.layer);
        go.layer = renderLayer;
    }

    void EndCamera(ScriptableRenderContext context, Camera camera)
    {
        if (camera == source)
            RestoreHidden();
        RestoreCamera(camera);
        if (camera == characterCamera) RestoreLayers();
    }

    void RestoreCamera(Camera camera)
    {
        if (camera == null || !cameraStates.TryGetValue(camera, out var state)) return;
        camera.cullingMask = state.mask;
        camera.clearFlags = state.clearFlags;
        camera.backgroundColor = state.background;
        if (state.data != null) state.data.renderPostProcessing = state.postProcessing;
        cameraStates.Remove(camera);
    }

    void RestoreHidden()
    {
        foreach (var pair in hidden) if (pair.Key != null) pair.Key.forceRenderingOff = pair.Value;
        hidden.Clear();
    }

    void RestoreLayers()
    {
        foreach (var pair in layers) if (pair.Key != null) pair.Key.layer = pair.Value;
        layers.Clear();
        if (whiteRenderer != null) whiteRenderer.forceRenderingOff = false;
    }

    bool Fail(string message)
    {
        if (!warned) { Debug.LogWarning("Skyshaft: " + message + " 従来のWhite Planeで続行します。"); warned = true; }
        return false;
    }

    public static bool ShouldRenderCustomPostEffects(Camera camera)
    {
        if (owner == null) return true;
        if (camera == owner.whiteCamera) return false;
        if (camera == owner.characterCamera) return owner.preservePostEffects;
        // 最終合成後へ実行場所を移すだけで、Managerの再生・停止・残り時間には触れない。
        if (owner.preservePostEffects && (camera == owner.source ||
            (owner.sourceData != null && owner.sourceData.cameraStack.Contains(camera)))) return false;
        return true;
    }

    public static bool ShouldCaptureSceneDepth(Camera camera)
    {
        return owner != null && owner.preservePostEffects && camera == owner.source;
    }

    public static RTHandle PrepareSceneDepthCapture(Camera camera, RenderTextureDescriptor descriptor)
    {
        if (!ShouldCaptureSceneDepth(camera)) return null;
        descriptor.depthBufferBits = 0;
        descriptor.depthStencilFormat = GraphicsFormat.None;
        descriptor.graphicsFormat = GraphicsFormat.R32_SFloat;
        descriptor.msaaSamples = 1;
        descriptor.bindMS = false;
        descriptor.sRGB = false;
        descriptor.useMipMap = descriptor.autoGenerateMips = false;
        descriptor.enableRandomWrite = false;
        descriptor.memoryless = RenderTextureMemoryless.None;
        RenderingUtils.ReAllocateHandleIfNeeded(ref owner.sceneDepth, descriptor, FilterMode.Point,
            TextureWrapMode.Clamp, name: "Skyshaft Scene Depth");
        owner.sceneDepthFrame = -1;
        return owner.sceneDepth;
    }

    public static void MarkSceneDepthCaptured(Camera camera)
    {
        if (ShouldCaptureSceneDepth(camera)) owner.sceneDepthFrame = Time.frameCount;
    }

    public static RTHandle GetSceneDepthFallback(Camera camera)
    {
        return owner != null && owner.preservePostEffects && camera == owner.characterCamera &&
            owner.sceneDepthFrame == Time.frameCount ? owner.sceneDepth : null;
    }

    public static void CollectRemappedExcludedRenderers(Camera camera, int excludedLayers, List<Renderer> results)
    {
        if (owner == null || camera != owner.characterCamera) return;
        // 描画時だけ変更した一時レイヤーではなく、元のレイヤーで除外を判定する。
        foreach (var pair in owner.layers)
            if (pair.Key != null && (excludedLayers & (1 << pair.Value)) != 0 &&
                (excludedLayers & (1 << pair.Key.layer)) == 0 &&
                pair.Key.TryGetComponent<Renderer>(out var renderer) && renderer.enabled && !renderer.forceRenderingOff)
                results.Add(renderer);
    }

    public void Release()
    {
        sceneDepth?.Release();
        sceneDepth = null;
        sceneDepthFrame = -1;
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;
        foreach (var camera in new List<Camera>(cameraStates.Keys)) RestoreCamera(camera);
        cameraStates.Clear();
        RestoreLayers();
        RestoreHidden();
        foreach (var pair in canvasCameras)
            if (pair.Key != null && pair.Key.worldCamera == characterCamera) pair.Key.worldCamera = pair.Value;
        canvasCameras.Clear();
        if (sourceData != null && sourceData.cameraStack != null)
        { sourceData.cameraStack.Remove(whiteCamera); sourceData.cameraStack.Remove(characterCamera); }
        if (whiteCamera != null) whiteCamera.enabled = false;
        if (characterCamera != null) characterCamera.enabled = false;
        if (root != null) Object.Destroy(root);
        if (whiteMaterial != null) Object.Destroy(whiteMaterial);
        root = null; source = whiteCamera = characterCamera = null; sourceData = null;
        whiteRenderer = null; whiteQuad = null; whiteMaterial = null;
        canvases = new Canvas[0];
        if (owner == this) owner = null;
    }
}
