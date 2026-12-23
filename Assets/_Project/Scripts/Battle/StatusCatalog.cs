using System;
using UnityEngine;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    public enum StatusType //状态类型
    {
        Buff = 0, Debuff = 1, Neutral = 2
    }
    public enum StackMode //叠加模式
    {
        Independent = 0, //独立叠加
        Refresh = 1, //刷新
        AddValue = 2, //累加数值
        AddDuration = 3, //累加持续时间
        Replace = 4, //替换
        Ignore = 5 //忽略：已存在时不重复施加
    }

    [Serializable]
    public sealed class StatusDefinition
    {
        [Tooltip("唯一状态ID，例如poison")]
        public string id;
        [Tooltip("状态栏显示名称，例如中毒")]
        public string displayName;
        [TextArea(2, 4)]
        [Tooltip("状态效果描述，使用{n}表示效果数值")]
        public string description;
        [Tooltip("状态类型")]
        public StatusType statusType;
        [Tooltip("状态叠加模式")]
        public StackMode stackMode;
        [Tooltip("状态是否可被驱散或净化")]
        public bool canDispel = true;
    }

    [CreateAssetMenu(fileName = "StatusCatalog", menuName = "RewriteRules/Status Catalog")]
    public sealed class StatusCatalog : ScriptableObject
    {
        public StatusDefinition[] statuses;
        private static StatusCatalog current;
        public static StatusCatalog Current
        {
            get
            {
                if (!current)
                {
                    current = Resources.Load<StatusCatalog>("StatusCatalog");
                    if(!current)
                    {
                        throw new InvalidOperationException("缺少 Resources/StatusCatalog 配置文件");
                    }
                }
                return current;
            }
        }
        private Dictionary<string, StatusDefinition> lookup;
        private void BuildLookup()
        {
            var map = new Dictionary<string, StatusDefinition>(StringComparer.Ordinal);
            if(statuses == null || statuses.Length == 0)
                throw new InvalidOperationException("StatusCatalog 中没有状态定义");
            foreach (var status in statuses)
            {
                if(status == null)
                    throw new InvalidOperationException("存在空状态定义");
                if(string.IsNullOrEmpty(status.id))
                    throw new InvalidOperationException("存在没有ID的状态定义");
                if(map.ContainsKey(status.id))
                    throw new InvalidOperationException("$存在重复ID的状态定义{status.id}");
                map.Add(status.id, status);
            }
            lookup = map;
        }

        public StatusDefinition Get(string id)
        {
            if(lookup == null)
                BuildLookup();
            if(lookup.TryGetValue(id, out var status))
            {
                return status;
            }
            throw new InvalidOperationException($"不存在ID为{id}的状态定义");
        }

        private void OnValidate()
        {
            lookup = null;
        }
        [ContextMenu("检查状态配置")]
        public void Validate()
        {
            BuildLookup();
            Debug.Log($"状态配置检查通过，共 {lookup.Count} 种状态。");
        }
    }
    
}