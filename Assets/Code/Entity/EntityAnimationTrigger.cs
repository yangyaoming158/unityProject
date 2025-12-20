using UnityEngine;

public class EntityAnimationTrigger : MonoBehaviour
{
    private Entity entity;
    private Entity_Combat combat;

    protected virtual void Awake()
    {
        entity = GetComponentInParent<Entity>();
        combat = GetComponentInParent<Entity_Combat>();
    }

    private void CurrentStateTrigger()
    {
        entity.CallAnimationTrigger();
    }

    private void AttackTrigger()
    {
        Debug.Log("attack!");
        combat.PerformAttack();
    }
}
