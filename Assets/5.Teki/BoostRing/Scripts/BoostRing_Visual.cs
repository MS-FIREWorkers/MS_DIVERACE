/*
    BoostRing_Visual.cs
    20261125  Teki
    加速リングの見た目の制御
    ・子の BoostRing_Layer をそれぞれの回転速度で回す
    ・プレイヤーが近づくと明るさ・回転速度を上げる
    ・プレイヤーが通過する直前にリングを一瞬拡大 → 縮小させる
    ・プレイヤーが通過した瞬間にフラッシュし、プレイヤーに追従する光の輪（BoostRing_FollowRing）を出す
    ・通過の検知は Player_CharacterController.OnBoostRingEntered を使う
      （BoostRing_Controller と同じオブジェクトでも、その子でも動く）
 */
using System.Collections.Generic;
using UnityEngine;

public class BoostRing_Visual : MonoBehaviour
{
    // ==================================================
    // ----- Inspector Fields -----
    // ==================================================
    [Header("Approach")]
    [Tooltip("この距離からプレイヤーの接近を反映し始める")]
    [Min(0.01f)]
    [SerializeField] private float _approachDistance = 40.0f;

    [Tooltip("待機中の明るさ")]
    [Min(0.0f)]
    [SerializeField] private float _idleIntensity = 1.0f;

    [Tooltip("最接近時の明るさ")]
    [Min(0.0f)]
    [SerializeField] private float _approachIntensity = 1.8f;

    [Tooltip("最接近時の回転速度の倍率")]
    [Min(0.0f)]
    [SerializeField] private float _approachRotationMultiplier = 2.5f;

    [Header("Pass Flash")]
    [Tooltip("通過フラッシュが消える速さ（1/秒）")]
    [Min(0.01f)]
    [SerializeField] private float _flashDecaySpeed = 2.5f;

    [Tooltip("通過フラッシュ中に追加される回転速度の倍率")]
    [Min(0.0f)]
    [SerializeField] private float _flashRotationMultiplier = 4.0f;

    [Header("Scale Pulse")]
    [Tooltip("拡大時の最大倍率（1 で拡大縮小なし）")]
    [Min(1.0f)]
    [SerializeField] private float _pulseScale = 1.6f;

    [Tooltip("通過の何秒前に拡大を始めるか。通過後はすぐ画面外に出るため、先に始める")]
    [Min(0.0f)]
    [SerializeField] private float _pulseLeadTime = 0.18f;

    [Tooltip("拡大にかかる時間（秒）")]
    [Min(0.01f)]
    [SerializeField] private float _pulseExpandTime = 0.1f;

    [Tooltip("元の大きさに戻る時間（秒）")]
    [Min(0.01f)]
    [SerializeField] private float _pulseShrinkTime = 0.2f;

    [Header("Follow Ring")]
    [Tooltip("通過時にプレイヤーへ追従する光の輪の数（0 で無効）")]
    [Range(0, 4)]
    [SerializeField] private int _followRingCount = 2;

    [Tooltip("輪を出す間隔（秒）")]
    [Min(0.0f)]
    [SerializeField] private float _followRingInterval = 0.1f;

    [Tooltip("輪 1 つの表示時間（秒）")]
    [Min(0.01f)]
    [SerializeField] private float _followRingDuration = 0.4f;

    [Tooltip("輪の出始めの半径（m）")]
    [Min(0.01f)]
    [SerializeField] private float _followRingStartRadius = 0.8f;

    [Tooltip("輪の消える時の半径（m）")]
    [Min(0.01f)]
    [SerializeField] private float _followRingEndRadius = 4.0f;

    [Tooltip("輪の明るさ")]
    [Min(0.0f)]
    [SerializeField] private float _followRingIntensity = 1.5f;

    // ==================================================
    // ----- Private Fields -----
    // ==================================================
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int FlashId = Shader.PropertyToID("_Flash");
    private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");

    // 有効なリングの一覧（通過したリングを 1 つに絞るため）
    private static readonly List<BoostRing_Visual> ActiveRings = new List<BoostRing_Visual>();

