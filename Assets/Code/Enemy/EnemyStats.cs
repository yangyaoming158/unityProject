using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    /// <summary>
    /// Tunable stats for an enemy, shared via a ScriptableObject so multiple enemy instances
    /// can reference one asset and be balanced in one place (mirrors the player's ScriptableStats).
    /// Default values below are baked from the SampleScene skeleton's serialized values so a
    /// freshly-created asset matches the original tuning.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyStats", menuName = "Game/Enemy Stats")]
    public class EnemyStats : ScriptableObject
    {
        [Header("Movement")]
        public float idleTime = 1;
        public float moveSpeed = 1.4f;
        [Range(0, 2)] public float moveSpeedAnimMultip = 1;

        [Header("Stunned")]
        public float stunnedDuration = 1;
        public Vector2 stunnedVelocity = new Vector2(3, 2);

        [Header("Battle / Attack")]
        public float battleMoveSpeed = 3;
        public float attackDistance = 2;
        public float battleTimeDuration = 3;
        public float minRetreatDistance = 1;
        public Vector2 retreatVelocity = new Vector2(3, 1);
    }
}
