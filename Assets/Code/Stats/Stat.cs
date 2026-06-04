using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 单个可被修饰的属性值：baseValue（序列化、Inspector 可调）+ 一组运行时修饰器。
    /// GetValue() 用脏标缓存，避免每帧重复求和；任何改动（改基础值 / 加减修饰器）置脏。
    /// 装备、buff、异常状态都通过 AddModifier / RemoveModifier 改动最终值。
    /// 对齐教程 Stat，但适配本项目"SO 存基础值、运行时叠修饰器"的用法。
    /// </summary>
    [System.Serializable]
    public class Stat
    {
        [SerializeField] private float baseValue;

        // 运行时修饰器列表（不序列化，避免把临时 buff 存进资产）
        private readonly List<StatModifier> modifiers = new List<StatModifier>();
        private bool isDirty = true;
        private float cachedValue;

        public Stat() { }
        public Stat(float baseValue) { this.baseValue = baseValue; }

        public float GetValue()
        {
            if (isDirty)
            {
                cachedValue = baseValue;
                for (int i = 0; i < modifiers.Count; i++)
                    cachedValue += modifiers[i].value;
                isDirty = false;
            }
            return cachedValue;
        }

        public float GetBaseValue() => baseValue;

        public void SetBaseValue(float value)
        {
            baseValue = value;
            isDirty = true;
        }

        public void AddModifier(float value, object source)
        {
            modifiers.Add(new StatModifier(value, source));
            isDirty = true;
        }

        // 移除指定来源添加的全部修饰器（卸装备 / buff 结束）
        public void RemoveModifier(object source)
        {
            int removed = modifiers.RemoveAll(m => m.source == source);
            if (removed > 0) isDirty = true;
        }
    }
}
