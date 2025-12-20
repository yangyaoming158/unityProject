using UnityEngine;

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
    public Rigidbody2D RB { get; private set; }
    public CapsuleCollider2D Col { get; private set; }
    public Animator Anim { get; private set; }
    private Entity _entity;
    #endregion

    #region State Properties
    public int FacingDirection { get; private set; } = 1;
    public bool IsGrounded { get; private set; }
    public bool IsTouchingWall { get; private set; }
    public bool IsLedgeDetected { get; private set; } // 如果为 true，说明前方是悬崖
    public Vector2 CurrentVelocity => RB.linearVelocity;
    #endregion

    // 内部工作变量
    private Vector2 _workspace;
    private Vector2 _velocitySet;

    private void Awake()
    {
        RB = GetComponent<Rigidbody2D>();
        Col = GetComponent<CapsuleCollider2D>();
        Anim = GetComponentInChildren<Animator>();
        _entity = GetComponent<Entity>();
        // 确保插值平滑，如果你是做像素游戏，有时候设为 None 也可以
        RB.interpolation = RigidbodyInterpolation2D.Interpolate;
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
        _workspace.Set(velocity, RB.linearVelocity.y);
        RB.linearVelocity = _workspace;

        // AI 移动时，自动根据速度方向翻转 (可选，也可以手动调用 Flip)
        if (velocity != 0)
        {
            CheckFlip(velocity);
        }
    }

    /// <summary>
    /// 设置完整的速度
    /// </summary>
    public void SetVelocity(float x, float y)
    {
        if(_entity.isKnock) return;
        _workspace.Set(x, y);
        RB.linearVelocity = _workspace;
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
            float newY = Mathf.MoveTowards(RB.linearVelocity.y, -maxFallSpeed, gravityForce * Time.fixedDeltaTime);
            SetVelocity(RB.linearVelocity.x, newY);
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
        transform.Rotate(0, 180, 0);
        // 或者使用 Scale 翻转:
        // transform.localScale = new Vector3(FacingDirection, 1, 1);
    }

    #endregion

    #region Collision Logic
    private void CheckCollisions()
    {
        Physics2D.queriesStartInColliders = false;

        Vector2 center = Col.bounds.center;
        float groundDist = Col.bounds.extents.y + _groundCheckDist;
        float wallDist = Col.bounds.extents.x + _wallCheckDist;

        // 1. 地面检测 (保持不变)
        IsGrounded = Physics2D.Raycast(center, Vector2.down, groundDist, _groundLayer);

        // --- 2. 墙壁检测 (修改为双射线) ---

        // 计算垂直偏移量：0.7f 代表射线位置在胶囊体高度的 70% 处 (肩部和膝盖)
        // 这样可以避开胶囊体顶端和底端的圆弧区域，检测更准确
        float wallOffsetY = Col.bounds.extents.y * 0.7f;

        Vector2 wallOriginTop = center + new Vector2(0, wallOffsetY); // 头部/肩部
        Vector2 wallOriginBot = center - new Vector2(0, wallOffsetY); // 脚部/膝盖

        // 发射两条射线
        bool hitWallTop = Physics2D.Raycast(wallOriginTop, Vector2.right * FacingDirection, wallDist, _groundLayer);
        bool hitWallBot = Physics2D.Raycast(wallOriginBot, Vector2.right * FacingDirection, wallDist, _groundLayer);

        // 只要任意一条射线检测到墙壁，就判定为撞墙 (OR 逻辑)
        IsTouchingWall = hitWallTop || hitWallBot;

        // Debug 可视化墙壁射线 (建议取消注释以便调试)
        Debug.DrawRay(wallOriginTop, Vector2.right * FacingDirection * wallDist, hitWallTop ? Color.green : Color.red);
        Debug.DrawRay(wallOriginBot, Vector2.right * FacingDirection * wallDist, hitWallBot ? Color.green : Color.red);

        // -------------------------------------

        // 3. 悬崖/边缘检测 (保持不变)
        if (_enableLedgeCheck)
        {
            // 计算检测点：在角色前方 X 距离，下方
            Vector2 ledgeOrigin = center + new Vector2(_ledgeCheckOffset.x * FacingDirection, 0);

            // 向下发射射线。如果没有碰到地面，说明前方是悬崖
            RaycastHit2D hit = Physics2D.Raycast(ledgeOrigin, Vector2.down, _ledgeCheckDist, _groundLayer);

            // 如果没碰到东西(!hit)，或者碰到东西但距离太远，就是悬崖
            IsLedgeDetected = hit.collider == null;

            // Debug Draw
            Debug.DrawRay(ledgeOrigin, Vector2.down * _ledgeCheckDist, IsLedgeDetected ? Color.red : Color.green);
        }

        // 地面检测可视化
        // Debug.DrawRay(center, Vector2.down * groundDist, IsGrounded ? Color.green : Color.red);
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

        Gizmos.color = Color.yellow;
        Vector2 center = Col.bounds.center;
        Vector2 ledgeOrigin = center + new Vector2(_ledgeCheckOffset.x * FacingDirection, 0);
        //Gizmos.DrawLine(ledgeOrigin, ledgeOrigin + Vector2.down * _ledgeCheckDist);
        Gizmos.DrawLine(_playerCheck.position, new Vector3(_playerCheck.position.x + FacingDirection * _playerCheckDistance, _playerCheck.position.y));
        Gizmos.color = Color.red;
        Gizmos.DrawLine(_playerCheck.position, new Vector3(_playerCheck.position.x + FacingDirection * _attackDistance, _playerCheck.position.y));
        
    }
}