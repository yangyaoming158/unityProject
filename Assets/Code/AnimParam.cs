
namespace Game.Core
{
    /// <summary>
    /// Central registry of Animator parameter names. Use these constants instead of raw
    /// string literals: a typo then becomes a compile error rather than a silent no-op
    /// (Animator.SetBool/SetTrigger on a missing parameter does nothing).
    ///
    /// Values MUST match the parameter names defined in the Animator Controllers
    /// (Assets/animations/Player.controller and the enemy controller). Many of these are
    /// also passed as EntityState.stateName, where the string doubles as the bool parameter
    /// toggled on Enter()/Exit().
    /// </summary>
    public static class AnimParam
    {
        // --- Player state bool parameters (also used as EntityState.stateName) ---
        public const string Grounded = "Grounded";
        public const string Jump = "Jump";
        public const string WallSlide = "WallSlide";
        public const string Dash = "Dash";
        public const string BasicAttack = "BasicAttack";
        public const string JumpAttack = "JumpAttack";
        public const string CounterAttack = "CounterAttack";
        public const string Dead = "Dead";
        public const string SwordThrow = "SwordThrow";   // §12 投剑瞄准/投掷
        public const string Domain = "Domain";           // §12 领域展开升空悬停态

        // --- Enemy state bool parameters ---
        public const string Idle = "Idle";
        public const string Move = "Move";
        public const string Attack = "Attack";
        public const string Battle = "Battle";
        public const string Stunned = "Stunned";

        // --- Triggers / sub-parameters driven directly from code ---
        public const string BasicAttackIndex = "BasicAttackIndex";
        public const string JumpAttackTrigger = "JumpAttackTrigger";
        public const string CounterAttackPerform = "CounterAttackPerform";

        // 攻速：攻击状态的动画速度倍率（由攻速属性驱动，默认 1 不改变手感）
        public const string AttackSpeedMultiplier = "attackSpeedMultiplier";

        // --- Blend-tree / float parameters ---
        public const string VelocityY = "VelocityY";
        public const string IdleSpeed = "IdleSpeed";
        public const string XVelocity = "XVelocity";
        public const string BattleSpeedAnimMultip = "BattleSpeedAnimMultip";
        public const string MoveSpeedAnimMultip = "MoveSpeedAnimMultip";

        // --- Time Echo 残影（§12，残影自带 Animator） ---
        public const string CanAttack = "canAttack";      // 残影是否会发动攻击（攻击升级档解锁）
        public const string EchoYVelocity = "yVelocity";  // 残影垂直速度（驱动下落/落地混合）

        // --- World objects ---
        public const string Open = "Open";
    }
}
