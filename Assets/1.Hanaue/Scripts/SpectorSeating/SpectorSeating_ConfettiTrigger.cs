/*
    SpectorSeating_ConfettiTrigger
    20261217  hanaue sho
*/
using UnityEngine;


[RequireComponent(typeof(Collider))]
public class SpectorSeating_ConfettiTrigger : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Paramters -----
    // --------------------------------------------------
    [SerializeField] private ParticleSystem[] _confettiParticles;

    private bool _isTriggered;

    // --------------------------------------------------
    // ----- UnityEvents -----
    // --------------------------------------------------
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

        PlayConfetti();
    }

    private void PlayConfetti()
    {
        foreach (ParticleSystem particle in _confettiParticles)
        {
            Debug.Log("koko");
            particle.Play();
        }
    }
}