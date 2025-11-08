using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CoinUI : MonoBehaviour
{
    [SerializeField] private TMP_Text coinQuantityText;
    public static int _currentCoinQuantity;
    //用来保存当前 CoinUI 实例的引用（也就是单例）。

    //因为类方法是 static，不能直接访问非静态字段，所以通过 _instance 可以让静态方法访问到当前挂在场景里的 CoinUI 对象。
    private static CoinUI _instance;

    //这里记录了当前场景中唯一的 CoinUI 实例。
    //这样静态方法 AddCoin() 就能通过 _instance 调用到非静态的 UpdateText()。
    void Awake() => _instance = this;

    // 当这个 UI 对象被激活时 (比如游戏开始)
    private void OnEnable()
    {
        // 订阅事件：当 OnCoinCollected 事件发生时，调用我们的 UpdateCoinText 方法
        GameEvents.OnCoinCollected += UpdateCoinText;
    }

    void Start()
    {
        _currentCoinQuantity = 0;
        UpdateText();
    }

    private void OnDisable()
    {
        // 取消订阅：这是一个非常好的习惯，防止内存泄漏
        GameEvents.OnCoinCollected -= UpdateCoinText;
    }

    // 这个方法会在每次金币被收集时自动被调用
    private void UpdateCoinText(int amount)
    {
        _currentCoinQuantity += amount;
        coinQuantityText.text = _currentCoinQuantity.ToString();
    }

    ////这是一个 静态方法（可以不依赖对象直接调用）。
    ////金币被收集时，调用：
    //public static void AddCoin(int value)
    //{
    //    _currentCoinQuantity += value;
    //    //通过 _instance?.UpdateText() 调用实际 UI 更新函数。
    //    //?. 是空值安全调用符 ——
    //    //如果 _instance 是 null（比如 UI 没加载），不会报错。
    //    _instance?.UpdateText();
    //}

    void UpdateText()
    {
        coinQuantityText.text = _currentCoinQuantity.ToString();
    }
}

