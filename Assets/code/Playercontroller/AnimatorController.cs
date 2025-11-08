using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimatorController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator _anim;

    [SerializeField] private SpriteRenderer _sprite;

    [Header("Settings")][SerializeField, Range(1f, 3f)]
    private float _maxIdleSpeed = 2;

    [Header("Particles")][SerializeField] private ParticleSystem _jumpParticles;

    [SerializeField] private ParticleSystem _launchParticles;

    [SerializeField] private ParticleSystem _moveParticles;

    [SerializeField] private ParticleSystem _landParticles;

    [SerializeField] private ParticleSystem _doubleJumpParticles;

    [SerializeField] private ParticleSystem _dashParticles;

    private bool _wasDashing; // 缓存上帧的冲刺状态

    private IPlayerController _player;
    private bool _grounded;
    private Rigidbody2D _rb;
    private ParticleSystem.MinMaxGradient _currentGradient;

    private void Awake()
    {
        _player = GetComponentInParent<IPlayerController>();
        _rb = GetComponentInParent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        _player.Jumped += OnJumped;
        _player.GroundedChanged += OnGroundedChanged;
        _moveParticles.Play();
    }

    private void OnDisable()
    {
        _player.Jumped -= OnJumped;
        _player.GroundedChanged -= OnGroundedChanged;
        _moveParticles.Stop();
    }

    private void Update()
    {
        if (_player == null)
        {
            return;
        }

        DetectGroundColor();

        HandleSpriteFlip();

        HandleIdleSpeed();

        // 持续将父级刚体的垂直速度，传递给 Animator 的 "VelocityY" 参数
        if (_rb != null) // 做个安全检查
        {
            _anim.SetFloat(VelocityYKey, _rb.velocity.y); 
        }

        HandleDashing();

        //AnimatorStateInfo state = _anim.GetCurrentAnimatorStateInfo(0);

        //if (state.IsName("JumpAndFall"))
        //{
        //    Debug.Log("当前动画状态：JumpAndFall");
        //}

        //Debug.Log($"Grounded: {_grounded}, velocityY: {_rb.velocity.y}");
    }

    private void HandleSpriteFlip()
    {
        if (_player.FrameInput.x != 0)
        {
            float direction = _player.FrameInput.x > 0 ? 1 : -1;
            // 翻转整个角色对象，而不是仅仅翻转贴图
            transform.parent.localScale = new Vector3(direction, 1, 1);
        }
    }

    private void HandleDashing()
    {
        bool isCurrentlyDashing = _player.IsDashing;
        // 从 PlayerController 获取冲刺状态，并传递给 Animator
        _anim.SetBool(IsDashingKey, _player.IsDashing);
        // 检测冲刺刚刚开始（状态从 false → true）
        if (!_wasDashing && isCurrentlyDashing)
        {
            _dashParticles.Play(); // 只在冲刺开始时播放一次
        }
        _wasDashing = isCurrentlyDashing; // 更新缓存
    }

    private void HandleIdleSpeed()
    {
        var inputStrength = Mathf.Abs(_player.FrameInput.x);
        _anim.SetFloat(IdleSpeedKey, Mathf.Lerp(1, _maxIdleSpeed, inputStrength));
        _moveParticles.transform.localScale = Vector3.MoveTowards(_moveParticles.transform.localScale, Vector3.one * inputStrength, 2 * Time.deltaTime);
    }

    private void DetectGroundColor()
    {
        var hit = Physics2D.Raycast(transform.position, Vector3.down, 2);

        if (!hit || hit.collider.isTrigger || !hit.transform.TryGetComponent(out SpriteRenderer r)) return;

        var color = r.color;

        _currentGradient = new ParticleSystem.MinMaxGradient(color * 0.9f, color * 1.2f);
        SetColor(_moveParticles);
    }

    private void SetColor(ParticleSystem ps)
    {
        var main = ps.main;

        main.startColor = _currentGradient;
    }

    private void OnJumped()
    {
        _anim.SetTrigger(JumpKey);
        
        _anim.ResetTrigger(GroundedKey);

        if (_grounded)
        {
            SetColor(_jumpParticles);
            SetColor(_launchParticles);
            _jumpParticles.Play();
        }
        else if (!_grounded)
        {
            SetColor(_doubleJumpParticles);
            _doubleJumpParticles.Play();
        }
    }

    private void OnGroundedChanged(bool grounded, float impact)
    {
        _grounded = grounded;
        if (_grounded)
        {
            DetectGroundColor();
            SetColor(_landParticles);

            _anim.SetTrigger(GroundedKey);
            _anim.ResetTrigger(JumpKey); // 着地时重置跳跃，防止卡死在fall状态
            _moveParticles.Play();

            _landParticles.transform.localScale = Vector3.one * Mathf.InverseLerp(0, 40, impact);
            _landParticles.Play();
        }
        else
        {
            _moveParticles.Stop();
        }
    }
    private static readonly int GroundedKey = Animator.StringToHash("Grounded");
    private static readonly int IdleSpeedKey = Animator.StringToHash("IdleSpeed");
    private static readonly int JumpKey = Animator.StringToHash("Jump");
    private static readonly int VelocityYKey = Animator.StringToHash("VelocityY");
    private static readonly int IsDashingKey = Animator.StringToHash("IsDashing");
}
