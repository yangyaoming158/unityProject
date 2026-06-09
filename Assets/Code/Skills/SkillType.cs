namespace Game.Skills
{
    /// <summary>
    /// 技能种类（每个具体技能一类）。技能树节点的 SkillDataSO 据此经
    /// <see cref="Game.Player.Player_SkillManager.GetSkillByType"/> 定位到对应技能实例。
    /// TimeEcho 的实现留到 §12（本章 GetSkillByType 对它返回 null）。
    /// </summary>
    public enum SkillType
    {
        Dash,
        TimeEcho,
        TimeShard,
        SwordThrow,        // §12 投剑
        DomainExpansion    // §12 领域展开
    }
}
