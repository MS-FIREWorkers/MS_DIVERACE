using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Post Effects/Exclude Overlay")]
public sealed class ExcludeOverlay : PostEffectExclusion
{
    protected override System.Type EffectType => typeof(OverlayEffect);
}
