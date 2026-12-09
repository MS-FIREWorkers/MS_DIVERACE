/*
    LevelScene_State_Loading
    20261207  hanaue sho
    
 */
using UnityEngine;

public class LevelScene_State_Loading : LevelScene_State_Base
{
    // --------------------------------------------------
    // ----- Constructor -----
    // --------------------------------------------------
    public LevelScene_State_Loading(SceneController_Level controller) : base(controller)
    {
        _controller = controller;
    }

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter() 
    {
        Debug.Log("Loading Start");

        // 暗転状態にする
        FadeController.Instance?.SetAlpha(1.0f);

        // プレイヤーの通常制御を停止
        _controller.Player.PausePlay();
        _controller.Player.Movement.SetVelocity(Vector3.zero);
        _controller.Player.Movement.CancelBoost();
    }

    public override void Update() 
    {
        // 初期ロード失敗
        if (_controller.LevelSceneStreamer.IsInitializationFailed)
        {
            return;
        }

        // 初期ロード完了待機
        if (!_controller.LevelSceneStreamer.IsInitialized)
        {
            return;
        }

        // 初期配置
        _controller.InitializeLevel();

        // フェードインへ遷移
        _controller.StateMachine.ChangeState(LevelScene_StateMachine.StateType.FadeIn);

        // TODO : プレイヤーの初期化
        // TODO : カメラの初期化

        // FadeInStateへ遷移
    }
    public override void Exit() 
    {
        Debug.Log("Loading Complete");
    }

}