    private BoostRing_Layer[] _layers;
    private Renderer[] _layerRenderers;
    private Vector3[] _layerBaseScales;
    private BoostRing_Layer _laserLayer;
    private Player_CharacterController _player;
    private Transform _playerTransform;
    private MaterialPropertyBlock _propertyBlock;

    private float _approachRate;
    private float _flash;
    private float _passRadius = 5.0f;
    private float _pulseTime;
    private bool _isPulsing;

    // ==================================================
    // ----- Unity Events -----
    // ==================================================
    private void Awake()
    {
        _propertyBlock = new MaterialPropertyBlock();

        _layers = GetComponentsInChildren<BoostRing_Layer>();
        if (_layers.Length == 0)
        {
            Debug.LogWarning("[Warning] BoostRing_Layer Not Found!", this);
        }

        _layerRenderers = new Renderer[_layers.Length];
        _layerBaseScales = new Vector3[_layers.Length];
        for (int i = 0; i < _layers.Length; i++)
        {
            _layerRenderers[i] = _layers[i].GetComponent<Renderer>();
            _layerBaseScales[i] = _layers[i].transform.localScale;

            // レーザー本体のレイヤー（光の輪の複製元）
            Material material = _layerRenderers[i].sharedMaterial;
            if (material != null && material.HasProperty(CoreColorId))
            {
                _laserLayer = _layers[i];
            }
        }
        if (_laserLayer == null)
        {
            Debug.LogWarning("[Warning] Laser Layer Not Found! 追従する光の輪は無効になります", this);
        }

        // 加速判定の半径を取得（BoostRing_Controller と同じ計算）
        BoostRing_Controller controller = GetComponentInParent<BoostRing_Controller>();
        BoxCollider passCollider = controller != null ? controller.GetComponent<BoxCollider>() : null;
        if (passCollider == null)
        {
            Debug.LogWarning("[Warning] BoostRing_Controller の BoxCollider Not Found! 判定半径は初期値を使います", this);
        }
        else
        {
            _passRadius = passCollider.size.x * 0.5f * passCollider.transform.lossyScale.x;
        }
    }

    private void OnEnable()
    {
        ActiveRings.Add(this);
    }

    private void OnDisable()
    {
        ActiveRings.Remove(this);
    }

    private void Start()
    {
        _player = FindAnyObjectByType<Player_CharacterController>();
        if (_player == null)
        {
            Debug.LogWarning("[Warning] Player_CharacterController Not Found! 接近・通過演出は無効になります", this);
            return;
        }
        _playerTransform = _player.transform;
        _player.OnBoostRingEntered += HandleBoostRingEntered;
    }

    private void Update()
    {
        UpdateApproach();
        UpdateFlash();
        UpdatePulse();
        UpdateRotation();
        ApplyMaterialParameters();
    }

    private void OnDestroy()
    {
        if (_player != null)
        {
            _player.OnBoostRingEntered -= HandleBoostRingEntered;
        }
    }

    // ==================================================
    // ----- Public Function -----
    // ==================================================

    // 通過演出を再生（外部からも呼べる）
    public void PlayPassEffect()
    {
        _flash = 1.0f;

        // 予測で拡大が始まっていなければ、最大の大きさから縮小だけ見せる
        if (!_isPulsing)
        {
            _isPulsing = true;
            _pulseTime = _pulseExpandTime;
        }

        SpawnFollowRings();
    }

    // ==================================================
    // ----- Pass -----
    // ==================================================

    // イベントは全リングに届くので、プレイヤーに一番近いリングだけ反応する
    private void HandleBoostRingEntered()
    {
        if (isActiveAndEnabled && IsNearestToPlayer())
        {
            PlayPassEffect();
        }
    }

    private bool IsNearestToPlayer()
    {
        Vector3 playerPosition = _playerTransform.position;
        float ownDistance = (transform.position - playerPosition).sqrMagnitude;

        foreach (BoostRing_Visual ring in ActiveRings)
        {
            if (ring != this && (ring.transform.position - playerPosition).sqrMagnitude < ownDistance)
            {
                return false;
            }
        }
        return true;
    }

