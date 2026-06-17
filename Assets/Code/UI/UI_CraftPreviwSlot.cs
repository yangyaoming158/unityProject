using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 合成预览里的单条材料需求：材料图标 + "已有/需要"数量（够=绿、不够=红）。由 <see cref="UI_CraftPreviw"/> 填充。
    /// 对齐教程 UI_CraftPreviwSlot（沿用其拼写）。
    /// </summary>
    public class UI_CraftPreviwSlot : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI amountText;

        public void SetSlot(ItemDataSO material, int have, int need)
        {
            gameObject.SetActive(true);
            if (icon != null)
            {
                icon.sprite = material != null ? material.itemIcon : null;
                icon.color = material != null ? Color.white : Color.clear;
            }
            if (amountText != null)
            {
                amountText.text = have + "/" + need;
                amountText.color = have >= need ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.5f, 0.5f);
            }
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
