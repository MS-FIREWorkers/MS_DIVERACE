
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
[DefaultExecutionOrder(500)]
public class TutorialBounceFloor : MonoBehaviour
{
    // ==========================================
    // Auto References
    // ==========================================

    [Header("Auto References")]
    [SerializeField]
    private Player_CharacterController player;

    [SerializeField]
    private BoxCollider playerBodyCollider;

    [SerializeField]
    private Transform topPoint;

    private Player_Movement movement;
    private BoxCollider floorCollider;
    private Player_CharacterController trackedPlayer;

    // ==========================================
    // Bounce Settings
    // ==========================================

    [Header("Bounce Settings")]

    [Tooltip("反彈回起點所需時間（秒）")]
    [SerializeField, Min(0.1f)]
    private float bounceDuration = 2.5f;

    [Tooltip("是否回到起點的XZ位置")]
    [SerializeField]
    private bool restoreXZPosition = true;

    [Tooltip("距離TopPoint下方多少公尺停止")]
    [SerializeField, Min(0f)]
    private float topOffset = 0f;

    [Tooltip("撞地時與地板保持的距離")]
    [SerializeField, Min(0.01f)]
    private float groundClearance = 0.08f;

    [Tooltip("落地偵測容許誤差")]
    [SerializeField, Min(0f)]
    private float contactTolerance = 0.1f;

    [SerializeField, Min(0f)]
    private float bounceCooldown = 0.2f;

    [Header("Debug")]
    [SerializeField]
    private bool showDebugLog = true;

    // ==========================================
    // Runtime
    // ==========================================

    private bool isBouncing;
    private bool hasOriginalPosition;
    private bool pausedByThisScript;

    private Vector3 originalPosition;
    private Vector3 bounceStart;
    private Vector3 bounceTarget;

    private float bounceElapsed;
    private float lastBounceTime = -999f;
    private float nextSearchTime;

    // ==========================================
    // Unity Events
    // ==========================================

    private void Awake()
    {
        floorCollider = GetComponent<BoxCollider>();

        // 地板碰撞由本腳本控制
        floorCollider.isTrigger = true;

        FindReferences();
    }

    private void LateUpdate()
    {
        // 自動尋找玩家
        if (!HasPlayerReferences())
        {
            if (Time.unscaledTime >= nextSearchTime)
            {
                FindReferences();
                nextSearchTime = Time.unscaledTime + 1f;
            }

            if (!HasPlayerReferences())
                return;
        }

        // 正在反彈時，改由腳本控制角色
        if (isBouncing)
        {
            UpdateBounce();
            return;
        }

        CheckLanding();
    }

    private void OnDisable()
    {
        // 反彈途中停用腳本時恢復操作
        if (isBouncing)
        {
            RestorePlayerControl();
            isBouncing = false;
        }
    }

    // ==========================================
    // Auto Find
    // ==========================================

    private void FindReferences()
    {
        if (player == null)
        {
            player =
                FindFirstObjectByType
                <Player_CharacterController>();
        }

        if (player != null)
        {
            movement = player.Movement;

            // 第一次找到玩家時記錄原始位置
            if (trackedPlayer != player)
            {
                trackedPlayer = player;
                originalPosition = player.transform.position;
                hasOriginalPosition = true;
                playerBodyCollider = null;
            }

            if (playerBodyCollider == null)
            {
                BoxCollider[] colliders =
                    player.GetComponentsInChildren
                    <BoxCollider>(true);

                foreach (BoxCollider col in colliders)
                {
                    if (col.gameObject.name == "Collider_Body")
                    {
                        playerBodyCollider = col;
                        break;
                    }
                }
            }
        }

        if (topPoint == null)
        {
            GameObject point = GameObject.Find("TopPoint");

            if (point != null)
                topPoint = point.transform;
        }
    }

    private bool HasPlayerReferences()
    {
        return player != null &&
               movement != null &&
               playerBodyCollider != null &&
               floorCollider != null &&
               hasOriginalPosition;
    }

    // ==========================================
    // Landing Detection
    // ==========================================

    private void CheckLanding()
    {
        if (!floorCollider.enabled ||
            !playerBodyCollider.enabled)
            return;

        if (player.CurrentControllerMode != ControllerMode.Manual)
            return;

        if (Time.time - lastBounceTime < bounceCooldown)
            return;

        // 下降中のみ判定
        if (movement.CurrentVelocity.y >= -0.1f)
            return;

        Bounds floor = floorCollider.bounds;
        Bounds body = playerBodyCollider.bounds;

        float floorTop = floor.max.y;
        float playerFeet = body.min.y;

        bool reachedFloor =
            playerFeet <= floorTop + contactTolerance;

        bool insideXZ =
            body.max.x >= floor.min.x &&
            body.min.x <= floor.max.x &&
            body.max.z >= floor.min.z &&
            body.min.z <= floor.max.z;

        if (!reachedFloor || !insideXZ)
            return;

        StartBounce(floorTop, playerFeet);
    }

