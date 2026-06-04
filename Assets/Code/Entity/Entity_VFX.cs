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
    }
}
