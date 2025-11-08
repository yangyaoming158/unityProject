using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Coin : CollectibleBase
{
    [Header("Coin Specifics")]
    [SerializeField] private int _value = 1; // 金币的价值
    private bool _collected = false; // 上锁，防止金币被重复检测收集
    public override void Collect()
    {
        if (_collected) return;
        _collected = true;
        Debug.Log("!!!!");
        //CoinUI._currentCoinQuantity += _value;
        //CoinUI.AddCoin(_value);
        // --- 修改这里 ---
        // 不再直接引用 UI，而是发布一个全局事件
        GameEvents.CoinCollected(_value);
        Destroy(gameObject);
    }
}
