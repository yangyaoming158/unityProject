using UnityEngine;

namespace Game.Core
{
    public interface IDamagable
    {
        public void TakeDamage(float damage,Transform damageDealer);
    }
}
