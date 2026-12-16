using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Post Effects/Exclude Gaussian Blur")]
public sealed class ExcludeGaussianBlur : PostEffectExclusion
{
    protected override System.Type EffectType => typeof(GaussianBlurEffect);
}
