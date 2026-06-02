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

        public void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            _originalMaterial = sr.material;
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
