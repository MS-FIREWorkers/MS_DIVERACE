/*
    Player_Animation
    20261008  hanaue sho
 */
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class Player_Animation : MonoBehaviour
{
    // --------------------------------------------------
    // ----- PlayerCharacterBody -----
    // --------------------------------------------------
    [Header("PlayerCharacter Body")]
    [SerializeField] private GameObject _body;

    // --------------------------------------------------
    // ----- Pose -----
    // --------------------------------------------------
    [Header("Pose Blend")]
    [SerializeField, Min(0.0f)] private float _poseBlendSpeed = 2.0f;

    private float _currentPose;

    // --------------------------------------------------
    // ----- BodyRotation -----
    // --------------------------------------------------
    [Header("Body Rotation")]
    [SerializeField, Min(0.0f)] private float _bodyRotationSpeed = 180.0f;

    [Header("Body Tilt")]
    [SerializeField, Min(0.0f)]   private float _maxTiltAngle = 10.0f;          // 左右の最大傾斜角度
    [SerializeField, Min(0.001f)] private float _tiltSmoothTime = 0.15f;        // 入力時の追従時間
    [SerializeField, Min(0.001f)] private float _tiltReturnSmoothTime = 0.4f;   // 入力解除時の復帰時間の目安

    [Header("NearMiss Rotation")]
    [SerializeField, Min(0.01f)] private float _nearMissRotationDuration = 0.4f;
    [SerializeField] private AnimationCurve _nearMissRotationCurve = AnimationCurve.EaseInOut(0.0f, 0.0f, 1.0f, 1.0f);

    [Header("Side Damage Rotation")]
    [SerializeField, Min(0.0f)] private float _sideDamageRotationAngle = 35.0f;
    [SerializeField, Min(0.001f)] private float _sideDamageReturnSmoothTime = 0.25f;

    // --------------------------------------------------
    // ----- BodyRotation Runtime -----
    // --------------------------------------------------
    private float _currentRotationX;
    private float _currentRotationY;
    private float _tiltVelocity;

    private bool _isNearMissRotating;
    private float _nearMissRotationElapsed;
    private float _nearMissRotationAngle;
    private float _nearMissRotationDirection;

    private float _currentSideDamageRotation;
    private float _sideDamageRotationVelocity;

    // --------------------------------------------------
    // ----- Animation Rigging -----
    // --------------------------------------------------
    [Header("Animation Rigging（手動参照）")]
    [SerializeField] private TwoBoneIKConstraint _rightArmIK;
    [SerializeField] private TwoBoneIKConstraint _leftArmIK;

    [Header("Arm IK Blend")]
    [SerializeField, Min(0.0f)] private float _ikBlendSpeed = 5.0f;

    private float _rightIKTargetWeight;
    private float _leftIKTargetWeight;

    // --------------------------------------------------
    // ----- IK Target / Shoulder -----
    // --------------------------------------------------
    [Header("IK Target（手動参照）")]
    [SerializeField] private Transform _rightHandTarget;
    [SerializeField] private Transform _leftHandTarget;

    [Header("IK Shoulder（手動参照）")]
    [SerializeField] private Transform _rightShoulder;
    [SerializeField] private Transform _leftShoulder;

    // --------------------------------------------------
    // ----- CollisionDetector -----
    // --------------------------------------------------
    private Player_CollisionDetector _collisionDetector;

    // --------------------------------------------------
    // ----- Wall IK Parameter -----
    // --------------------------------------------------
    [Header("Wall IK")]
    [SerializeField, Min(0.0f)] private float _ikRayDistance = 3.0f;
    [SerializeField, Min(0.0f)] private float _ikRayOriginOffset = 0.15f;
    [SerializeField] private float _handWallOffset = 0.05f;

    // --------------------------------------------------
    // ----- Wall IK Runtime -----
    // --------------------------------------------------
    private Collider _wallIKCollider;
    private Vector3 _wallIKNormal;
    private bool _useRightWallHand;
    private bool _hasWallIKContact;

    public Vector3 CurrentHandContactPoint { get; private set; }
    public Vector3 CurrentHandContactNormal { get; private set; }
    public bool HasHandContact => _hasWallIKContact;

    // --------------------------------------------------
    // ----- Animator -----
    // --------------------------------------------------
    private Animator _animator;
    private static readonly int PoseHash = Animator.StringToHash("Pose");
    private static readonly int TopDamageHash = Animator.StringToHash("TopDamage");


    // --------------------------------------------------
    // ----- Unity Event -----
    // --------------------------------------------------
    private void Start()
    {
        _animator = GetComponentInChildren<Animator>();
        _collisionDetector = GetComponent<Player_CollisionDetector>();  

        if (_body == null)
        {
            Debug.LogError("[Error] PlayerCharacterBody Not Found!");
        }

        // 初期化
        if (_body != null)
        {
            _currentRotationX = _body.transform.localEulerAngles.x;
            _currentRotationY = 0.0f;
        }

        if (_rightArmIK != null)
        {
            _rightArmIK.weight = 0.0f;
        }
        if (_leftArmIK != null)
        {
            _leftArmIK.weight = 0.0f;
        }
    }
    private void Update()
    {
        float dt = Time.deltaTime;

        // ----- NearMiss Rotation -----
        UpdateNearMissRotation(dt);

        // ----- Side Damage Rotation -----
        UpdateSideDamageRotation(dt);

        // ----- Wall IK Target -----
        UpdateWallIKTarget();

        // ----- IK Weight -----
        float rightWeight = _rightIKTargetWeight;
        float leftWeight = _leftIKTargetWeight;

        // 壁面接触を取得できない場合はIKを弱める
        if (_wallIKCollider != null && !_hasWallIKContact)
        {
            rightWeight = 0.0f;
            leftWeight = 0.0f;
        }

        // 
        if (_rightArmIK != null)
        {
            _rightArmIK.weight = Mathf.MoveTowards(_rightArmIK.weight, _rightIKTargetWeight, _ikBlendSpeed * dt);
        }
        if (_leftArmIK != null)
        {
            _leftArmIK.weight = Mathf.MoveTowards(_leftArmIK.weight, _leftIKTargetWeight, _ikBlendSpeed * dt);
        }
    }

    // --------------------------------------------------
    // ----- Update NearMiss Rotation -----
    // --------------------------------------------------
    private void UpdateNearMissRotation(float dt)
    {
        if (!_isNearMissRotating)
        {
            return;
        }

        // ----- 時間更新 -----
        _nearMissRotationElapsed += dt;
        float t = Mathf.Clamp01(_nearMissRotationElapsed / _nearMissRotationDuration);

        // ----- 回転角度 -----
        float angle = _nearMissRotationCurve.Evaluate(t) * 360.0f;
        _nearMissRotationAngle = angle * _nearMissRotationDirection;

        // ----- 終了判定 -----
        if (t >= 1.0f)
        {
            _nearMissRotationAngle = 0.0f;
            _isNearMissRotating = false;
        }

        ApplyBodyRotation();
    }

    // --------------------------------------------------
    // ----- Update Wall IK Target -----
    // --------------------------------------------------
    private void UpdateWallIKTarget()
    {
        _hasWallIKContact = false;

        if (_wallIKCollider == null || _collisionDetector == null)
        {
            return;
        }

        // 使用する腕
        Transform shoulder = _useRightWallHand ? _rightShoulder : _leftShoulder;
        Transform target = _useRightWallHand ? _rightHandTarget : _leftHandTarget;

        if (shoulder == null || target == null)
        {
            return;
        }

        // ----- Ray Origin -----
        // 壁の外側へ少しずらしてRayを開始
        Vector3 origin = shoulder.position + _wallIKNormal * _ikRayOriginOffset;

        // ----- Raycast -----
        if (!_collisionDetector.TryGetWallHandContact(origin, _wallIKNormal, _wallIKCollider, _ikRayDistance, out RaycastHit hit))
        {
            return;
        }

        // ----- Contact Point -----
        CurrentHandContactPoint = hit.point;
        CurrentHandContactNormal = hit.normal;
        _hasWallIKContact = true;

        // ----- Target Position -----
        Vector3 targetPosition = hit.point + _wallIKNormal * _handWallOffset;

        target.position = targetPosition;
    }

    // --------------------------------------------------
    // ----- UpdateSideDamageRotation -----
    // --------------------------------------------------
    private void UpdateSideDamageRotation(float dt)
    {
        _currentSideDamageRotation = Mathf.SmoothDamp(_currentSideDamageRotation, 0.0f, ref _sideDamageRotationVelocity, _sideDamageReturnSmoothTime, Mathf.Infinity, dt);

        ApplyBodyRotation();
    }

    // --------------------------------------------------
    // ----- Public Event -----
    // --------------------------------------------------
    public void RotateTo(float input, float speedMultiplier = 1.0f)
    {
        input = Mathf.Clamp01(input);

        float targetRotationX = Mathf.Lerp(90.0f, 180.0f, input);
        float rotationSpeed = _bodyRotationSpeed * speedMultiplier;

        _currentRotationX = Mathf.MoveTowardsAngle(_currentRotationX, targetRotationX, rotationSpeed * Time.deltaTime);

        ApplyBodyRotation();
    }
    public void TiltTo(float input)
    {
        input = Mathf.Clamp(input, -1.0f, 1.0f);

        float targetRotationY = input * _maxTiltAngle;

        float smoothTime = Mathf.Abs(input) > 0.01f ? _tiltSmoothTime : _tiltReturnSmoothTime;

        _currentRotationY = Mathf.SmoothDamp(_currentRotationY, targetRotationY, ref _tiltVelocity, smoothTime);

        ApplyBodyRotation();
    }
    public void SetPose(float pose, float speedMultiplier = 1.0f)
    {
        pose = Mathf.Clamp01(pose);

        float blendSpeed = _poseBlendSpeed * speedMultiplier;
        _currentPose = Mathf.MoveTowards(_currentPose, pose, blendSpeed * Time.deltaTime);

        _animator.SetFloat(PoseHash, _currentPose);
    }
    public void PlayNearMissRotation(Vector3 escapeDirection)
    {
        // ----- 回避方向をローカル座標へ変換 -----
        Vector3 localDirection = transform.InverseTransformDirection(escapeDirection);

        // TiltToと同じ方向に回転
        _nearMissRotationDirection = localDirection.x >= 0.0f ? -1.0f : 1.0f;

        // ----- 初期化 -----
        _nearMissRotationElapsed = 0.0f;
        _nearMissRotationAngle = 0.0f;
        _isNearMissRotating = true;
    }
    public void PlayTopDamage()
    {
        _animator.SetTrigger(TopDamageHash);
    }
    public void PlaySideDamage(Vector3 normal)
    {
        // ----- 衝突法線をローカル座標へ変換 -----
        Vector3 localNormal = transform.InverseTransformDirection(normal);

        // ----- 衝突方向に応じて回転 -----
        _currentSideDamageRotation = -localNormal.x * _sideDamageRotationAngle;
        _sideDamageRotationVelocity = 0.0f;

        ApplyBodyRotation();
    }

    // --------------------------------------------------
    // ----- ApplyBodyRotation -----
    // --------------------------------------------------
    private void ApplyBodyRotation()
    {
        Quaternion rotationX = Quaternion.Euler(_currentRotationX, 0.0f, 0.0f);
        Quaternion rotationY = Quaternion.Euler(0.0f, _currentRotationY, 0.0f);

        Quaternion nearMissRotation = Quaternion.Euler(0.0f, _nearMissRotationAngle, 0.0f);
        Quaternion sideDamageRotation = Quaternion.Euler(0.0f, _currentSideDamageRotation, 0.0f);

        _body.transform.localRotation = rotationX * rotationY * nearMissRotation * sideDamageRotation;
    }

    // --------------------------------------------------
    // ----- Set Arm IK -----
    // --------------------------------------------------
    public void SetArmIK(bool useRightArm, bool useLeftArm)
    {
        _rightIKTargetWeight = useRightArm ? 1.0f : 0.0f;
        _leftIKTargetWeight = useLeftArm ? 1.0f : 0.0f;
    }

    // --------------------------------------------------
    // ----- Disable Arm IK -----
    // --------------------------------------------------
    public void DisableArmIK()
    {
        _rightIKTargetWeight = 0.0f;
        _leftIKTargetWeight = 0.0f;
    }

    // --------------------------------------------------
    // ----- Set Wall IK Contact -----
    // --------------------------------------------------
    public void SetWallIKContact(Collider wallCollider, Vector3 wallNormal, bool useRightHand)
    {
        _wallIKCollider = wallCollider;
        _wallIKNormal = wallNormal.normalized;
        _useRightWallHand = useRightHand;
        _hasWallIKContact = false;
    }

    // --------------------------------------------------
    // ----- Clear Wall IK Contact -----
    // --------------------------------------------------
    public void ClearWallIKContact()
    {
        _wallIKCollider = null;
        _wallIKNormal = Vector3.zero;
        _hasWallIKContact = false;
    }
}
