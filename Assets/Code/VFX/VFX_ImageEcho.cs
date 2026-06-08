using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 冲刺残影：生成时由 <see cref="Entity_VFX.DoImageEchoEffect"/> 填入玩家当前精灵/朝向，
    /// 在 <see cref="fadeDuration"/> 内把 alpha 从 <see cref="startAlpha"/> 淡到 0 后自毁。
    /// 纯视觉、无 Animator（替代教程的 VFX_ImageEcho 动画夹做法）。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class VFX_ImageEcho : MonoBehaviour
    {
        [SerializeField] private float fadeDuration = 0.25f;
        [Range(0f, 1f)]
        [SerializeField] private float startAlpha = 0.6f;

        private SpriteRenderer sr;
        private float life;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            SetAlpha(startAlpha);
        }

        private void Update()
        {
            if (sr == null) { Destroy(gameObject); return; }

            life += Time.deltaTime;
            float t = fadeDuration > 0f ? life / fadeDuration : 1f;
            SetAlpha(Mathf.Lerp(startAlpha, 0f, t));

            if (t >= 1f) Destroy(gameObject);
        }

        private void SetAlpha(float a)
        {
            if (sr == null) return;
            var c = sr.color; c.a = a; sr.color = c;
        }
    }
}