    // ==========================================
    // Start Bounce
    // ==========================================

    private void StartBounce(
        float floorTop,
        float playerFeet)
    {
        if (isBouncing)
            return;

        // 1. 地板上方に位置補正
        Vector3 position = player.transform.position;

        position.y +=
            floorTop + groundClearance - playerFeet;

        player.transform.position = position;

        // 2. 起点と目標位置
        bounceStart = position;

        bounceTarget = topPoint != null
            ? topPoint.position
            : originalPosition;

        bounceTarget.y -= topOffset;

        if (!restoreXZPosition)
        {
            bounceTarget.x = bounceStart.x;
            bounceTarget.z = bounceStart.z;
        }

        // 目標点が床より下なら反発を開始しない
        if (bounceTarget.y <= bounceStart.y)
        {
            Debug.LogWarning(
                "[TutorialBounceFloor] " +
                "TopPoint must be above the floor.",
                this
            );

            return;
        }


        // 1. 先取消 Boost Ring 加速
        movement.CancelBoost();

        // 2. 清除撞地前的高速下降速度
        movement.SetVelocity(Vector3.zero);

        // 3. 暫停原本玩家操作與移動系統
        player.PausePlay();
        pausedByThisScript = true;

        // 4. 強制切回一般姿勢
        ForceNormalPose();

        if (showDebugLog)
        {
            Debug.Log(
                "[TutorialBounceFloor] Landing | " +
                $"Boosting: {movement.IsBoosting} | " +
                $"PoseInput: {player.InputHandler.PoseInput:F2} | " +
                $"Mode: {player.CurrentControllerMode}",
                this
            );
        }


        // 5. 反発開始
        bounceElapsed = 0f;
        isBouncing = true;

        Physics.SyncTransforms();

        if (showDebugLog)
        {
            Debug.Log(
                "[TutorialBounceFloor] Bounce Started. " +
                "Player controls locked.",
                this
            );
        }
    }

    // ==========================================
    // Update Bounce
    // ==========================================

    private void UpdateBounce()
    {

        if (player.CurrentControllerMode != ControllerMode.Cutscene)
        {
            player.PausePlay();
        }

        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;
        ForceNormalPose();
        bounceElapsed += dt;

        float t = Mathf.Clamp01(
            bounceElapsed / Mathf.Max(0.1f, bounceDuration)
        );

        // 上昇開始は速く、最高点では減速
        float easedT = Mathf.Sin(
            t * Mathf.PI * 0.5f
        );

        Vector3 oldPosition = player.transform.position;

        Vector3 newPosition = Vector3.Lerp(
            bounceStart,
            bounceTarget,
            easedT
        );

        player.transform.position = newPosition;

        // HUDに反発速度を表示させる
        Vector3 visualVelocity =
            (newPosition - oldPosition) / dt;

        movement.SetVelocity(visualVelocity);

        Physics.SyncTransforms();

        if (t >= 1f)
        {
            FinishBounce();
        }
    }

    // ==========================================
    // Finish Bounce
    // ==========================================



    private void FinishBounce()
    {
        // 1. 結束反彈
        isBouncing = false;

        // 2. 精確回到 TopPoint
        player.transform.position = bounceTarget;

        // 3. 清除舊的移動速度
        movement.CancelBoost();
        movement.SetVelocity(Vector3.zero);

        // 4. 恢復自由落下狀態
        if (player.StateMachine != null &&
            player.StateMachine.StateFreeFall != null)
        {
            player.StateMachine.ChangeState(
                player.StateMachine.StateFreeFall
            );
        }

        // 5. 解除輸入鎖定
        player.SetInputLocked(false);

        // 6. 恢復玩家控制
        player.StartPlay();

        pausedByThisScript = false;
        lastBounceTime = Time.time;

        Physics.SyncTransforms();

        if (showDebugLog)
        {
            Debug.Log(
                "[TutorialBounceFloor] Bounce Finished | " +
                $"Mode: {player.CurrentControllerMode} | " +
                $"InputLocked: {player.InputHandler.IsInputLocked} | " +
                $"Position: {player.transform.position}",
                this
            );
        }
    }



    // ==========================================
    // Restore Controls
    // ==========================================

    private void RestorePlayerControl()
    {
        if (movement != null)
        {
            movement.SetVelocity(Vector3.zero);
        }

        if (player != null && pausedByThisScript)
        {
            player.StartPlay();
        }

        pausedByThisScript = false;
    }

    private void ForceNormalPose()
    {
        if (player == null || player.Animation == null)
            return;

        // 動畫參數改為一般姿勢
        player.Animation.SetPose(0f);

        // 讓身體旋轉回一般姿勢
        player.Animation.RotateTo(0f);
    }


}

