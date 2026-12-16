using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Post Effects/Exclude Fog")]
public sealed class ExcludeFog : PostEffectExclusion
{
    protected override System.Type EffectType => typeof(FogEffect);
}
