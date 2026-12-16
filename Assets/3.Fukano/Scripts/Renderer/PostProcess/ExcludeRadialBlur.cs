using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Post Effects/Exclude Radial Blur")]
public sealed class ExcludeRadialBlur : PostEffectExclusion
{
    protected override System.Type EffectType => typeof(RadialBlurEffect);
}
