/*
    BoostRing_FollowRing.cs
    20261217  Teki
    加速リング通過時に、プレイヤーに追従しながら広がって消える光の輪
    ・BoostRing_Visual がレーザー本体のレイヤーを複製し、実行時に付ける（手動では付けない）
    ・再生が終わると自分で消える
 */
using UnityEngine;

public class BoostRing_FollowRing : MonoBehaviour
{
    // ==================================================
    // ----- Private Fields -----
    // ==================================================
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    private Transform _target;
    private Renderer _renderer;
    private MaterialPropertyBlock _propertyBlock;

    private float _time;
    private float _duration;
    private float _startScale;
    private float _endScale;
    private float _intensity;

    // ==================================================
    // ----- Unity Events -----
    // ==================================================
    private void LateUpdate()
    {
        // プレイヤーの移動（Update）の後に位置を合わせる
        _time += Time.deltaTime;
        if (_target == null || _time >= _duration)
        {
            Destroy(gameObject);
            return;
        }
        Apply();
    }

    // ==================================================
    // ----- Public Function -----
    // ==================================================
    public void Play(Transform target, float delay, float duration, float startScale, float endScale, float intensity)
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer == null)
        {
            Debug.LogError("[Error] Renderer Not Found!", this);
            Destroy(gameObject);
            return;
        }

        _propertyBlock = new MaterialPropertyBlock();
        _target = target;
        _time = -delay;
        _duration = duration;
        _startScale = startScale;
        _endScale = endScale;
        _intensity = intensity;
        Apply();
    }

    // ==================================================
    // ----- Update -----
    // ==================================================

    // 位置・大きさ・明るさを反映（待ち時間中は非表示）
    private void Apply()
    {
        _renderer.enabled = _time >= 0.0f;
        transform.position = _target.position;

        // 最初に勢いよく広がり、だんだん暗くなる
        float rest = 1.0f - Mathf.Clamp01(_time / _duration);
        transform.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, 1.0f - rest * rest);

        _propertyBlock.SetFloat(IntensityId, _intensity * rest);
        _propertyBlock.SetFloat(FlashId, 0.0f);
        _renderer.SetPropertyBlock(_propertyBlock);
    }
}
