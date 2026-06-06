using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 中央增益管理器：集中托管实体身上"激活中"的 buff，处理分组互斥与到期回收。
    /// 与 Entity_Stats / Entity_StatusHandler 平级挂在实体根上（无则由 Object_Buff 拾取时懒挂载）。
    /// 设计目标：可靠 + 可扩展——今后写更多 buff 只需给 Object_Buff 配 buffs/分组，无需改这里。
    /// </summary>
    /// <remarks>
    /// 互斥规则：同一 <c>group</c> 的 buff 互斥——拾取新的会先移除同组旧的再施加（立即生效）。
    /// 空 group 的 buff 不入互斥表，相互叠加（攻速走这条，与元素 buff 并存）。
    /// 修饰器来源用每次施加的 <see cref="Active"/> 实例本身（而非 buffName 字符串），
    /// 因此绝不会与其它来源串号，到期按实例精确移除；buff 寿命归本组件（挂在持久的实体上），
    /// 拾取物可立即销毁而不丢失/泄漏修饰器。
    /// </remarks>
    public class Entity_BuffHandler : MonoBehaviour
    {
        private Entity_Stats _stats;

        // 分组 -> 该组当前激活的 buff 实例（用于互斥替换）。空分组的 buff 不入表，天然叠加。
        private readonly Dictionary<string, Active> _exclusive = new Dictionary<string, Active>();

        // 一次激活的 buff：记录施加了哪些修饰器（用于精确移除）与其计时协程。
        private class Active
        {
            public string label;   // 来源名（仅作辨识/调试用，互斥与移除一律按实例对象）
            public string group;
            public Buff[] buffs;
            public Coroutine timer;
        }

        private void Awake()
        {
            _stats = GetComponent<Entity_Stats>();
        }

        /// <summary>
        /// 施加一组 buff，持续 <paramref name="duration"/> 秒后自动移除。
        /// <paramref name="group"/> 非空且已有同组激活时，先移除旧的再施加新的（互斥替换）。
        /// <paramref name="label"/> 仅作辨识/调试用。
        /// </summary>
        public void Apply(Buff[] buffs, float duration, string group, string label = "")
        {
            if (_stats == null || buffs == null || buffs.Length == 0) return;

            // 同组互斥：先撤销旧的，保证"拾取新元素立即覆盖旧元素"
            if (!string.IsNullOrEmpty(group) && _exclusive.TryGetValue(group, out var prev))
                Remove(prev);

            var active = new Active { label = label, group = group, buffs = buffs };
            foreach (var b in buffs)
                _stats.GetStatByType(b.type)?.AddModifier(b.value, active); // 来源 = 本实例，移除时精确命中

            active.timer = StartCoroutine(ExpireAfter(active, duration));
            if (!string.IsNullOrEmpty(group)) _exclusive[group] = active;
        }

        private IEnumerator ExpireAfter(Active a, float duration)
        {
            yield return new WaitForSeconds(duration);
            Remove(a);
        }

        private void Remove(Active a)
        {
            if (a == null) return;
            if (a.timer != null) StopCoroutine(a.timer);
            if (_stats != null)
                foreach (var b in a.buffs)
                    _stats.GetStatByType(b.type)?.RemoveModifier(a);

            // 仅当该组当前登记的还是它（没被更新的同组 buff 顶替）时才摘除
            if (!string.IsNullOrEmpty(a.group) && _exclusive.TryGetValue(a.group, out var cur) && cur == a)
                _exclusive.Remove(a.group);
        }
    }
}
