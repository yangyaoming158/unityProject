using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class AnimatorController : MonoBehaviour
    {
        private Animator _anim;
        private Rigidbody2D _rb;
        private IPlayerController _player;
        private float _maxIdleSpeed = 2;
        private float _direction;

        // 这些哈希值是用于混合树（BlendTree）的，比如下落速度、奔跑速度混合
        private static readonly int VelocityYKey = Animator.StringToHash(AnimParam.VelocityY);
        private static readonly int IdleSpeedKey = Animator.StringToHash(AnimParam.IdleSpeed);

        private void Awake()
        {
            _anim = GetComponent<Animator>();
            _rb = GetComponentInParent<Rigidbody2D>();
            _player = GetComponentInParent<IPlayerController>();
        }

        private void Update()
        {
            if (_anim == null || _rb == null) return;

            // 1. 更新垂直速度（用于跳跃/下落的混合树）
            _anim.SetFloat(VelocityYKey, _rb.linearVelocity.y);

            // 2. 更新水平输入强度（用于 Idle 到 Run 的混合树，如果你有的话）
            // 如果你不需要 Idle 里的微动，这个也可以删掉
            var inputStrength = Mathf.Abs(_player.FrameInput.x);
            _anim.SetFloat(IdleSpeedKey, Mathf.Lerp(1, _maxIdleSpeed, inputStrength));

        }

    }
}
