using GController;
using System;
using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public class PlayerController : MonoBehaviour, IPlayerController
    {
        #region Configuration
        [Header("Configuration")]
        public ScriptableStats _stats;
        [SerializeField] LayerMask groundLayer;
        private Entity _entity;
        #endregion

        #region Components & State
        public Rigidbody2D Rb { get; private set; }
        private CapsuleCollider2D _col;
        private CollisionChecker2D _collisions;

        // 状态查询
        private FrameInput _frameInput;
        public Vector2 FrameInput => _frameInput.Move;
        public bool JumpPressed => _frameInput.JumpDown;
        public bool DashPressed => _frameInput.Dash;
        public bool AttackPressed => _frameInput.Attack;
        public bool CounterPressed => _frameInput.Counter;
        public bool SkillCastPressed => _frameInput.Skill;   // §11：R 键施放技能（时间碎片）
        public bool SpellCastPressed => _frameInput.Spell;   // §12：E 键施放时间残影
        public bool SwordAimPressed => _frameInput.SwordAim;                  // §12：Q 进入投剑瞄准
        public bool SwordThrowConfirmPressed => _frameInput.SwordThrowConfirm; // §12：左键/松开 Q 确认投出
        public bool DomainCastPressed => _frameInput.DomainCast;              // §12：F 释放领域
        public Vector2 AimWorldPosition => _frameInput.AimWorld;              // §12：鼠标世界坐标（瞄准）
        public bool InteractPressed => _frameInput.Interact;                  // §14：W/↑ 与 NPC 交互
        public bool IsGrounded => _grounded;
        public bool IsWallSliding => _isAgainstWall;
        public bool IsWallJumpLocked => _wallJumpLockoutTime > 0;
        public bool IsDashing { get; private set; }
        public bool IsAttacking { get; private set; }
        public int FacingDirection { get; private set; } = 1;

        // 冰冻减速倍率：1 = 正常，<1 变慢（由 Player.SlowDownEntityCo 控制）。作用于水平移动目标速度。
        public float MoveSpeedMultiplier { get; set; } = 1f;

        // 内部变量
        private bool _grounded;
        private bool _isAgainstWall;
        private float _time;
        private float _wallJumpLockoutTime;
        private float _dashCooldownTimer;
        private Vector2 _frameVelocity;
        private Vector2 _externalVelocity;

        // 跳跃缓冲相关
        private bool _jumpToConsume;
        private bool _bufferedJumpUsable;
        private bool _endedJumpEarly;
        private bool _coyoteUsable;
        private float _frameLeftGrounded = float.MinValue;
        private float _timeJumpWasPressed;

        public bool CanDash => _dashCooldownTimer <= 0;

        // §12 领域升空态用：向上射线探顶的地面层掩码（与碰撞检测同一层）。
        public LayerMask GroundMask => groundLayer;
        #endregion

        #region Events
        public event Action<bool, float> GroundedChanged;
        public event Action Jumped;
        #endregion

        private void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CapsuleCollider2D>();
            _entity = GetComponent<Entity>();
            _collisions = new CollisionChecker2D(_col, groundLayer, new CollisionSettings
            {
                groundRayCount = 3,
                groundWidthRatio = 0.9f,
                groundDistance = _stats.GrounderDistance,
                wallDistance = _stats.WallCheckDistance,
                wallOffsetRatio = 0.7f,
                wallRequireBoth = true,
                enableHead = true,
                enableLedge = false,
            });
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void Update()
        {
            _time += Time.deltaTime;

            // 计时器逻辑
            if (_wallJumpLockoutTime > 0) _wallJumpLockoutTime -= Time.deltaTime;
            if (_dashCooldownTimer > 0) _dashCooldownTimer -= Time.deltaTime;
        }

        private void FixedUpdate()
        {
            // 物理帧的核心任务：检测碰撞
            CheckCollisions();

            // 重置外力（如果有外力系统，通常在应用后重置）
            _externalVelocity = Vector2.zero;
        }

        #region Input
        public void GatherInput()
        {
            _frameInput = new FrameInput
            {
                Dash = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.X),
                JumpDown = Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.C),
                JumpHeld = Input.GetButton("Jump") || Input.GetKey(KeyCode.C),
                Attack = Input.GetMouseButtonDown(0),
                Counter = Input.GetMouseButtonDown(1),
                Skill = Input.GetKeyDown(KeyCode.R),
                Spell = Input.GetKeyDown(KeyCode.E),
                SwordAim = Input.GetKeyDown(KeyCode.Q),
                SwordThrowConfirm = Input.GetMouseButtonDown(0) || Input.GetKeyUp(KeyCode.Q),
                DomainCast = Input.GetKeyDown(KeyCode.F),
                Interact = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow),  // §14：与 NPC 交互
                AimWorld = ComputeAimWorld(),
                Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
            };

            // §14：任意全屏 UI 面板打开时屏蔽战斗类输入（攻击/格挡/技能/冲刺/跳跃），避免点 UI（买卖/整理）误触攻击。
            // 保留 Move/Interact：玩家仍可走开以关闭 NPC 面板。
            if (Game.UI.UI_Root.GameplayInputBlocked)
            {
                _frameInput.Attack = false;
                _frameInput.Counter = false;
                _frameInput.Skill = false;
                _frameInput.Spell = false;
                _frameInput.SwordAim = false;
                _frameInput.SwordThrowConfirm = false;
                _frameInput.DomainCast = false;
                _frameInput.Dash = false;
                _frameInput.JumpDown = false;
                _frameInput.JumpHeld = false;
            }

            if (_stats.SnapInput)
            {
                _frameInput.Move.x = Mathf.Abs(_frameInput.Move.x) < _stats.HorizontalDeadZoneThreshold ? 0 : Mathf.Sign(_frameInput.Move.x);
                _frameInput.Move.y = Mathf.Abs(_frameInput.Move.y) < _stats.VerticalDeadZoneThreshold ? 0 : Mathf.Sign(_frameInput.Move.y);
            }

            if (_frameInput.JumpDown)
            {
                _jumpToConsume = true;
                _timeJumpWasPressed = _time;
            }
        }

        // §12：鼠标屏幕坐标 → 世界坐标（投剑瞄准方向）。无主相机时回退到玩家位置。
        private Vector2 ComputeAimWorld()
        {
            var cam = Camera.main;
            if (cam == null) return transform.position;
            Vector3 w = cam.ScreenToWorldPoint(Input.mousePosition);
            return new Vector2(w.x, w.y);
        }
        #endregion

        #region Collision Logic
        private void CheckCollisions()
        {
            _collisions.Settings.groundDistance = _stats.GrounderDistance;
            _collisions.Settings.wallDistance = _stats.WallCheckDistance;

            CollisionState c = _collisions.Probe(FacingDirection);

            _isAgainstWall = c.touchingWall;

            if (c.headHit)
                _frameVelocity.y = Mathf.Min(0, _frameVelocity.y);

            bool groundHit = c.grounded;
            if (!_grounded && groundHit)
            {
                _grounded = true;
                _coyoteUsable = true;
                _bufferedJumpUsable = true;
                _endedJumpEarly = true;
                GroundedChanged?.Invoke(true, Mathf.Abs(_frameVelocity.y));
            }
            else if (_grounded && !groundHit)
            {
                _grounded = false;
                _frameLeftGrounded = _time;
                GroundedChanged?.Invoke(false, 0);
            }
        }
        #endregion

        #region Movement Implementation

        // 处理水平移动速度 (加减速)
        public void HandleDirection()
        {
            if (_entity.isKnock) return;
            // 如果处于蹬墙跳锁定时间，禁止水平移动控制
            if (_wallJumpLockoutTime > 0) return;

            if (_frameInput.Move.x == 0)
            {
                var decel = _grounded ? _stats.GroundDeceleration : _stats.AirDeceleration;
                _frameVelocity.x = Mathf.MoveTowards(_frameVelocity.x, 0, decel * Time.fixedDeltaTime);
            }
            else
            {
                float targetSpeed = _frameInput.Move.x * _stats.MaxSpeed * MoveSpeedMultiplier;
                if (!_grounded) targetSpeed *= _stats.AirDecelerationMultipiler; // 空中移动系数

                _frameVelocity.x = Mathf.MoveTowards(_frameVelocity.x, targetSpeed, _stats.Acceleration * Time.fixedDeltaTime);
            }
        }

        // 检查并执行翻转 (供 MoveState/IdleState 调用，AttackState 不调用以锁定朝向)
        public void CheckFlip()
        {
            if (_frameInput.Move.x != 0)
            {
                int inputDir = _frameInput.Move.x > 0 ? 1 : -1;
                if (inputDir != FacingDirection)
                {
                    Flip();
                }
            }
        }

        public void Flip()
        {
            FacingDirection *= -1;
            transform.localScale = new Vector3(FacingDirection, 1, 1);
        }
        #endregion

        #region Gravity & Jumping
        public void HandleGravity()
        {
            if (_entity.isKnock) return;
            if (_grounded && _frameVelocity.y <= 0f)
            {
                _frameVelocity.y = _stats.GroundingForce;
            }
            else
            {
                var gravity = _stats.FallAcceleration;
                if (_endedJumpEarly && _frameVelocity.y > 0)
                {
                    gravity *= _stats.JumpEndEarlyGravityModifier;
                }
                _frameVelocity.y = Mathf.MoveTowards(_frameVelocity.y, -_stats.MaxFallSpeed, gravity * Time.fixedDeltaTime);
            }
        }

        public void HandleJump()
        {
            // 提前松手检测
            if (!_endedJumpEarly && !_grounded && !_frameInput.JumpHeld && Rb.linearVelocity.y > 0)
            {
                _endedJumpEarly = true;
            }

            bool hasBufferedJump = _bufferedJumpUsable && _time < _timeJumpWasPressed + _stats.JumpBuffer;
            if (!_jumpToConsume && !hasBufferedJump) return;

            // 土狼时间或在地面
            bool canUseCoyote = _coyoteUsable && !_grounded && _time < _frameLeftGrounded + _stats.CoyoteTime;

            if (_grounded || canUseCoyote)
            {
                ExecuteJump();
            }

            _jumpToConsume = false;
        }

        private void ExecuteJump()
        {
            _endedJumpEarly = false;
            _timeJumpWasPressed = 0;
            _bufferedJumpUsable = false;
            _coyoteUsable = false;
            _frameVelocity.y = _stats.JumpPower;
            Jumped?.Invoke();
        }
        #endregion

        #region Abilities (WallJump, Dash, Attack)
        public void HandleSlideSpeed()
        {
            // 滑墙逻辑：一直给一个向下的恒定速度
            float speed = _stats.WallSlideSpeed;
            if (_frameInput.Move.y == 0) speed *= _stats.WallSlideMutipiler; // 不按方向键时滑得慢一点

            _frameVelocity.y = -Mathf.Abs(speed);
        }

        public void PerformWallJump()
        {
            Vector2 jumpPower = _stats.WallJumpForce;
            jumpPower.x *= -FacingDirection; // 向反方向跳

            SetRigidbodyVelocity(jumpPower.x, jumpPower.y);

            _wallJumpLockoutTime = _stats.WallJumpLockoutTime; // 锁定移动控制权
            _jumpToConsume = false;
            _endedJumpEarly = false;
            Flip(); // 蹬墙跳自动翻转
        }

        public void StartDashEffect() => IsDashing = true;

        public void StopDashEffect()
        {
            IsDashing = false;
            _dashCooldownTimer = _stats.DashCoolDownTime;
        }

        public void PerformDash()
        {
            float dir = _frameInput.Move.x != 0 ? Mathf.Sign(_frameInput.Move.x) : FacingDirection;
            SetRigidbodyVelocity(dir * _stats.DashSpeed, 0);
            if (dir != FacingDirection) Flip();
        }

        public void StartAttackEffect() => IsAttacking = true;
        public void EndAttackEffect() => IsAttacking = false;
        #endregion

        #region Apply Movement
        // 供外部直接设置速度 (如: 攻击位移, 蹬墙跳)
        public void SetRigidbodyVelocity(float x, float y)
        {
            if (_entity.isKnock)
                return;
            Rb.linearVelocity = new Vector2(x, y);
            _frameVelocity = Rb.linearVelocity;
        }

        // 最终应用 (通常由 State 的 PhysicsUpdate 调用)
        public void ApplyMovement()
        {
            if (_entity.isKnock) return;
            Rb.linearVelocity = _frameVelocity + _externalVelocity;
        }
        #endregion
    }

    public interface IPlayerController
    {
        public event Action<bool, float> GroundedChanged;
        public event Action Jumped;
        public Vector2 FrameInput { get; }
        public bool IsDashing { get; }
        public bool IsAttacking { get; }
    }

    public struct FrameInput
    {
        public bool JumpDown;
        public bool JumpHeld;
        public bool Dash;
        public bool Attack;
        public bool Counter;
        public bool Skill;
        public bool Spell;             // §12 E：施放时间残影
        public bool SwordAim;          // §12 Q：进入投剑瞄准
        public bool SwordThrowConfirm; // §12 左键/松开 Q：确认投出
        public bool DomainCast;        // §12 F：释放领域
        public bool Interact;          // §14 W/↑：与 NPC 交互
        public Vector2 AimWorld;       // §12 鼠标世界坐标
        public Vector2 Move;
    }
}
