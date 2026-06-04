using System.Collections;
using UnityEngine;
using Game.Core;

namespace Game
{
    /// <summary>
    /// 一条增益：把某个 StatType 临时加 value。
    /// </summary>
    [System.Serializable]
    public class Buff
    {
        public StatType type;
        public float value;
    }

    /// <summary>
    /// 可触碰的增益物体：玩家进入触发器时，按 buffs 给其 Entity_Stats 加一组临时修饰器
    /// （以 buffName 为来源），持续 buffDuration 后移除并销毁自身。漂浮上下浮动作为可见提示。
    /// 复用 §09 的 StatModifier 机制（GetStatByType + AddModifier/RemoveModifier）。对齐教程 Object_Buff。
    /// </summary>
    public class Object_Buff : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Entity_Stats statsToModify;

        [Header("Buff details")]
        [SerializeField] private Buff[] buffs;
        [SerializeField] private string buffName = "buff";
        [SerializeField] private float buffDuration = 4f;
        [SerializeField] private bool canBeUsed = true;

        [Header("Floaty movement")]
        [SerializeField] private float floatSpeed = 1f;
        [SerializeField] private float floatRange = .1f;
        private Vector3 startPosition;

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            startPosition = transform.position;
        }

        private void Update()
        {
            float yOffset = Mathf.Sin(Time.time * floatSpeed) * floatRange;
            transform.position = startPosition + new Vector3(0f, yOffset, 0f);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!canBeUsed) return;

            statsToModify = collision.GetComponent<Entity_Stats>();
            if (statsToModify == null) return; // 非属性实体（无 Entity_Stats）忽略

            StartCoroutine(BuffCo(buffDuration));
        }

        private IEnumerator BuffCo(float duration)
        {
            canBeUsed = false;
            if (sr != null) sr.color = Color.clear; // 拾取后隐藏外观，加成期间保留物体以便到期移除
            ApplyBuff(true);

            yield return new WaitForSeconds(duration);

            ApplyBuff(false);
            Destroy(gameObject);
        }

        private void ApplyBuff(bool apply)
        {
            if (statsToModify == null) return;

            foreach (var buff in buffs)
            {
                var stat = statsToModify.GetStatByType(buff.type);
                if (stat == null) continue;

                if (apply) stat.AddModifier(buff.value, buffName);
                else stat.RemoveModifier(buffName);
            }
        }
    }
}
