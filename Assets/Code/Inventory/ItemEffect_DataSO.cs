using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 物品效果基类（ScriptableObject）：消耗品使用时调 <see cref="ExecuteEffect"/>；唯一装备（§13.14）则用
    /// <see cref="Subscribe"/>/<see cref="Unsubscribe"/> 挂接玩家的"造成伤害 / 受到伤害"等事件做被动触发。
    /// 子类如治疗 / buff / 给技能点等。对齐教程 ItemEffect_DataSO，适配本项目 Game.Player.Player。
    /// </summary>
    public class ItemEffect_DataSO : ScriptableObject
    {
        [TextArea]
        public string effectDescription;

        // Player 类型在 Game.Player 命名空间，从 Game.Inventory 引用须全限定（否则解析为命名空间，见 CLAUDE.md）
        protected Game.Player.Player player;

        public virtual bool CanBeUsed() => true;

        /// 消耗品立即生效（如喝药回血）。装备被动则留空，靠订阅事件。
        public virtual void ExecuteEffect() { }

        /// 装备唯一物品时订阅玩家事件（缓存 player 引用，子类挂具体事件）。
        public virtual void Subscribe(Game.Player.Player player) => this.player = player;

        /// 卸下唯一物品时退订事件。
        public virtual void Unsubscribe() { }
    }
}
