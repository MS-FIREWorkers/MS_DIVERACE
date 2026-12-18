/*
    Player_EffectController
    20261126  hanaue sho
    効果音やコントローラー振動などの演出をまとめるクラス
 */
using TMPro.Examples;
using UnityEngine;

public class Player_EffectController : MonoBehaviour
{
    // --------------------------------------------------
    // ----- References -----
    // --------------------------------------------------
    private Player_CharacterController _characterController;
    private Camera_Controller _cameraController;
    private HapticsManager _hapticManager;

    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    private bool _isFreeFalling = true;
    private bool _isWallSliding;
    private float _seWindTimer = 0.0f;
    private float _seWindInterval = 3.0f;

    // --------------------------------------------------
    // ----- CameraShake -----
    // --------------------------------------------------
    [Header("CameraShake_FreeFall")]
    [SerializeField] private CameraShake_Data _fallShakeData;
    private CameraShake_Handle _fallShakeHandle;
    [SerializeField] private float _minFallSpeed = 0.0f;
    [SerializeField] private float _maxFallSpeed = 100.0f;
    [SerializeField] private float _minFallIntensity = 0.0f;
    [SerializeField] private float _maxFallIntensity = 1.0f;

    [Header("CameraShake_WallSide")]
    [SerializeField] private CameraShake_Data _wallSideShakeData;
    private CameraShake_Handle _wallSideShakeHandle;
    [SerializeField] private CameraShake_Data _wallSideExitShakeData;
    [SerializeField] private CameraShake_Data _wallSideExtraBoostShakeData;

    [Header("CameraShake_CollideObstacle")]
    [SerializeField] private CameraShake_Data _topCollisionShakeData;
    [SerializeField] private CameraShake_Data _sideCollisionShakeData;
    [SerializeField] private CameraShake_Data _topEdgeCollisionShakeData;

    [Header("CameraShake_BoostRing")]
    [SerializeField] private CameraShake_Data _boostShakeData;

    [Header("CameraShake_NearMiss")]
    [SerializeField] private CameraShake_Data _nearMissStartShakeData;
    [SerializeField] private CameraShake_Data _nearMissSuccessShakeData;

    // --------------------------------------------------
    // ----- RadialBlur -----
    // --------------------------------------------------
    [Header("RadialBlur_FreeFall")]
    [SerializeField] private float _blurMinSpeed = 30.0f;
    [SerializeField] private float _blurMaxSpeed = 100.0f;
    [Tooltip("落下ブラーの最大強度。正は中心から外、負は外から中心へ伸びます。")]
    [SerializeField, Range(-1.0f, 1.0f)] private float _blurMaxIntensity = 0.15f;

    [SerializeField] private Vector2 _blurCenter = new Vector2(0.5f, 0.5f);
    [SerializeField] private float _blurInnerRadius = 0.1f;
    [SerializeField] private float _blurOuterRadius = 1.0f;
    [SerializeField] private int _blurSampleCount = 12;
    [SerializeField] private float _blurFalloff = 0.15f;

    private const string FallBlurId = "FallBlur";
    private bool _isFallBlurPlaying;

