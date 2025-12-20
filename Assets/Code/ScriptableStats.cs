using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GController
{
    [CreateAssetMenu(fileName = "New Player Stats", menuName = "MyProject/Stats Preset")]
    public class ScriptableStats : ScriptableObject
    {
        [Header("LAYERS")]
        [Tooltip("将此项设置为玩家所在的图层")]
        public LayerMask PlayerLayer;
        [Header("INPUT")]
        [Tooltip("使所有输入捕捉到整数。防止手柄缓慢行走。推荐设置为true以确保手柄/键盘的一致性。")]
        public bool SnapInput = true;
        [Tooltip("攀爬梯子或攀登边缘前所需的最小输入。避免使用手柄时的意外攀爬"), Range(0.01f, 0.99f)]
        public float VerticalDeadZoneThreshold = 0.3f;
        [Tooltip("识别左右方向前所需的最小输入。避免粘滞手柄的漂移"), Range(0.01f, 0.99f)]
        public float HorizontalDeadZoneThreshold = 0.1f;
        [Header("MOVEMENT")]
        [Tooltip("最大水平移动速度")]
        public float MaxSpeed = 14;
        [Tooltip("玩家获得水平速度的能力")]
        public float Acceleration = 120;
        [Tooltip("玩家停止的速度")]
        public float GroundDeceleration = 60;
        [Tooltip("仅在空中停止输入后的空中减速")]
        public float AirDeceleration = 30;
        [Tooltip("空中移动的减速度")]
        public float AirDecelerationMultipiler = .7f;
        [Tooltip("在地面时施加的恒定向下力。有助于在斜坡上行走"), Range(0f, -10f)]
        public float GroundingForce = -1.5f;
        [Tooltip("地面和天花板检测的检测距离"), Range(0f, 0.5f)]
        public float GrounderDistance = 0.05f;

        [Header("JUMP")]
        [Tooltip("跳跃时施加的瞬时速度")]
        public float JumpPower = 36;
        [Tooltip("最大垂直下降速度")]
        public float MaxFallSpeed = 40;
        [Tooltip("玩家获得下降速度的能力，即空中重力")]
        public float FallAcceleration = 110;
        [Tooltip("提前释放跳跃时增加的重力倍数")]
        public float JumpEndEarlyGravityModifier = 3;
        [Tooltip("土狼跳跃失效前的时间。土狼跳跃允许在离开边缘后仍能执行跳跃")]
        public float CoyoteTime = .15f;
        [Tooltip("跳跃缓冲的时间长度。这允许在实际触地前进行跳跃输入")]
        public float JumpBuffer = .2f;
        [Tooltip("二段跳速度")]
        public float DoubleJumpPower = 18;
        [Header("Dashing")]
        [Tooltip("冲刺速度")]
        public float DashSpeed = 30f;
        [Tooltip("冲刺过程持续时长")]
        public float DashDuration = 1f;
        [Tooltip("冲刺冷却时间")]
        public float DashCoolDownTime = 1f;
        [Header("Wall Mechanics")]
        [Tooltip("水平墙壁检测的检测距离"), Range(0f, 0.5f)]
        public float WallCheckDistance = 0.05f;
        [Tooltip("滑墙时的最大下落速度")]
        public float WallSlideSpeed = 2f;
        [Tooltip("滑墙时的减速幅度")]
        public float WallSlideMutipiler = .3f;
        [Tooltip("蹬墙跳方向及力度")]
        public Vector2 WallJumpForce;
    }
}
