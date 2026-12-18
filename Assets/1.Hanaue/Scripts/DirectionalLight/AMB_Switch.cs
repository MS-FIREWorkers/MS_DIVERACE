/*
    AMB_Switch
    20261217  hanaue sho
*/
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

public class AMB_Switch : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Parameter -----
    // --------------------------------------------------
    private bool _isTriggered;
    public enum AMB_Type
    {
        Level_01,
        Level_02,
        Level_03,
        Level_04,
        Level_05,
    }
    [SerializeField] private AMB_Type _type = AMB_Type.Level_01;

    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void OnDestroy()
    {
        // AMB 停止
        //AudioManager.Instance.StopSE(AudioId.AMB_Level_01);
        //AudioManager.Instance.StopSE(AudioId.AMB_Level_02);
        //AudioManager.Instance.StopSE(AudioId.AMB_Level_03);
        //AudioManager.Instance.StopSE(AudioId.AMB_Level_04);
        //AudioManager.Instance.StopSE(AudioId.AMB_Level_05);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (_isTriggered)
        {
            return;
        }

        if (other.GetComponentInParent<Player_CharacterController>() == null)
        {
            return;
        }

        _isTriggered = true;

        // BGM 切り替え
        ChangeAMB();
    }

    private void ChangeAMB()
    {
        // とりあえず止める
        AudioManager.Instance.StopSE(AudioId.AMB_Level_01);
        AudioManager.Instance.StopSE(AudioId.AMB_Level_02);
        AudioManager.Instance.StopSE(AudioId.AMB_Level_03);
        AudioManager.Instance.StopSE(AudioId.AMB_Level_04);
        AudioManager.Instance.StopSE(AudioId.AMB_Level_05);


        // 対応する AMB を再生する
        switch (_type)
        {
            case AMB_Type.Level_01:
                AudioManager.Instance.PlaySE(AudioId.AMB_Level_01);
                break;
            case AMB_Type.Level_02:
                AudioManager.Instance.PlaySE(AudioId.AMB_Level_02);
                break;
            case AMB_Type.Level_03:
                AudioManager.Instance.PlaySE(AudioId.AMB_Level_03);
                break;
            case AMB_Type.Level_04:
                AudioManager.Instance.PlaySE(AudioId.AMB_Level_04);
                break;
            case AMB_Type.Level_05:
                AudioManager.Instance.PlaySE(AudioId.AMB_Level_05);
                break;
        }
    }

}