    // レーザー本体を複製して、プレイヤーに追従する光の輪にする
    private void SpawnFollowRings()
    {
        if (_laserLayer == null || _playerTransform == null)
        {
            return;
        }

        for (int i = 0; i < _followRingCount; i++)
        {
            BoostRing_Layer ring = Instantiate(_laserLayer, _playerTransform.position, transform.rotation);
            ring.name = "BoostRing_FollowRing";
            ring.gameObject.AddComponent<BoostRing_FollowRing>().Play(
                _playerTransform,
                i * _followRingInterval,
                _followRingDuration,
                _followRingStartRadius / ring.Radius,
                _followRingEndRadius / ring.Radius,
                _followRingIntensity);
        }
    }

    // ==================================================
    // ----- Update -----
    // ==================================================

    // プレイヤーとの距離から接近度（0 = 遠い / 1 = 最接近）を求める
    private void UpdateApproach()
    {
        if (_playerTransform == null)
        {
            _approachRate = 0.0f;
            return;
        }

        float distance = Vector3.Distance(_playerTransform.position, transform.position);
        float rate = 1.0f - Mathf.Clamp01(distance / _approachDistance);
        _approachRate = rate * rate * (3.0f - 2.0f * rate);
    }

    private void UpdateFlash()
    {
        _flash = Mathf.Max(0.0f, _flash - _flashDecaySpeed * Time.deltaTime);
    }

    // 通過直前を予測して拡大を始め、全レイヤーの大きさに反映する
    private void UpdatePulse()
    {
        if (!_isPulsing)
        {
            if (!IsPlayerAboutToPass())
            {
                return;
            }
            _isPulsing = true;
            _pulseTime = 0.0f;
        }
        else
        {
            _pulseTime += Time.deltaTime;
        }

        float scale;
        if (_pulseTime < _pulseExpandTime)
        {
            // 勢いよく広がる（ease out）
            float rest = 1.0f - _pulseTime / _pulseExpandTime;
            scale = Mathf.Lerp(1.0f, _pulseScale, 1.0f - rest * rest);
        }
        else
        {
            float rate = Mathf.Clamp01((_pulseTime - _pulseExpandTime) / _pulseShrinkTime);
            scale = Mathf.SmoothStep(_pulseScale, 1.0f, rate);
            _isPulsing = rate < 1.0f;
        }

        // 当たり判定を変えないよう、ルートではなくレイヤーだけを拡大する
        for (int i = 0; i < _layers.Length; i++)
        {
            if (_layers[i] != null)
            {
                _layers[i].transform.localScale = _layerBaseScales[i] * scale;
            }
        }
    }

    // 今の速度のまま進むと、_pulseLeadTime 秒以内にリングの内側を通るか
    private bool IsPlayerAboutToPass()
    {
        if (_playerTransform == null || _player.Movement == null)
        {
            return false;
        }

        Vector3 toRing = transform.position - _playerTransform.position;
        Vector3 velocity = _player.Movement.CurrentVelocity;
        float distance = Vector3.Dot(toRing, transform.forward);
        float speed = Vector3.Dot(velocity, transform.forward);

        if (distance <= 0.0f || speed <= 0.0f || distance > speed * _pulseLeadTime)
        {
            return false;
        }

        // リング面に着いた時の中心からのずれ
        Vector3 offset = velocity * (distance / speed) - toRing;
        return offset.sqrMagnitude <= _passRadius * _passRadius;
    }

    // 各レイヤーをローカル Z 軸（リングの軸）まわりに回転
    private void UpdateRotation()
    {
        float multiplier = Mathf.Lerp(1.0f, _approachRotationMultiplier, _approachRate)
                         + _flash * _flashRotationMultiplier;
        float deltaTime = Time.deltaTime;

        foreach (BoostRing_Layer layer in _layers)
        {
            if (layer == null || Mathf.Approximately(layer.RotationSpeed, 0.0f))
            {
                continue;
            }
            layer.transform.Rotate(0.0f, 0.0f, layer.RotationSpeed * multiplier * deltaTime, Space.Self);
        }
    }

    private void ApplyMaterialParameters()
    {
        float intensity = Mathf.Lerp(_idleIntensity, _approachIntensity, _approachRate);

        foreach (Renderer layerRenderer in _layerRenderers)
        {
            if (layerRenderer == null)
            {
                continue;
            }
            layerRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetFloat(IntensityId, intensity);
            _propertyBlock.SetFloat(FlashId, _flash);
            layerRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
