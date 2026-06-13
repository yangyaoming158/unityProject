using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 领域圈实体：从 0 Lerp 扩张到最大尺寸，时长到再 Lerp 收缩到 0 后销毁。进圈的敌人加入领域目标池
    /// 并被持续减速（hold，不自动到期），出圈即解除。本体不直接造成伤害——伤害来自域内刷出的残影/碎片。
    /// 对齐教程 SkillObject_DomainExpansion（减速走 Entity.SlowDownEntity(…, hold:true) + StopSlowDown）。
    /// </summary>
    public class SkillObject_DomainExpansion : SkillObject_Base
    {
        private Skill_DomainExpansion domainManager;
        private CircleCollider2D _trigger;   // 收缩开始时关掉，免得"看不见的领域还在减速"

        private float expandSpeed = 2f;
        private float duration;
        private float slowDownPercent = .9f;

        private Vector3 targetScale;
        private bool isShrinking;

        public void SetupDomain(Skill_DomainExpansion manager)
        {
            domainManager = manager;
            _trigger = GetComponent<CircleCollider2D>();

            duration = manager.GetDomainDuration();
            slowDownPercent = manager.GetSlowPercentage();
            expandSpeed = manager.expandSpeed;

            targetScale = Vector3.one * manager.maxDomainSize;
            transform.localScale = Vector3.zero;       // 从 0 开始扩张
            Invoke(nameof(ShrinkDomain), duration);
        }

        private void Update() => HandleScaling();

        private void HandleScaling()
        {
            float sizeDifference = Mathf.Abs(transform.localScale.x - targetScale.x);

            if (sizeDifference > .1f)
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, expandSpeed * Time.deltaTime);

            // 收缩到足够小即销毁（阈值放大些，避免在极小尺寸上拖长尾）。效果已在 ShrinkDomain 提前结束，这里只清场。
            if (isShrinking && transform.localScale.x < .5f)
                TerminateDomain();
        }

        // 领域时间到：立刻"结束效果"——关触发器 + 释放所有被困敌人的减速；之后的收缩纯为视觉表现。
        // 修复"紫圈看似消失但领域还在减速"：原先减速会一直拖到收缩尾巴（碰撞体仍开着、仍在困住敌人）。
        private void ShrinkDomain()
        {
            isShrinking = true;
            targetScale = Vector3.zero;
            if (_trigger != null) _trigger.enabled = false; // 立刻停止困住/减速新进入者
            domainManager?.ClearTargets();                  // 立刻解除所有已被困敌人的减速
        }

        private void TerminateDomain()
        {
            domainManager?.ClearTargets(); // 幂等保险（ShrinkDomain 已清过）
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            // Enemy 在 Game.Enemy 命名空间须全限定；箱子虽同层但无 Enemy 组件 → 返回 null 被排除
            var enemy = collision.GetComponent<Game.Enemy.Enemy>();
            if (enemy == null) return;

            domainManager?.AddTarget(enemy);
            enemy.SlowDownEntity(duration, slowDownPercent, true); // hold：持续减速到出圈/领域结束
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            var enemy = collision.GetComponent<Game.Enemy.Enemy>();
            if (enemy == null) return;

            enemy.StopSlowDown();
        }
    }
}
