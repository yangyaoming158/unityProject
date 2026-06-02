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

        public override void TakeDamage(float damage, Transform damageDealer)
        {
            base.TakeDamage(damage, damageDealer);
            if (isDead)
                return;
            if (damageDealer.CompareTag("Player"))
                _enemy.TryEnterBattleState(damageDealer);

        }
    }
}
