/*
    DebugSystem_PlayerCharacter
    20261205  hanaue sho
 */
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DebugSystem_PlayerCharacter : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    [Header("Parameter")]
    [SerializeField] private PlayerMovement_ParameterData _parameterData_00;
    [SerializeField] private PlayerMovement_ParameterData _parameterData_01;
    [SerializeField] private PlayerMovement_ParameterData _currentParameterData;
    [SerializeField] private TextMeshProUGUI _debugParameterDataText;
    public PlayerMovement_ParameterData CurrentParameterData => _currentParameterData;


    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Start()
    {
        ToggleParamterData();
    }
    private void Update()
    {
        // ----- Debug -----
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            ToggleParamterData();
        }
    }

    // --------------------------------------------------
    // ----- ToggleParameter -----
    // --------------------------------------------------
    private void ToggleParamterData()
    {
        Player_Movement movement = FindAnyObjectByType<Player_Movement>();
        if (_debugParameterDataText == null)
        {
            return;
        }

        if (_currentParameterData == _parameterData_00)
        {
            _currentParameterData = _parameterData_01;
            if (movement != null)
            {
                movement.SetParameterData(_parameterData_01);
            }
            _debugParameterDataText.text = "CurrentPara[T]: Slow";
        }
        else
        {
            _currentParameterData = _parameterData_00;
            if (movement != null)
            {
                movement.SetParameterData(_parameterData_00);
            }
            _debugParameterDataText.text = "CurrentPara[T]: Normal";
        }
    }
    public void SetParameterData()
    {
        Player_Movement movement = FindAnyObjectByType<Player_Movement>();
        if (movement == null)
        {
            return;
        }
        movement.SetParameterData(_currentParameterData);


        if (_currentParameterData == _parameterData_00)
        {
            _debugParameterDataText.text = "CurrentPara[T]: Normal";
        }
        else
        {
            _debugParameterDataText.text = "CurrentPara[T]: Slow";
        }
    }


}
