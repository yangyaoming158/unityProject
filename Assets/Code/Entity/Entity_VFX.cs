using System.Collections;
using UnityEngine;

namespace Game.Core
{
    public class Entity_VFX : MonoBehaviour
    {
        private SpriteRenderer sr;

        [Header("VFX")]
        [SerializeField] private float _onDamageVfxDuration = .2f;
        [SerializeField] private Material _onDamageMaterial;
        private Material _originalMaterial;
        private Coroutine _onDamageCoroutine;

        [Header("异常状态颜色（冰/火/雷）")]
        [SerializeField] private Color _chillColor = Color.cyan;
        [SerializeField] private Color _burnColor = Color.red;
        [SerializeField] private Color _electrifyColor = Color.yellow;

        [Header("自身受击特效（受击时在自身处固定生成）")]
        [Tooltip("自身受击时生成的特效预制体（空=不放；仅玩家赋值=玩家被击中时显示）")]
        [SerializeField] private GameObject _onHitVfx;
        [Tooltip("沿攻击者方向的水平偏移（固定出现位置的微调）")]
        [SerializeField] private float _onHitTowardAttacker = 0.3f;

        [Header("冲刺残影（拖影；仅玩家赋值预制体）")]
        [Tooltip("残影预制体（带 VFX_ImageEcho；空=不放）")]
        [SerializeField] private GameObject _imageEchoPrefab;
        [Range(.01f, .2f)]
        [Tooltip("每隔多少秒生成一张残影")]
        [SerializeField] private float _imageEchoInterval = .05f;
        private Coroutine _imageEchoCo;

        public void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            _originalMaterial = sr.material;
        }

        // 异常状态期间让精灵在 亮/暗 两档对应颜色间闪烁（无预制体也能"看到"状态）
        public void PlayOnStatusVfx(float duration, ElementType element)
        {
            Color effectColor;
            switch (element)
            {
                case ElementType.Ice: effectColor = _chillColor; break;
                case ElementType.Fire: effectColor = _burnColor; break;
                case ElementType.Lightning: effectColor = _electrifyColor; break;
                default: return;
            }
            StartCoroutine(StatusVfxCo(duration, effectColor));
        }

        private IEnumerator StatusVfxCo(float duration, Color effectColor)
        {
            const float tick = .25f;
            float passed = 0f;
            Color lightTone = effectColor * 1.2f;
            Color darkTone = effectColor * .9f;
            bool toggle = false;

            while (passed < duration)
            {
                sr.color = toggle ? lightTone : darkTone;
                toggle = !toggle;
                yield return new WaitForSeconds(tick);
                passed += tick;
            }
            sr.color = Color.white;
        }

        // 冲刺残影：在 duration 内每隔 _imageEchoInterval 生成一张当前姿态的残影（拖影）。
        public void DoImageEchoEffect(float duration)
        {
            if (_imageEchoPrefab == null) return;
            if (_imageEchoCo != null) StopCoroutine(_imageEchoCo);
            _imageEchoCo = StartCoroutine(ImageEchoCo(duration));
        }

        private IEnumerator ImageEchoCo(float duration)
        {
            float passed = 0f;
            while (passed < duration)
            {
                CreateImageEcho();
                yield return new WaitForSeconds(_imageEchoInterval);
                passed += _imageEchoInterval;
            }
        }

        private void CreateImageEcho()
        {
            if (sr == null) return;
            // 在精灵当前世界位姿处生成残影，并复制朝向（玩家用 localScale 翻转，故拷贝 lossyScale）
            var echo = Instantiate(_imageEchoPrefab, sr.transform.position, sr.transform.rotation);
            echo.transform.localScale = sr.transform.lossyScale;
            var echoSr = echo.GetComponentInChildren<SpriteRenderer>();
            if (echoSr != null)
            {
                echoSr.sprite = sr.sprite;
                echoSr.flipX = sr.flipX;
                echoSr.sortingOrder = sr.sortingOrder - 1; // 压在玩家之下
            }
        }

        // 按元素返回对应表现色（技能生成物爆炸特效染色用；None→白）
        public Color GetElementColor(ElementType element)
        {
            switch (element)
            {
                case ElementType.Ice: return _chillColor;
                case ElementType.Fire: return _burnColor;
                case ElementType.Lightning: return _electrifyColor;
                default: return Color.white;
            }
        }

        // 清掉所有 VFX（颜色/材质复位），感电触发链式电击时调用
        public void StopAllVfx()
        {
            StopAllCoroutines();
            sr.color = Color.white;
            sr.material = _originalMaterial;
        }

        public void PlayeDamageVFX()
        {
            if(_onDamageCoroutine!=null)
                StopCoroutine( _onDamageCoroutine );
            _onDamageCoroutine = StartCoroutine(OnDamageVFX());
        }

        private IEnumerator OnDamageVFX()
        {
            sr.material = _onDamageMaterial;
            yield return new WaitForSeconds(_onDamageVfxDuration);
            sr.material = _originalMaterial;
        }

        // 受击时在自身处生成一次性受击特效（朝攻击者方向略微偏移；空引用则跳过）。
        public void PlayOnHitVfx(Transform damageDealer)
        {
            if (_onHitVfx == null) return;
            Vector3 pos = transform.position;
            if (damageDealer != null)
            {
                float dir = damageDealer.position.x > transform.position.x ? 1f : -1f;
                pos += new Vector3(dir * _onHitTowardAttacker, 0f, 0f);
            }
            Instantiate(_onHitVfx, pos, Quaternion.identity);
        }
    }
}
