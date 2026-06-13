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

        [Header("Separation (避免敌人重叠堆叠)")]
        [Tooltip("关闭敌人间物理碰撞后，用此分离行为防止它们完全重叠：检测到附近同类则水平推开")]
        [SerializeField] private bool _enableSeparation = true;
        [SerializeField] private float _separationRadius = 0.8f;  // 多近算"挤在一起"（约身宽）
        [SerializeField] private float _separationSpeed = 2f;     // 分离的水平推速（随距离衰减）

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

        // 分离行为：敌人间已取消物理碰撞（防相向抖动），改用此法防止它们完全重叠堆成一个。
        // 检测半径内的其它敌人（排除箱子），按距离衰减的水平推力叠加到当前速度；完全重叠(dx≈0)时
        // 按实例 ID 定向，保证两个对称叠住的敌人朝相反方向分开。由 Enemy.FixedUpdate 在状态设速之后调用。
        public void ApplySeparation()
        {
            if (!_enableSeparation || _entity.isKnock || !IsGrounded) return;

            var hits = Physics2D.OverlapCircleAll(Rb.position, _separationRadius, 1 << gameObject.layer);
            float push = 0f;
            foreach (var h in hits)
            {
                var other = h.GetComponentInParent<Enemy>();
                if (other == null || other.gameObject == gameObject) continue;   // 排除自己 + 非敌人(箱子)

                float dx = Rb.position.x - other.transform.position.x;
                float dist = Mathf.Abs(dx);
                float dir = dist < 0.05f
                    ? (gameObject.GetInstanceID() < other.gameObject.GetInstanceID() ? -1f : 1f)
                    : Mathf.Sign(dx);
                float falloff = 1f - Mathf.Clamp01(dist / _separationRadius);     // 越近推力越大
                push += dir * falloff;
            }

            if (Mathf.Abs(push) < 0.0001f) return;
            float sepX = Mathf.Clamp(push, -1f, 1f) * _separationSpeed;
            Rb.linearVelocity = new Vector2(Rb.linearVelocity.x + sepX, Rb.linearVelocity.y);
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

        // 在侦测半径内全向找最近的 Player-Tag 目标（真玩家 + 时间残影诱饵），供战斗中动态重选目标（残影抢仇恨）。
        // 与 PlayerDetection 不同：不分朝向、按圆形范围；只认 Player tag（排除同层但非玩家的物体）。
        public Transform FindNearestPlayerTarget()
        {
            Vector2 center = _playerCheck != null ? (Vector2)_playerCheck.position : Rb.position;
            var hits = Physics2D.OverlapCircleAll(center, _playerCheckDistance, _playerLayer);
            Transform nearest = null;
            float best = float.MaxValue;
            foreach (var h in hits)
            {
                if (h == null || !h.CompareTag("Player")) continue;
                float d = Vector2.Distance(center, h.transform.position);
                if (d < best) { best = d; nearest = h.transform; }
            }
            return nearest;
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