    // --------------------------------------------------
    // ----- AirEffects -----
    // --------------------------------------------------
    [Header("Speed Lines")]
    [SerializeField] private Effect_SpeedLines _speedLines;
    [Header("Air Cone")]
    [SerializeField] private Effect_AirCone _airCone;

    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        _characterController = GetComponent<Player_CharacterController>();
        _cameraController = FindFirstObjectByType<Camera_Controller>();
        _hapticManager = FindFirstObjectByType<HapticsManager>();
        _speedLines = GetComponentInChildren<Effect_SpeedLines>(); 
        if (_airCone == null)
        {
            _airCone = GetComponentInChildren<Effect_AirCone>(true);
        }
    }
    private void Start()
    {
        StartFreeFall();

        PostEffectManager.PlayFog(
                                  10,                         // 1. Fade In：強度を上げるフレーム数
                                  60000,                      // 2. Hold：最大強度を維持するフレーム数
                                  10,                         // 3. Fade Out：強度を下げるフレーム数
                                  Color.darkGray,             // 4. Fog Color：霧の色
                                  50.0f,                      // 5. Start Distance：霧の開始距離
                                  1000.0f,                    // 6. End Distance：霧の終了距離（Linear）
                                  0.03f,                      // 7. Density：指数系モードで使う密度
                                  0.8f,                       // 8. Intensity：最大強度（0～1）
                                  FogEffect.FogMode.Linear    // 9. Fog Mode：Linear / Exp / Exp2
                                 );
    }
    private void OnEnable()
    {
        _characterController.OnBoostRingEntered += HandleBoostRingEntered;
        _characterController.OnObstacleCollision += HandleObstacleCollision;
        _characterController.OnWallSlideStarted += HandleWallSlideStarted;
        _characterController.OnWallSlideEnded += HandleWallSlideEnded;
        _characterController.OnWallSlideBonus += HandleWallSlideBonus;
        _characterController.OnNearMissStarted += HandleNearMissStarted;
        _characterController.OnNearMissMoved += HandleNearMissMoved;
        _characterController.OnNearMissSucceeded += HandleNearMissSucceeded;
        _characterController.OnNearMissFailed += HandleNearMissFailed;
    }
    private void OnDisable()
    {
        _characterController.OnBoostRingEntered -= HandleBoostRingEntered;
        _characterController.OnObstacleCollision -= HandleObstacleCollision;
        _characterController.OnWallSlideStarted -= HandleWallSlideStarted;
        _characterController.OnWallSlideEnded -= HandleWallSlideEnded;
        _characterController.OnWallSlideBonus -= HandleWallSlideBonus;
        _characterController.OnNearMissStarted -= HandleNearMissStarted;
        _characterController.OnNearMissMoved -= HandleNearMissMoved;
        _characterController.OnNearMissSucceeded -= HandleNearMissSucceeded;
        _characterController.OnNearMissFailed -= HandleNearMissFailed;
        
        _cameraController?.StopNearMissMove();

        _isWallSliding = false;

        // ----- RadialBlur -----
        if (_isFallBlurPlaying)
        {
            PostEffectManager.StopRadialBlur(FallBlurId);
            _isFallBlurPlaying = false;
        }
    }
    private void Update()
    {
        if (_isFreeFalling)
        {
            UpdateFallEffect();
        }

        if (_isWallSliding)
        {
            UpdateWallSlideEffect();
        }
    }

    // --------------------------------------------------
    // ----- Continuous Effects -----
    // --------------------------------------------------
    private void UpdateFallEffect()
    {
        float fallSpeed = Mathf.Max(0.0f, -_characterController.Movement.CurrentVelocity.y);
        float ratio = Mathf.InverseLerp(_minFallSpeed, _maxFallSpeed, fallSpeed);
        float intensity = Mathf.Lerp(_minFallIntensity, _maxFallIntensity, ratio);

        // 常時カメラシェイク
        if (_fallShakeHandle != null)
        {
            _fallShakeHandle.SetIntensity(intensity);
        }

        // 風切りSE
        _seWindTimer += Time.deltaTime;
        if (_seWindTimer > _seWindInterval)
        {
            _seWindTimer -= _seWindInterval;
            if (ratio > 0.8f)
            {
                AudioManager.Instance.PlaySE(AudioId.FallingWind_01);
            }
            else
            {
                AudioManager.Instance.PlaySE(AudioId.FallingWind_02);
            }
        }

        // 微弱なコントローラー振動
        _hapticManager?.SetFalling(ratio);

        // ----- RadialBlur -----
        if (_isFallBlurPlaying)
        {
            float blurRatio = Mathf.InverseLerp(_blurMinSpeed, _blurMaxSpeed, fallSpeed);
            float blurIntensity = Mathf.Lerp(0.0f, _blurMaxIntensity, blurRatio);

            PostEffectManager.SetRadialBlurIntensity(FallBlurId, blurIntensity);
        }

        // ----- SpeedLines -----
        UpdateSpeedLines(fallSpeed);
        UpdateAirCone(fallSpeed);
    }
    private void UpdateWallSlideEffect()
    {
        // 壁滑り中のカメラシェイク
        // 壁滑り中のループSE
        // 壁滑り中のコントローラー振動
    }
    private void UpdateSpeedLines(float fallSpeed)
    {
        if (_speedLines == null)
        {
            return;
        }

        _speedLines.UpdateEffect(fallSpeed);
    }
    private void UpdateAirCone(float fallSpeed)
    {
        if (_airCone == null)
        {
            return;
        }

        _airCone.UpdateEffect(fallSpeed, Time.deltaTime);
    }

    // --------------------------------------------------
    // ----- Event Handlers -----
    // --------------------------------------------------
    private void HandleBoostRingEntered()
    {
        Debug.Log("[Effect] BoostRingEntered");
        _cameraController.PlayShake(_boostShakeData);
        AudioManager.Instance.PlaySE(AudioId.BoostRingEntry);

        // PostEffect
        if (PostEffectManager.Instance != null)
        {
            PostEffectManager.PlayRadialBlur(0.1f, 0.5f, 0.2f, 0.2f, new Vector2(0.5f, 0.5f), 0.4f, 1.0f, 8, 0.2f);
        }
    }
    private void HandleObstacleCollision(PlayerImpactType collisionType)
    {
        switch (collisionType)
        {
            case PlayerImpactType.Top:
                _cameraController.PlayShake(_topCollisionShakeData);
                AudioManager.Instance.PlaySE(AudioId.CollideObstacle);
                break;

            case PlayerImpactType.Side:
                _cameraController.PlayShake(_sideCollisionShakeData);
                AudioManager.Instance.PlaySE(AudioId.CollideObstacle);
                break;

            case PlayerImpactType.TopEdge:
                _cameraController.PlayShake(_topEdgeCollisionShakeData);
                AudioManager.Instance.PlaySE(AudioId.CollideObstacle);
                break;

            case PlayerImpactType.TopEdgeGraze:
                break;
        }
        _hapticManager?.PlayObstacleCollision();
    }
    private void HandleWallSlideStarted()
    {
        _isWallSliding = true;

        // ----- CameraShake -----
        if (_wallSideShakeHandle != null)
        {
            return;
        }
        _wallSideShakeHandle = _cameraController.PlayShake(_wallSideShakeData, CameraShakePlayMode.Additive);
        //_wallSideShakeHandle?.SetIntensity(_minFallIntensity);

        // SE
        AudioManager.Instance.PlaySE(AudioId.WallSlide_Wind);

        Debug.Log("[Effect] WallSlideStarted");
    }
    private void HandleWallSlideEnded()
    {
        _isWallSliding = false;

        // ----- CameraShake -----
        _cameraController.StopShake(_wallSideShakeHandle);
        _wallSideShakeHandle = null;

        // SE
        AudioManager.Instance.StopSE(AudioId.WallSlide_Wind);

        Debug.Log("[Effect] WallSlideEnded");
    }
    private void HandleWallSlideBonus(float bonusSpeed)
    {
        // ----- CameraShake -----
        _cameraController.StopShake(_wallSideShakeHandle);
        _wallSideShakeHandle = null;

        _cameraController.PlayShake(_wallSideExitShakeData); // 加速演出
        _cameraController.PlayShake(_wallSideExtraBoostShakeData); // 加速演出

        // SE
        AudioManager.Instance.PlaySE(AudioId.Cheers);
        AudioManager.Instance.PlaySE(AudioId.WallSlide_Boost);

        // SE
        // コントローラー振動
    }
    // --------------------------------------------------
    // ----- NearMiss Handles -----
    // --------------------------------------------------
    private void HandleNearMissStarted(Vector3 escapeDirection)
    {
        // ----- Camera Movement -----
        _cameraController.StartNearMissMove(escapeDirection);

        // ----- CameraShake -----
        if (_nearMissStartShakeData != null)
        {
            _cameraController.PlayShake(_nearMissStartShakeData, CameraShakePlayMode.Additive);
        }

        // PostEffect
        if (PostEffectManager.Instance != null)
        {
            PostEffectManager.PlayRadialBlur(0.1f, 0.5f, 0.2f, 0.4f, new Vector2(0.5f, 0.5f), 0.2f, 1.0f, 8, 0.2f);
        }

        // SE
        AudioManager.Instance.PlaySE(AudioId.NearMiss_Enter);
    }
    private void HandleNearMissMoved(Vector3 displacement)
    {
        _cameraController.ApplyNearMissDisplacement(displacement);
    }
    private void HandleNearMissSucceeded()
    {
        AudioManager.Instance.PlaySE(AudioId.Applause);

        // ----- Camera Movement -----
        _cameraController.StopNearMissMove();

        // ----- CameraShake -----
        if (_nearMissSuccessShakeData != null)
        {
            _cameraController.PlayShake(_nearMissSuccessShakeData, CameraShakePlayMode.Additive);
        }
    }
    private void HandleNearMissFailed()
    {
        // ----- Camera Movement -----
        _cameraController.StopNearMissMove();
    }

    // --------------------------------------------------
    // ----- Public Event -----
    // --------------------------------------------------
    public void  StartFreeFall()
    {
        _isFreeFalling = true;

        // ----- CameraShake -----
        if (_fallShakeHandle == null)
        {
            _fallShakeHandle = _cameraController.PlayShake(_fallShakeData);
            _fallShakeHandle?.SetIntensity(_minFallIntensity);
        }

        // ----- RadialBlur -----

        if (!_isFallBlurPlaying)
        {
            _isFallBlurPlaying = PostEffectManager.PlayRadialBlurContinuous(FallBlurId, _blurCenter, 0.0f, _blurInnerRadius, _blurOuterRadius, _blurSampleCount, _blurFalloff);
        }

        //AudioManager.Instance.PlaySE(AudioId.FallingWind);
    }
    public void  StopFreeFall()
    {
        _isFreeFalling = false;
        _cameraController.StopShake(_fallShakeHandle);
        _fallShakeHandle = null;

        // SEを止めたい
        //AudioManager.Instance.PlaySE(AudioId.FallingWind);

        // ----- RadialBlur -----
        if (_isFallBlurPlaying)
        {
            PostEffectManager.StopRadialBlur(FallBlurId);
            _isFallBlurPlaying = false;
        }
        UpdateSpeedLines(0.0f);
        UpdateAirCone(0.0f);
    }

}
