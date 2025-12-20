using UnityEngine;

public class Enemy_Health : Entity_Health
{
    private Enemy _enemy=>GetComponent<Enemy>();

    public override void TakeDamage(float damage, Transform damageDealer)
    {
        base.TakeDamage(damage, damageDealer);
        if (isDead)
            return;
        if (damageDealer.CompareTag("Player"))
            _enemy.TryEnterBattleState(damageDealer);
        
    }
}
