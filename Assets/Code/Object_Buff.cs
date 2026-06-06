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
    /// 可触碰的增益物体（buff 的"定义 + 拾取触发器"）：玩家进入触发器时，把这组 buffs + 时长 + 互斥分组
    /// 交给目标身上的 <see cref="Entity_BuffHandler"/>（无则懒挂载），随后销毁自身——加成的施加/计时/到期
    /// 撤销都由 handler 统一维护（同组互斥、异组叠加）。漂浮上下浮动作为可见提示。对齐教程 Object_Buff。
    /// </summary>
    public class Object_Buff : MonoBehaviour
    {
        [Header("Buff details")]
        [SerializeField] private Buff[] buffs;
        [SerializeField] private string buffName = "buff";
        [SerializeField] private float buffDuration = 4f;
        [Tooltip("互斥分组：同组 buff 互相覆盖（如三元素都填 \"Element\"）；留空 = 可与其它 buff 叠加（如攻速）")]
        [SerializeField] private string buffGroup = "";
        [SerializeField] private bool canBeUsed = true;

        [Header("Floaty movement")]
        [SerializeField] private float floatSpeed = 1f;
        [SerializeField] private float floatRange = .1f;
        private Vector3 startPosition;

        private void Awake()
        {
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

            // 仅对带属性的实体生效；buff 寿命交给目标身上的 Entity_BuffHandler（无则懒挂载，保证可用）。
            var stats = collision.GetComponent<Entity_Stats>();
            if (stats == null) return; // 非属性实体（无 Entity_Stats）忽略

            var handler = stats.GetComponent<Entity_BuffHandler>();
            if (handler == null) handler = stats.gameObject.AddComponent<Entity_BuffHandler>();

            canBeUsed = false;
            handler.Apply(buffs, buffDuration, buffGroup, buffName);
            Destroy(gameObject); // 拾取物职责结束，加成由 handler 维护
        }
    }
}
