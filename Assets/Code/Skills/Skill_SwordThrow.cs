using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 投剑技能：鼠标瞄准、抛物线投出一把剑（<see cref="SkillObject_Sword"/>）。四档升级——
    /// 常规 / 穿刺(Pierce) / 旋转(Spin) / 弹跳(Bounce)，各用各自 prefab 与投掷力。
    /// 瞄准/轨迹预测点由 <see cref="Game.Player.Player_SwordThrowState"/> 驱动（Q 进瞄准，左键/松开投出）。
    /// 对齐教程 Skill_SwordThrow，套用本项目命名空间与属性管线。
    /// </summary>
    public class Skill_SwordThrow : Skill_Base
    {
        private SkillObject_Sword currentSword;
        private float currentThrowPower;

        [Header("Regular Sword Upgrade")]
        [SerializeField] private GameObject swordPrefab;
        [Range(0, 10)]
        [SerializeField] private float regularThrowPower = 5;

        [Header("Pierce Sword Upgrade")]
        [SerializeField] private GameObject pierceSwordPrefab;
        public int amountToPierce = 2;
        [Range(0, 10)]
        [SerializeField] private float pierceThrowPower = 5;

        [Header("Spin Sword Upgrade")]
        [SerializeField] private GameObject spinSwordPrefab;
        public int maxDistance = 5;
        public float attacksPerSecond = 6;
        public float maxSpinDuration = 3;
        [Range(0, 10)]
        [SerializeField] private float spinThrowPower = 5;

        [Header("Bounce Sword Upgrade")]
        [SerializeField] private GameObject bounceSwordPrefab;
        public int bounceCount = 5;
        public float bounceSpeed = 12;
        [Range(0, 10)]
        [SerializeField] private float bounceThrowPower = 5;

        [Header("Trajectory prediction")]
        [SerializeField] private GameObject predictionDot;
        [SerializeField] private int numberOfDots = 20;
        [SerializeField] private float spaceBetweenDots = .05f;
        private float swordGravity = 1f;
        private Transform[] dots = new Transform[0];
        private Vector2 confirmedDirection;

        protected override void Awake()
        {
            base.Awake();
            if (swordPrefab != null)
            {
                var prefabRb = swordPrefab.GetComponent<Rigidbody2D>();
                if (prefabRb != null) swordGravity = prefabRb.gravityScale;
            }
            dots = GenerateDots();
        }

        // 已有飞剑时再次施放 → 召回飞剑且不可再投；否则走基类冷却/解锁判定。
        public override bool CanUseSkill()
        {
            UpdateThrowPower();

            if (currentSword != null)
            {
                currentSword.GetSwordBackToPlayer();
                return false;
            }

            return base.CanUseSkill();
        }

        public void ThrowSword()
        {
            GameObject prefab = GetSwordPrefab();
            if (prefab == null) return;

            Vector3 spawnPos = (dots != null && dots.Length > 1) ? dots[1].position : transform.root.position;
            GameObject newSword = Instantiate(prefab, spawnPos, Quaternion.identity);

            currentSword = newSword.GetComponent<SkillObject_Sword>();
            if (currentSword != null) currentSword.SetupSword(this, GetThrowPower());

            SetSkillOnCooldown();
        }

        private GameObject GetSwordPrefab()
        {
            if (Unlocked(SkillUpgradeType.SwordThrow)) return swordPrefab;
            if (Unlocked(SkillUpgradeType.SwordThrow_Pierce)) return pierceSwordPrefab;
            if (Unlocked(SkillUpgradeType.SwordThrow_Spin)) return spinSwordPrefab;
            if (Unlocked(SkillUpgradeType.SwordThrow_Bounce)) return bounceSwordPrefab;

            Debug.Log("未选择有效的投剑升级档！");
            return null;
        }

        private void UpdateThrowPower()
        {
            switch (upgradeType)
            {
                case SkillUpgradeType.SwordThrow: currentThrowPower = regularThrowPower; break;
                case SkillUpgradeType.SwordThrow_Pierce: currentThrowPower = pierceThrowPower; break;
                case SkillUpgradeType.SwordThrow_Spin: currentThrowPower = spinThrowPower; break;
                case SkillUpgradeType.SwordThrow_Bounce: currentThrowPower = bounceThrowPower; break;
            }
        }

        private Vector2 GetThrowPower() => confirmedDirection * (currentThrowPower * 10);

        // 根据方向沿抛物线刷新各预测点位置（玩家原点 + 初速 + 重力下坠）。
        public void PredictTrajectory(Vector2 direction)
        {
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] != null)
                    dots[i].position = GetTrajectoryPoint(direction, i * spaceBetweenDots);
            }
        }

        private Vector2 GetTrajectoryPoint(Vector2 direction, float t)
        {
            float scaledThrowPower = currentThrowPower * 10;
            Vector2 initialVelocity = direction * scaledThrowPower;
            Vector2 gravityEffect = 0.5f * Physics2D.gravity * swordGravity * (t * t);
            Vector2 predictedPoint = (initialVelocity * t) + gravityEffect;
            Vector2 playerPosition = transform.root.position;
            return playerPosition + predictedPoint;
        }

        public void ConfirmTrajectory(Vector2 direction) => confirmedDirection = direction;

        public void EnableDots(bool enable)
        {
            foreach (Transform t in dots)
                if (t != null) t.gameObject.SetActive(enable);
        }

        private Transform[] GenerateDots()
        {
            if (predictionDot == null) return new Transform[0];

            Transform[] newDots = new Transform[numberOfDots];
            for (int i = 0; i < numberOfDots; i++)
            {
                newDots[i] = Instantiate(predictionDot, transform.position, Quaternion.identity, transform).transform;
                newDots[i].gameObject.SetActive(false);
            }
            return newDots;
        }
    }
}
