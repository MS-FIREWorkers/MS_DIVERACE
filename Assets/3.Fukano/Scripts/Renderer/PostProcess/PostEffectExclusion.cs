using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class PostEffectExclusion : MonoBehaviour
{
    [SerializeField, Tooltip("ON でこのエフェクトを除外します。OFF でも Layer による除外は有効です。")]
    private bool _exclude = true;

    [SerializeField, Tooltip("子階層のメッシュもこのエフェクトから除外します。")]
    private bool _includeChildren = true;

    private static readonly HashSet<PostEffectExclusion> Active = new();
    private readonly List<Renderer> _renderers = new();

    protected abstract Type EffectType { get; }
    internal static bool HasTargets => Active.Count > 0;

    protected void OnEnable() => Active.Add(this);
    protected void OnDisable() => Active.Remove(this);

    internal static void Collect(Type effectType, Camera camera, HashSet<Renderer> targets)
    {
        targets.Clear();
        foreach (var exclusion in Active)
        {
            if (exclusion == null || !exclusion._exclude || exclusion.EffectType != effectType)
                continue;

            // 装備の付け替えや再生中の Inspector 変更も次の描画に反映する。
            var renderers = exclusion._renderers;
            if (exclusion._includeChildren)
                exclusion.GetComponentsInChildren(false, renderers);
            else
                exclusion.GetComponents(renderers);

            foreach (var target in renderers)
            {
                if (target != null && target.enabled && !target.forceRenderingOff &&
                    (camera.cullingMask & (1 << target.gameObject.layer)) != 0)
                    targets.Add(target);
            }
            renderers.Clear();
        }
    }
}
