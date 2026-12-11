/*
    Camera_Controller
    20261017  hanaue sho
    カメラを制御するクラス
    外部からの窓口
 */
using UnityEngine;
using UnityEngine.InputSystem;

public struct CameraTargetData
{
    public Vector3 Position;
    public Vector3 Velocity;

    public Vector3 Forward;
    public Vector3 Right;

    // 姿勢
    public float Posture;

    // WallSide
    public bool IsWallSide;
    public Vector3 WallNormal;
}
public enum CameraControlMode
{
    Follow,     // プレイヤーキャラクター追従
    External    // 外部からの制御
}
public struct CameraPose
{
    public Vector3 Position;
    public Quaternion Rotation;
    public float Fov;
}


public class Camera_Controller : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Player_CharacterController -----
    // --------------------------------------------------
    [Header("PlayerCharacter")]
    [SerializeField] private Player_CharacterController _characterController;

    // --------------------------------------------------
    // ----- Camera -----
    // --------------------------------------------------
    [Header("Camera")]
    [SerializeField] private Camera _camera;
    [SerializeField] private Transform _shakeRoot;
    public Camera Camera => _camera;

    // --------------------------------------------------
    // ----- Components -----
    // --------------------------------------------------
    [Header("Components")]
    [SerializeField] private Camera_Shake _shake;
    [SerializeField] private Camera_Movement _movement;
    public Camera_Shake Shake => _shake;
    public Camera_Movement Movement => _movement;

    // --------------------------------------------------
    // ----- Control Mode -----
    // --------------------------------------------------
    [Header("ControlMode")]
    private CameraControlMode _controlMode = CameraControlMode.Follow;
    public CameraControlMode ControlMode => _controlMode;
    private Transform _cameraTransform;
    private CameraPose _externalPose;
    private float _currentBaseFov;

    // --------------------------------------------------
    // ----- Debug -----
    // --------------------------------------------------
    [Header("Debug")]
    [SerializeField] private CameraShake_Data _testShakeData;
    [SerializeField] private CameraShake_Handle _testShakeHandle;

    // --------------------------------------------------
    // ----- Unity Events -----
    // --------------------------------------------------
    void Awake()
    {
        if (_camera == null)
        {
            _camera = GetComponent<Camera>();
        }
        _movement = GetComponent<Camera_Movement>();
        _shake = GetComponent<Camera_Shake>();
        if (_cameraTransform == null)
        {
            _cameraTransform = transform;
        }
        _currentBaseFov = _camera.fieldOfView;

        if (_characterController == null)
        {
            Debug.LogError("[Error] PlayerCharacter Not Found !!");
        }
        if (_shakeRoot == null)
        {
            Debug.LogError("[Error] ShakeRoot Not Found !!");
        }
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime;

        // ----- Camera Movement -----
        switch (_controlMode)
        {
            case CameraControlMode.Follow:
                {
                    CameraTargetData targetData = _characterController.GetCameraTargetData();

                    _movement.UpdateCamera(targetData, dt);
                    _currentBaseFov = _movement.CurrentBaseFov;
                    break;
                }

            case CameraControlMode.External:
                {
                    _cameraTransform.SetPositionAndRotation(_externalPose.Position, _externalPose.Rotation);
                    _currentBaseFov = _externalPose.Fov;
                    break;
                }
        }


        // ----- Shake -----
        _shake.UpdateShake(dt);

        // ----- Apply -----
        ApplyCameraShake(_shake.CurrentOffset);
        ApplyCameraFov(_currentBaseFov, _shake.CurrentOffset.Fov);

    }
    private void Update()
    {
        // Tキーでシェイクを再生（Debug）
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            _testShakeHandle = PlayShake(_testShakeData, CameraShakePlayMode.Replace);
        }        
        if (Keyboard.current.yKey.wasPressedThisFrame)
        {
            StopShake(_testShakeHandle);
        }
    }

    // --------------------------------------------------
    // ----- ApplyCameraShake -----
    // --------------------------------------------------
    private void ApplyCameraShake(CameraShakeOffset offset)
    {
        // ローカル位置
        _shakeRoot.localPosition = offset.Position;

        // ローカル回転（Euler）
        _shakeRoot.localRotation = Quaternion.Euler(offset.Rotation);
    }

    // --------------------------------------------------
    // ----- ApplyCameraFov -----
    // --------------------------------------------------
    private void ApplyCameraFov(float baseFov, float shakeFov)
    {
        float finalFov = baseFov + shakeFov;
        _camera.fieldOfView = Mathf.Clamp(finalFov, 1.0f, 179.0f);
    }

    // --------------------------------------------------
    // ----- Shake -----
    // --------------------------------------------------
    public CameraShake_Handle PlayShake(CameraShake_Data shakeData, CameraShakePlayMode mode = CameraShakePlayMode.Replace)
    {
        if (_shake == null)
        {
            return null;
        }

        return _shake.PlayShake(shakeData, mode);
    }
    public void StopShake(CameraShake_Handle handle)
    {
        if (_shake == null)
        {
            return;
        }

        _shake.StopShake(handle);
    }

    // --------------------------------------------------
    // ----- CalculateFollowPose -----
    // --------------------------------------------------
    public CameraPose CalculateFollowPose()
    {
        CameraTargetData targetData = _characterController.GetCameraTargetData();

        return _movement.CalculateFollowPose(targetData);
    }

    // --------------------------------------------------
    // ----- Setter -----
    // --------------------------------------------------
    public void SetControlMode(CameraControlMode mode)
    {
        if (_controlMode == mode)
        {
            return;
        }

        switch (mode)
        {
            case CameraControlMode.Follow:
                {
                    ResetFollowCamera();
                    break;
                }

            case CameraControlMode.External:
                {
                    // 外部制御開始時のカメラ情報を保持
                    _externalPose = GetCurrentPose();
                    break;
                }
        }

        _controlMode = mode;
    }
    public void SetExternalPose(CameraPose pose)
    {
        _externalPose = pose;
    }
    public CameraPose GetCurrentPose()
    {
        return new CameraPose
        {
            Position = _cameraTransform.position,
            Rotation = _cameraTransform.rotation,
            Fov = _currentBaseFov
        };
    }

    // --------------------------------------------------
    // ----- ResetFollowCamera -----
    // --------------------------------------------------
    private void ResetFollowCamera()
    {
        CameraTargetData targetData = _characterController.GetCameraTargetData();

        // Movementの内部状態を初期化
        _movement.ResetFollowState(targetData);

        // 通常追従時の目標姿勢を取得
        CameraPose pose = _movement.CalculateFollowPose(targetData);

        // カメラの位置・回転を適用
        _cameraTransform.SetPositionAndRotation(pose.Position, pose.Rotation);

        // 基本FOVを適用
        _currentBaseFov = pose.Fov;
    }

    // --------------------------------------------------
    // ----- NearMiss Camera -----
    // --------------------------------------------------
    public void StartNearMissMove(Vector3 escapeDirection)
    {
        if (_controlMode != CameraControlMode.Follow)
        {
            return;
        }

        _movement.StartNearMissMove(_characterController.transform.position, escapeDirection);
    }
    public void ApplyNearMissDisplacement(Vector3 displacement)
    {
        if (_controlMode != CameraControlMode.Follow)
        {
            return;
        }

        _movement.ApplyNearMissDisplacement(displacement);
    }
    public void StopNearMissMove()
    {
        _movement.StopNearMissMove();
    }

}
