using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_AnimationTrigger :EntityAnimationTrigger
    {
        private Enemy enemy;

        protected override void Awake()
        {
            base.Awake();
            enemy = GetComponentInParent<Enemy>();
        }

        private void EnableCounterWindow()
        {
            enemy.EnableCounterWindow(true);
        }
        private void DisableCounterWindow()
        {
            enemy.EnableCounterWindow(false);
        }

    }
}
