using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class GameEvents
{
    // 定义一个事件，当金币被收集时触发
    // 它会传递一个 int 参数，代表收集到的金币数量
    public static event Action<int> OnCoinCollected;

    // 创建一个方法来方便地触发这个事件
    public static void CoinCollected(int amount)
    {
        OnCoinCollected?.Invoke(amount);
    }
}
