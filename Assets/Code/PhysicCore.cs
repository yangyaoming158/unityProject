using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public class PhysicCore : MonoBehaviour
    {
        #region Configuration
        [Header("Collision Settings")]
        [SerializeField] private LayerMask _groundLayer;
        [SerializeField] private float _groundCheckDist = 0.05f;
        [SerializeField] private float _wallCheckDist = 0.2f;
        [SerializeField] private bool _enableLedgeCheck = true; // 是否开启悬崖检测
        [SerializeField] private float _ledgeCheckDist = 1f;  // 悬崖检测射线的垂直长度
        [SerializeField] private Vector2 _ledgeCheckOffset = new Vector2(0.5f, 0); // 悬崖检测点相对于中心的偏移

        [Header("PlayerDetection")]
        [SerializeField] private LayerMask _playerLayer;
        [SerializeField] private Transform _playerCheck;
        [SerializeField] private float _playerCheckDistance = 10;
        private float _attackDistance = 2;

        #endregion

        #region Components
        public Rigidbody2D Rb { get; private set; }
        public CapsuleCollider2D Col { get; private set; }
        public Animator Anim { get; private set; }
        private Entity _entity;
        private CollisionChecker2D _collisions;
        #endregion

        #region State Properties
        public int FacingDirection { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public bool IsTouchingWall { get; private set; }
        public bool IsLedgeDetected { get; private set; } // 如果为 true，说明前方是悬崖
        public Vector2 CurrentVelocity => Rb.linearVelocity;

        // 冰冻减速倍率：1 = 正常，<1 变慢（由 Enemy.SlowDownEntityCo 控制）。只作用于水平移动。
        public float SlowMultiplier { get; set; } = 1f;
        #endregion

        // 内部工作变量
        private Vector2 _workspace;
        private Vector2 _velocitySet;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Col = GetComponent<CapsuleCollider2D>();
            Anim = GetComponentInChildren<Animator>();
            _entity = GetComponent<Entity>();
            _collisions = new CollisionChecker2D(Col, _groundLayer, new CollisionSettings
            {
                groundRayCount = 1,
                groundWidthRatio = 0.9f,
                groundDistance = _groundCheckDist,
                wallDistance = _wallCheckDist,
                wallOffsetRatio = 0.7f,
                wallRequireBoth = false,
                enableHead = false,
                enableLedge = _enableLedgeCheck,
                ledgeOffset = _ledgeCheckOffset,
                ledgeDistance = _ledgeCheckDist,
            });
            // 确保插值平滑，如果你是做像素游戏，有时候设为 None 也可以
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void FixedUpdate()
        {
            CheckCollisions();
        }

        #region Movement API (供 AI 状态机调用)

        /// <summary>
        /// 设置水平速度 (X轴)，保留当前 Y 轴速度
        /// </summary>
        public void SetVelocityX(float velocity)
        {
            if (_entity.isKnock) return;
            float moveDir = velocity;            // 保留原始方向用于翻转判断
            velocity *= SlowMultiplier;          // 冰冻减速只压缩水平速度（不影响重力/翻转方向）
            _workspace.Set(velocity, Rb.linearVelocity.y);
            Rb.linearVelocity = _workspace;

            // AI 移动时，自动根据速度方向翻转 (可选，也可以手动调用 Flip)
            if (moveDir != 0)
            {
                CheckFlip(moveDir);
            }
        }

        /// <summary>
        /// 设置完整的速度
        /// </summary>
        public void SetVelocity(float x, float y)
        {
            if(_entity.isKnock) return;
            _workspace.Set(x, y);
            Rb.linearVelocity = _workspace;
        }

        /// <summary>
        /// 停止水平移动，保留重力
        /// </summary>
        public void StopX()
        {
            SetVelocityX(0);
        }

        /// <summary>
        /// 应用自定义重力 (如果你的敌人使用 Dynamic Rigidbody 且 gravityScale 不为0，可以不调这个)
        /// 但通常为了精确控制，建议在 State 的 PhysicsUpdate 中调用它
        /// </summary>
        public void ApplyGravity(float gravityForce, float maxFallSpeed)
        {
            if (_entity.isKnock) return;
            if (!IsGrounded)
            {
                float newY = Mathf.MoveTowards(Rb.linearVelocity.y, -maxFallSpeed, gravityForce * Time.fixedDeltaTime);
                SetVelocity(Rb.linearVelocity.x, newY);
            }
        }

        /// <summary>
        /// 检查是否需要根据意图方向翻转
        /// </summary>
        public void CheckFlip(float xVelocity)
        {
            int direction = xVelocity > 0 ? 1 : -1;
            if (direction != FacingDirection)
            {
                Flip();
            }
        }

        /// <summary>
        /// 强制翻转朝向
        /// </summary>
        public void Flip()
        {
            FacingDirection *= -1;
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * FacingDirection;
            transform.localScale = s;
        }

        #endregion

        #region Collision Logic
        private void CheckCollisions()
        {
            _collisions.Settings.groundDistance = _groundCheckDist;
            _collisions.Settings.wallDistance = _wallCheckDist;
            _collisions.Settings.enableLedge = _enableLedgeCheck;
            _collisions.Settings.ledgeDistance = _ledgeCheckDist;
            _collisions.Settings.ledgeOffset = _ledgeCheckOffset;

            CollisionState c = _collisions.Probe(FacingDirection);
            IsGrounded = c.grounded;
            IsTouchingWall = c.touchingWall;
            IsLedgeDetected = c.ledgeDetected;
        }

        public RaycastHit2D PlayerDetection()
        {
            RaycastHit2D hit = Physics2D.Raycast(_playerCheck.position, Vector2.right * FacingDirection, _playerCheckDistance, _playerLayer|_groundLayer);
            if (hit.collider == null || hit.collider.gameObject.layer != LayerMask.NameToLayer("Player"))
                return default;
            return hit;
        }

        #endregion

        // 可视化辅助，方便在编辑器里调整悬崖检测的位置
        private void OnDrawGizmosSelected()
        {
            if (Col == null)
            {
                Col = GetComponent<CapsuleCollider2D>();
            }
            if (Col == null) return;
            if (_playerCheck == null) return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(_playerCheck.position, new Vector3(_playerCheck.position.x + FacingDirection * _playerCheckDistance, _playerCheck.position.y));
            Gizmos.color = Color.red;
            Gizmos.DrawLine(_playerCheck.position, new Vector3(_playerCheck.position.x + FacingDirection * _attackDistance, _playerCheck.position.y));

        }
    }
}
