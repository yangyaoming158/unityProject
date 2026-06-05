using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 一次性序列帧播放器：把 <see cref="frames"/> 按 <see cref="frameRate"/> 逐帧推给 SpriteRenderer，
    /// 播完一遍后（默认）自毁。用于无 Animator 的纯视觉 VFX（如感电触发的链式落雷）。
    /// 帧序由生成方按精灵在图集中的横向位置排好后填入。日后 CritHit/Hit 等序列也可复用。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class VFX_SpriteSheetPlayer : MonoBehaviour
    {
        [Tooltip("按播放顺序排列的帧（左→右）")]
        [SerializeField] private Sprite[] frames;
        [Tooltip("每秒帧数")]
        [SerializeField] private float frameRate = 14f;
        [Tooltip("播完一遍后销毁自身（一次性 VFX）")]
        [SerializeField] private bool destroyOnFinish = true;
        [Tooltip("循环播放（destroyOnFinish 为 true 时忽略）")]
        [SerializeField] private bool loop = false;

        private SpriteRenderer _sr;
        private int _index;
        private float _timer;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            _index = 0;
            _timer = 0f;
            if (frames != null && frames.Length > 0)
                _sr.sprite = frames[0];
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0 || frameRate <= 0f) return;

            _timer += Time.deltaTime;
            float interval = 1f / frameRate;
            while (_timer >= interval)
            {
                _timer -= interval;
                _index++;

                if (_index >= frames.Length)
                {
                    if (destroyOnFinish) { Destroy(gameObject); return; }
                    if (loop) { _index = 0; }
                    else { _index = frames.Length - 1; return; } // 停在最后一帧
                }

                _sr.sprite = frames[_index];
            }
        }

        /// 由生成方（编辑器自动化）填入帧序。
        public void SetFrames(Sprite[] newFrames) => frames = newFrames;
    }
}
