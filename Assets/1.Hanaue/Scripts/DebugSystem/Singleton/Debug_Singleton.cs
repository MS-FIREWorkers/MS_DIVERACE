/*
    Debug_Singleton
    20261203  hanaue sho
*/
using System.Collections.Generic;
using UnityEngine;

public class Debug_Singleton : MonoBehaviour
{
    private static readonly Dictionary<string, Debug_Singleton> _instances = new();

    [SerializeField] private string _singletonID;

    private string _registeredID;

    private void Awake()
    {
        // IDが未設定の場合はオブジェクト名を使用
        _registeredID = string.IsNullOrEmpty(_singletonID) ? gameObject.name : _singletonID;

        // 同じIDのオブジェクトが存在する場合は破棄
        if (_instances.TryGetValue(_registeredID, out Debug_Singleton instance))
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        // インスタンスを登録
        _instances[_registeredID] = this;

        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        // 自身が登録されている場合のみ解除
        if (_registeredID != null &&
            _instances.TryGetValue(_registeredID, out Debug_Singleton instance) &&
            instance == this)
        {
            _instances.Remove(_registeredID);
        }
    }
}