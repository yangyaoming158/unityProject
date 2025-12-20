using GController;
using System;
using UnityEngine;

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
    public Rigidbody2D _rb { get; private set; }
    private CapsuleCollider2D _col;

    // 状态查询
    public FrameInput _frameInput;
    public Vector2 FrameInput => _frameInput.Move;
    public bool IsGrounded => _grounded;
    public bool IsWallSliding => _isAgainstWall;
    public bool IsWallJumpLocked => _wallJumpLockoutTime > 0;
    public bool IsDashing { get; private set; }
    public bool IsAttacking { get; private set; }
    public int FacingDirection { get; private set; } = 1;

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
    #endregion

    #region Events
    public event Action<bool, float> GroundedChanged;
    public event Action Jumped;
    #endregion

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<CapsuleCollider2D>();
        _entity = GetComponent<Entity>();
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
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
            Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
        };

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
    #endregion

    #region Collision Logic
    private void CheckCollisions()
    {
        Physics2D.queriesStartInColliders = false;

        Vector2 center = _col.bounds.center;
        float groundDist = _col.bounds.extents.y + _stats.GrounderDistance;
        float wallDist = _col.bounds.extents.x + _stats.WallCheckDistance;
        float width = _col.bounds.extents.x * 0.9f;

        // 1. 地面检测 (3射线)
        bool hitCenter = Physics2D.Raycast(center, Vector2.down, groundDist, groundLayer);
        bool hitLeft = Physics2D.Raycast(center - new Vector2(width, 0), Vector2.down, groundDist, groundLayer);
        bool hitRight = Physics2D.Raycast(center + new Vector2(width, 0), Vector2.down, groundDist, groundLayer);
        bool groundHit = hitCenter || hitLeft || hitRight;

        // 2. 墙壁检测 (双射线：肩部与膝盖)
        float wallOffsetY = _col.bounds.extents.y * 0.7f;
        Vector2 wallTop = center + new Vector2(0, wallOffsetY);
        Vector2 wallBot = center - new Vector2(0, wallOffsetY);

        bool hitWallTop = Physics2D.Raycast(wallTop, Vector2.right * FacingDirection, wallDist, groundLayer);
        bool hitWallBot = Physics2D.Raycast(wallBot, Vector2.right * FacingDirection, wallDist, groundLayer);

        _isAgainstWall = hitWallTop && hitWallBot;

        // 3. 头顶检测
        if (Physics2D.Raycast(center, Vector2.up, groundDist, groundLayer))
        {
            _frameVelocity.y = Mathf.Min(0, _frameVelocity.y);
        }

        // 4. 状态更新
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
            float targetSpeed = _frameInput.Move.x * _stats.MaxSpeed;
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
        if (!_endedJumpEarly && !_grounded && !_frameInput.JumpHeld && _rb.linearVelocity.y > 0)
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

        _wallJumpLockoutTime = 0.2f; // 锁定移动控制权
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
        _rb.linearVelocity = new Vector2(x, y);
        _frameVelocity = _rb.linearVelocity;
    }

    // 最终应用 (通常由 State 的 PhysicsUpdate 调用)
    public void ApplyMovement()
    {
        if (_entity.isKnock) return;
        _rb.linearVelocity = _frameVelocity + _externalVelocity;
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
    public bool JumpUp;
    public bool Dash;
    public Vector2 Move;
}