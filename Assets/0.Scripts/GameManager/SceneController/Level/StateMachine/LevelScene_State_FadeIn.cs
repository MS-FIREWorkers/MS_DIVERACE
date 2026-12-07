/*
    LevelScene_State_FadeIn
    20261119  hanaue sho
    フェードイン待ちクラス
 */
using UnityEngine;

public class LevelScene_State_FadeIn : LevelScene_State_Base
{
    // --------------------------------------------------
    // ----- Constructor -----
    // --------------------------------------------------
    public LevelScene_State_FadeIn(SceneController_Level controller) : base(controller)
    {
        _controller = controller;
    }

    float _elapsedTime = 0.0f;

    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter() { }
    public override void Update() 
    {
        _elapsedTime += Time.deltaTime;

        if (_elapsedTime > 2.0f)
        {
            _controller.StateMachine.ChangeState(LevelScene_StateMachine.StateType.Countdown);
        }

    }
    public override void Exit() { }
}
