using GController;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerController : MonoBehaviour, IPlayerController
{
    [SerializeField] private ScriptableStats _stats;
    private Rigidbody2D _rb;
    private CapsuleCollider2D _col;
    private FrameInput _frameInput;
    private Vector2 _frameVelocity;
    private bool _cachedQueryStartInColliders;

    #region Interface
    public Vector2 FrameInput => _frameInput.Move;
    public event Action<bool, float> GroundedChanged;
    public event Action Jumped;

    #endregion

    private float _time;
    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<CapsuleCollider2D>();

        _cachedQueryStartInColliders = Physics2D.queriesStartInColliders;
    }

    private void Update()
    {
        _time += Time.deltaTime;
        GatherInput();
    }

    private void FixedUpdate()
    {
        // 将 HandleDash 放在最前面，因为它会覆盖其他移动逻辑
        HandleDash();

        // 如果正在冲刺，就跳过所有常规的移动和物理计算
        if (IsDashing)
        {
            Physics2D.queriesStartInColliders = true; // 临时忽略检测
            return;
        }

        CheckCollisions();

        HandleJump();
        HandleDirection();
        HandleGravity();

        ApplyMovement();
        Debug.Log(_externalVelocity);
        _externalVelocity = Vector2.zero;
    }

    private void GatherInput()
    {
        _frameInput = new FrameInput
        {
            Dash = Input.GetKeyDown(KeyCode.X),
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
        if (_frameInput.Dash)
        {
            _dashToConsume = true;
        }
    }

    #region collision

    private float _frameLeftGrounded = float.MinValue;
    private bool _grounded;

    private void CheckCollisions()
    {
        Physics2D.queriesStartInColliders = false;
        bool groundHit = Physics2D.CapsuleCast(_col.bounds.center, _col.size, _col.direction, 0, Vector2.down, _stats.GrounderDistance, ~_stats.PlayerLayer);
        bool ceilingHit = Physics2D.CapsuleCast(_col.bounds.center, _col.size, _col.direction, 0, Vector2.up, _stats.GrounderDistance, ~_stats.PlayerLayer);

        if (ceilingHit) _frameVelocity.y = Mathf.Min(0, _frameVelocity.y);

        if (!_grounded&&groundHit)
        {
            _grounded = true;
            _coyoteUsable = true;
            _bufferedJumpUsable = true;
            _endedJumpEarly = true;
            _canDoubleJump = true;
            GroundedChanged?.Invoke(true, Mathf.Abs(_frameVelocity.y));
        }
        else if (_grounded && !groundHit)
        {
            _grounded = false;
            _frameLeftGrounded = _time;
            GroundedChanged?.Invoke(false, 0);

            Physics2D.queriesStartInColliders = _cachedQueryStartInColliders;
        }
    }

    #endregion

    #region Jumping

    private bool _jumpToConsume;
    private bool _bufferedJumpUsable;
    private bool _endedJumpEarly;
    private bool _coyoteUsable;
    private float _timeJumpWasPressed;
    private bool _canDoubleJump;

    private bool HasBufferedJump => _bufferedJumpUsable && _time < _timeJumpWasPressed + _stats.JumpBuffer;
    private bool CanUseCoyote => _coyoteUsable && !_grounded && _time < _frameLeftGrounded + _stats.CoyoteTime;

    private void HandleJump()
    {
        if (!_endedJumpEarly && !_grounded && !_frameInput.JumpHeld && _rb.velocity.y > 0) _endedJumpEarly = true;
        if (!_jumpToConsume && !HasBufferedJump) return;
        if (_grounded || CanUseCoyote) ExecuteJump();
        else if(_canDoubleJump) ExecuteDoubleJump();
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

    private void ExecuteDoubleJump()
    {
        _canDoubleJump = false; // <--- 关键：消耗二段跳的机会
        _endedJumpEarly = false; // 重置提前结束跳跃的状态
        _frameVelocity.y = _stats.DoubleJumpPower; // 使用二段跳力量
        Jumped?.Invoke(); // 触发跳跃事件，让动画和特效响应
    }
    #endregion

    #region Horizontal

    private void HandleDirection()
    {
        if(_frameInput.Move.x == 0)
        {
            var deceleration = _grounded? _stats.GroundDeceleration : _stats.AirDeceleration;
            _frameVelocity.x = Mathf.MoveTowards(_frameVelocity.x, 0, deceleration * Time.fixedDeltaTime);
        }
        else
        {
            var targetSpeed = _frameInput.Move.x * _stats.MaxSpeed;
            _frameVelocity.x = Mathf.MoveTowards(_frameVelocity.x, targetSpeed, _stats.Acceleration * Time.fixedDeltaTime);
        }
    }

    #endregion

    #region Dashing
    public bool IsDashing { get; private set; } // 公开一个只读属性，方便其他脚本（比如AnimatorController）读取冲刺状态
    private bool _dashToConsume;
    private bool _canDash;
    private float _dashCooldownTimer;

    private void HandleDash()
    {
        // 更新冷却计时器
        _dashCooldownTimer -= Time.fixedDeltaTime;
        _canDash = _dashCooldownTimer <= 0;

        // 检测是否要开始冲刺
        if (_dashToConsume && _canDash && _grounded) // <-- 关键：添加 _grounded 条件，限制只能在地面冲刺
        {
            StartCoroutine(ExecuteDash());
        }
        _dashToConsume = false;
    }

    private IEnumerator ExecuteDash()
    {
        // --- 进入冲刺状态 ---
        IsDashing = true;
        _canDash = false;

        // 暂停常规重力影响
        _frameVelocity.y = 0;

        // 决定冲刺方向
        // 如果没有水平输入，则根据角色当前朝向冲刺
        float dashDirection;
        if (transform.localScale.x > 0) dashDirection = 1; // 假设 scale.x > 0 是朝右
        else dashDirection = -1;
        if (_frameInput.Move.x != 0) dashDirection = Mathf.Sign(_frameInput.Move.x);

        // 直接给刚体一个瞬时水平速度
        _rb.velocity = new Vector2(dashDirection * _stats.DashSpeed, 0);

        // --- 冲刺持续 ---
        yield return new WaitForSeconds(_stats.DashDuration);

        // --- 退出冲刺状态 ---
        IsDashing = false;

        // 冲刺结束后速度清零，以获得一个急停的效果
        // 这样角色就会立即进入 Idle 状态，而不是滑行
        _frameVelocity = Vector2.zero;

        _dashCooldownTimer = _stats.DashCoolDownTime; // 开始冷却
    }
    #endregion

    #region Gravity
    private void HandleGravity()
    {
        if (_grounded && _frameVelocity.y <= 0f)
        {
            _frameVelocity.y = _stats.GroundingForce;
        }
        else
        {
            var inAirGravity = _stats.FallAcceleration;
            if (_endedJumpEarly && _frameVelocity.y > 0) inAirGravity *= _stats.JumpEndEarlyGravityModifier;
            _frameVelocity.y = Mathf.MoveTowards(_frameVelocity.y, -_stats.MaxFallSpeed, inAirGravity * Time.fixedDeltaTime);
        }
    }

    #endregion

    private Vector2 _externalVelocity; // 用于存储来自平台的外部速度

    public void AddExternalVelocity(Vector2 velocity)
    {
        _externalVelocity += velocity;
    }


    private void ApplyMovement() => _rb.velocity = _frameVelocity+_externalVelocity;

}



public struct FrameInput
{
    public bool JumpDown;
    public bool JumpHeld;
    public bool Dash;
    public Vector2 Move;
}

public interface IPlayerController
{
    public event Action<bool, float> GroundedChanged;

    public event Action Jumped;
    public Vector2 FrameInput { get; }

    public bool IsDashing { get; }
}
