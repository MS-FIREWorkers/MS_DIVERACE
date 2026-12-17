using UnityEngine;

public abstract class TutorialStageBase : MonoBehaviour
{
    // ==========================================
    // Stage Information
    // ==========================================

    [Header("Stage Information")]

    public string stageTitle;

    [TextArea(3, 10)]
    public string[] descriptionPages;

    [TextArea(3, 10)]
    public string playingDescription;

    // ==========================================
    // Runtime References
    // ==========================================

    protected Player_CharacterController player;

    protected Player_Movement movement;

    // ==========================================
    // Stage State
    // ==========================================

    public bool IsCompleted { get; private set; }

    public bool IsRunning { get; private set; }

    // ==========================================
    // Enter Stage
    // ==========================================

    public virtual void OnEnter(
        Player_CharacterController targetPlayer)
    {
        player = targetPlayer;

        movement = player.Movement;

        IsCompleted = false;

        IsRunning = false;
    }

    // ==========================================
    // Start Stage
    // ==========================================

    public virtual void OnStart()
    {
        IsRunning = true;
    }

    // ==========================================
    // Update Stage
    // ==========================================

    public abstract void OnTick();

    // ==========================================
    // Exit Stage
    // ==========================================

    public virtual void OnExit()
    {
        IsRunning = false;
    }

    // ==========================================
    // Allowed Input Actions
    // ==========================================

    public virtual string[] GetAllowedActions()
    {
        return new string[]
        {
            "Move"
        };
    }

    // ==========================================
    // Progress UI
    // ==========================================

    public virtual string GetProgressText()
    {
        return "";
    }

    // ==========================================
    // Complete Stage
    // ==========================================

    protected void CompleteStage()
    {
        if (!IsRunning || IsCompleted)
            return;

        IsCompleted = true;
    }
}