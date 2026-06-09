namespace Game.Skills
{
    /// <summary>
    /// 技能升级档位。一个技能在任一时刻只持有一个 upgradeType（None=未解锁）。
    /// 技能树某节点解锁时把该档位写入对应技能（<see cref="Skill_Base.SetSkillUpgrade"/>），
    /// 技能内部用 <see cref="Skill_Base.Unlocked"/> 判断走哪条分支行为。对齐教程 SkillUpgradeType。
    /// </summary>
    public enum SkillUpgradeType
    {
        None,

        // ------ Dash 分支 -------
        Dash,                          // 基础冲刺（躲伤害）
        Dash_CloneOnStart,             // 冲刺起步生成残影（§12 TimeEcho）
        Dash_CloneOnStartAndArrival,   // 冲刺起步与落点各生成一个残影
        Dash_ShardOnStart,             // 冲刺起步生成一枚碎片
        Dash_ShardOnStartAndArrival,   // 冲刺起步与落点各生成一枚碎片

        // ------ Shard 分支 -------
        Shard,                         // 碎片：被敌人碰到或计时到则爆炸
        Shard_MoveToEnemy,             // 碎片飞向最近的敌人
        Shard_Multicast,              // 多重施放：可蓄多枚充能连放
        Shard_Teleport,                // 可与最近一次创建的碎片交换位置
        Shard_TeleportHpRewind,        // 交换位置时把生命回溯到创建碎片时的百分比

        // ------ SwordThrow 分支（§12）-------
        SwordThrow,                    // 基础投剑
        SwordThrow_Pierce,             // 穿刺：穿过 N 个目标
        SwordThrow_Spin,               // 旋转：定点电锯式持续打击
        SwordThrow_Bounce,             // 弹跳：在敌群间弹射

        // ------ TimeEcho 分支（§12）-------
        TimeEcho,                      // 基础召唤残影
        TimeEcho_SingleAttack,         // 残影可发动一次攻击
        TimeEcho_MultiAttack,          // 残影可发动 N 次攻击
        TimeEcho_ChanceToDuplicate,    // 残影攻击时有概率再生成一个残影
        TimeEcho_HealWisp,             // 残影死亡化为精灵，飞回玩家治疗
        TimeEcho_CleanseWisp,          // 精灵额外清除玩家负面状态
        TimeEcho_CooldownWisp,         // 精灵额外减少所有技能冷却

        // ------ Domain 分支（§12）-------
        Domain_SlowingDown,            // 减速领域：可自由活动，敌人大幅减速
        Domain_EchoSpam,               // 悬浮刷残影
        Domain_ShardSpam               // 悬浮刷碎片
    }
}
