using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_Combat : Entity_Combat
    {
        [Header("Counter Attack Details")]
        [SerializeField] private float counterDuration;

        public bool CounterAttackPerformed()
        {
            bool hasCounteredSomebody = false;
            foreach (var target in GetDetectedCollider())
            {
                ICounterable counterable = target.GetComponent<ICounterable>();
                if(counterable==null) continue;
                if (counterable.CanBeCounter)
                {
                    counterable.HandleCounter();
                    hasCounteredSomebody = true;
                }
            }
            return hasCounteredSomebody;
        }
        public float GetCounterDuration() => counterDuration;
    }
}
