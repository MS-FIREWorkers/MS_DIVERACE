
/*
    Player_AirSteering.cs
    Test-only visual steering for PlayerCharacter_Root.
    Does not change player translation, collision, Body rotation or Animator Pose.

    Recommended object:
    PlayerCharacter_Root / Body / Model (wrapper Transform)
*/
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[DefaultExecutionOrder(300)]
[RequireComponent(typeof(Player_CharacterController))]
public class Player_AirSteering : MonoBehaviour
{
    // --------------------------------------------------
    // References
    // --------------------------------------------------
    [Header("Visual Root / 表示モデル")]
    [Tooltip("Body/Model を設定。未設定なら自動検索します。Body や PlayerCharacter_Root 自体は設定しないでください。")]
    [SerializeField] private Transform visualRoot;

    // --------------------------------------------------
    // Input
    // --------------------------------------------------
    [Header("Control / 入力")]
    [Tooltip("通常は Player_InputHandler.MoveInput を使用します。単独モデルの試験用にキーボードへ切替可能。")]
    [SerializeField] private bool useDirectKeyboardForTest = false;

    [Tooltip("FreeFall 中だけ動作。WallSide や Damage の見た目を上書きしません。")]
    [SerializeField] private bool onlyDuringFreeFall = true;

    [Tooltip("ブースト中はニュートラル姿勢に戻す（加速中の演出は次の段階で制作）。")]
    [SerializeField] private bool neutralWhileBoosting = true;

    [SerializeField, Range(0f, 0.5f)] private float inputDeadZone = 0.12f;

    // --------------------------------------------------
    // Normal-fall steering
    // --------------------------------------------------
    [Header("Normal Fall / 通常落下")]
    [Tooltip("A/D: 左右の体の傾き。方向が逆ならマイナス値にする。")]
    [SerializeField, Range(-35f, 35f)] private float leftRightRoll = -12f;

    [Tooltip("A/D: 顔と肩の小さな旋回。")]
    [SerializeField, Range(-25f, 25f)] private float leftRightYaw = 5f;

    [Tooltip("W: 前方向へ移動するときの前傾角度。")]
    [SerializeField, Range(-35f, 35f)] private float forwardPitch = -10f;

    [Tooltip("S: 後方向へ移動するときの後傾角度。")]
    [SerializeField, Range(-35f, 35f)] private float backwardPitch = 12f;

    [Tooltip("斜め入力による過度な傾きを抑える。")]
    [SerializeField] private bool normalizeDiagonalInput = true;

    [Header("Transition / 補間")]
    [Tooltip("操作中の反応速度。大きいほど速い。")]
    [SerializeField, Min(0.01f)] private float enterSpeed = 10f;

    [Tooltip("操作終了時の戻り速度。")]
    [SerializeField, Min(0.01f)] private float returnSpeed = 7f;

    [Header("Debug")]
    [SerializeField] private bool showDebugOnScreen = false;

    private Player_CharacterController player;
    private Quaternion originalLocalRotation;
    private Vector2 smoothedInput;
    private bool initialized;

    private void Awake()
    {
        player = GetComponent<Player_CharacterController>();

        if (visualRoot == null)
        {
            Transform body = transform.Find("Body");
            if (body != null)
                visualRoot = body.Find("Model");
        }

        if (visualRoot == null)
        {
            Debug.LogError(
                "[Player_AirSteering] Body/Model not found. Assign Visual Root in Inspector.",
                this);
            enabled = false;
            return;
        }

        // Never rotate the game root or Body: these can affect movement/colliders.
        if (visualRoot == transform || visualRoot.name == "Body" ||
            visualRoot.name == "Collider_Body")
        {
            Debug.LogError(
                "[Player_AirSteering] Visual Root must be the visual Model wrapper, not Player Root / Body / Collider.",
                this);
            enabled = false;
            return;
        }

        originalLocalRotation = visualRoot.localRotation;
        initialized = true;
    }

    private void LateUpdate()
    {
        if (!initialized || visualRoot == null)
            return;

        Vector2 target = Vector2.zero;
        bool canAnimate = player != null &&
                          player.CurrentControllerMode == ControllerMode.Manual;

        if (canAnimate && onlyDuringFreeFall)
        {
            canAnimate = player.StateMachine != null &&
                         player.StateMachine.CurrentState != null &&
                         player.StateMachine.CurrentState == player.StateMachine.StateFreeFall;
        }

        if (canAnimate && neutralWhileBoosting && player.Movement != null &&
            player.Movement.IsBoosting)
        {
            canAnimate = false;
        }

        if (canAnimate)
        {
            target = useDirectKeyboardForTest
                ? ReadKeyboardInput()
                : (player.InputHandler != null ? player.InputHandler.MoveInput : Vector2.zero);

            if (Mathf.Abs(target.x) < inputDeadZone) target.x = 0f;
            if (Mathf.Abs(target.y) < inputDeadZone) target.y = 0f;

            if (normalizeDiagonalInput)
                target = Vector2.ClampMagnitude(target, 1f);
        }

        float speed = target.sqrMagnitude > smoothedInput.sqrMagnitude
            ? enterSpeed : returnSpeed;
        float t = 1f - Mathf.Exp(-speed * Time.deltaTime);
        smoothedInput = Vector2.Lerp(smoothedInput, target, t);

        float pitch = smoothedInput.y >= 0f
            ? smoothedInput.y * forwardPitch
            : -smoothedInput.y * backwardPitch;
        float yaw = smoothedInput.x * leftRightYaw;
        float roll = smoothedInput.x * leftRightRoll;

        visualRoot.localRotation = originalLocalRotation *
                                   Quaternion.Euler(pitch, yaw, roll);
    }

    private static Vector2 ReadKeyboardInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) -
                  (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) -
                  (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
    }

    private void OnDisable()
    {
        if (initialized && visualRoot != null)
            visualRoot.localRotation = originalLocalRotation;
    }

    private void OnGUI()
    {
        if (!Application.isPlaying || !showDebugOnScreen)
            return;

        GUI.Box(new Rect(10, 10, 355, 92), "Player Air Steering Test");
        GUI.Label(new Rect(20, 36, 335, 22),
            $"W/S: {smoothedInput.y:+0.00;-0.00;0.00}   A/D: {smoothedInput.x:+0.00;-0.00;0.00}");
        GUI.Label(new Rect(20, 60, 335, 22),
            $"Model: {(visualRoot != null ? visualRoot.name : "NOT FOUND")}");
    }
}
