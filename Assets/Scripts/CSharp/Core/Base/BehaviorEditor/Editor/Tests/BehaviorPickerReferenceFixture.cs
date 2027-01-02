using System.Collections.Generic;
using BehaviorEditor;
using UnityEngine;

/// <summary>用于引用数组与循环检测的内存配置夹具。</summary>
public sealed class BehaviorPickerReferenceFixture : ScriptableObject
{
    // 合成行为资产与自循环配置引用，仅供编辑器测试。
    [Tooltip("测试用的行为资产和自循环引用")]
    public Object[] references;

    // 模拟单位配置通过序列化列表保存的行为片段。
    [SerializeField] private List<BehaviorClip> clips = new List<BehaviorClip>();
    public List<BehaviorClip> Clips => clips;
}
