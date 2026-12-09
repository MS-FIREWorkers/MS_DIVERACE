/*
    LevelScene_State_FadeIn
    20261119  hanaue sho
    フェードイン待ちクラス
 */
using System.Collections;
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

    // --------------------------------------------------
    // ----- Runtime -----
    // --------------------------------------------------
    private bool _isFadeComplete;
    private Coroutine _fadeCoroutine;


    // --------------------------------------------------
    // ----- Lifecycle -----
    // --------------------------------------------------
    public override void Enter()
    {
        _isFadeComplete = false;

        if (FadeController.Instance == null)
        {
            _isFadeComplete = true;
            return;
        }

        _fadeCoroutine = FadeController.Instance.StartCoroutine(FadeInCoroutine());
    }
    public override void Update()
    {
        if (!_isFadeComplete)
        {
            return;
        }

        _controller.StateMachine.ChangeState(LevelScene_StateMachine.StateType.Countdown);
    }
    public override void Exit()
    {
        // フェード途中でステートを抜けた場合
        if (_fadeCoroutine != null && !_isFadeComplete && FadeController.Instance != null)
        {
            // フェード処理自体は最後まで実行させる
            Debug.LogWarning("FadeInState exited before fade completion.");
        }

        _fadeCoroutine = null;
    }

    // --------------------------------------------------
    // ----- FadeIn -----
    // --------------------------------------------------
    private IEnumerator FadeInCoroutine()
    {
        yield return FadeController.Instance.FadeIn();

        _isFadeComplete = true;
    }
}
