/*
    DirectionalLight_Switch
    20261216  hanaue sho
*/
using UnityEngine;


[RequireComponent(typeof(Collider))]
public class DirectionalLight_Switch : MonoBehaviour
{
    // --------------------------------------------------
    // ----- LightData -----
    // --------------------------------------------------
    [SerializeField] private DirectionalLight_Controller _directionalLight;
    private bool _isTriggered;


    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
    private void Awake()
    {
        _directionalLight = FindAnyObjectByType<DirectionalLight_Controller>();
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

        _directionalLight?.ChangeColor();
    }
}