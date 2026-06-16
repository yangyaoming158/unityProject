namespace Game.Core
{
    /// <summary>
    /// 可交互对象：玩家走近按 W/↑ 时，<see cref="Game.Player.Player"/> 在交互半径内找最近的 IInteractable 调其
    /// <see cref="Interact"/>（打开铁匠仓库/合成、商人商店等）。对齐教程 IInteractable。与 IDamagable/ICounterable 并列。
    /// </summary>
    public interface IInteractable
    {
        void Interact();
    }
}
