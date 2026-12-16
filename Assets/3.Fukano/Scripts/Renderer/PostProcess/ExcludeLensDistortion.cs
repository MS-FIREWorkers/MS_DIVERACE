using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Post Effects/Exclude Lens Distortion")]
public sealed class ExcludeLensDistortion : PostEffectExclusion
{
    protected override System.Type EffectType => typeof(LensDistortionEffect);
}
