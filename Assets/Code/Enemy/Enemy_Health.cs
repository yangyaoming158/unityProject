using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_Health : Entity_Health
    {
        private Enemy _enemy;

        protected override void Awake()
        {
            base.Awake();
            _enemy = GetComponent<Enemy>();
        }

        public override bool TakeDamage(float physicalDamage, float elementalDamage, ElementType element, Transform damageDealer)
        {
            bool hit = base.TakeDamage(physicalDamage, elementalDamage, element, damageDealer);
            // 被玩家攻击就进入战斗（即便这下被闪避，也会被激怒）
            if (!isDead && damageDealer.CompareTag("Player"))
                _enemy.TryEnterBattleState(damageDealer);
            return hit;
        }
    }
}
