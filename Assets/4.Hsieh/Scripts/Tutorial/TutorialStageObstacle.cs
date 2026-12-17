using UnityEngine;

public class TutorialStageObstacle : TutorialStageBase
{
    [Header("Stage Objects")]
    [SerializeField] private GameObject obstacleRoot;

    [Header("Collision Settings")]
    [SerializeField] private PlayerImpactType targetImpactType = PlayerImpactType.Side;
    [SerializeField, Range(0.1f, 1f)] private float boostThreshold = 0.7f;
    [SerializeField, Min(0f)] private float observationTime = 1.5f;

    private bool normalCompleted;
    private bool boostCompleted;

    private bool pendingHit;
    private bool pendingBoost;

    private float observationTimer;

    private void Awake()
    {
        if (obstacleRoot != null)
            obstacleRoot.SetActive(false);
    }

    // Initialize stage
    public override void OnEnter(Player_CharacterController targetPlayer)
    {
        base.OnEnter(targetPlayer);

        normalCompleted = false;
        boostCompleted = false;

        pendingHit = false;
        pendingBoost = false;

        observationTimer = 0f;

        if (obstacleRoot != null)
            obstacleRoot.SetActive(true);
    }

    // Allowed actions
    public override string[] GetAllowedActions()
    {
        return new string[] { "Move", "Rotate", "ChangePostureOnKeyboard" };
    }

    // Start collision detection
    public override void OnStart()
    {
        base.OnStart();

        player.OnObstacleCollision -= OnObstacleHit;
        player.OnObstacleCollision += OnObstacleHit;
    }

    // Record posture at the moment of collision
    private void OnObstacleHit(PlayerImpactType impactType)
    {
        if (!IsRunning || IsCompleted) return;
        if (normalCompleted && boostCompleted) return;
        if (impactType != targetImpactType) return;
        if (player.InputHandler == null) return;

        if (player.StateMachine.CurrentState != player.StateMachine.StateFreeFall)
            return;

        pendingBoost = player.InputHandler.PoseInput >= boostThreshold;
        pendingHit = true;
    }

    // Update stage
    public override void OnTick()
    {
        if (!IsRunning || IsCompleted) return;

        if (pendingHit)
        {
            pendingHit = false;

            // Ignore wall slide and other non-damage states
            if (player.StateMachine.CurrentState == player.StateMachine.StateDamage)
            {
                if (pendingBoost && !boostCompleted)
                {
                    boostCompleted = true;
                    Debug.Log("[Tutorial] Boost collision completed.");
                }
                else if (!pendingBoost && !normalCompleted)
                {
                    normalCompleted = true;
                    Debug.Log("[Tutorial] Normal collision completed.");
                }
            }
        }

        // Wait until both conditions are completed
        if (!normalCompleted || !boostCompleted) return;

        observationTimer += Time.deltaTime;

        if (observationTimer >= observationTime)
            CompleteStage();
    }

    // Progress UI
    public override string GetProgressText()
    {
        return $"通常落下：{GetStatus(normalCompleted)}　　 " +
               $"加速落下：{GetStatus(boostCompleted)}";
    }

    private string GetStatus(bool completed)
    {
        return completed ? "<color=#70E5B3>OK</color>" : "--";
    }

    // Cleanup stage
    public override void OnExit()
    {
        if (player != null)
            player.OnObstacleCollision -= OnObstacleHit;

        if (obstacleRoot != null)
            obstacleRoot.SetActive(false);

        base.OnExit();
    }
}