/*
    Obstacle_SelfDestruction.cs
    20261218  hanaue sho
    指定時間後に自身を破棄する
*/

using UnityEngine;

public class Obstacle_SelfDestruction : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Parameters -----
    // --------------------------------------------------
    [Header("Parameters")]
    [SerializeField] private float _lifeTime = 5.0f;

    // --------------------------------------------------
    // ----- Unity Events -----
    // --------------------------------------------------
    private void Start()
    {
        Destroy(gameObject, Mathf.Max(0.0f, _lifeTime));
    }

    // --------------------------------------------------
    // ----- Setup -----
    // --------------------------------------------------
    public void Setup(float lifeTime)
    {
        _lifeTime = lifeTime;
    }
}