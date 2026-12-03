using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// 读表：<c>Assets/Resources/Data/&lt;表名&gt;.json</c> → 强类型对象。
    /// POCO 由 <c>Tools/export-tables.py</c> 从 xlsx 生成（见 <c>Scripts/Data/Generated/</c>），
    /// 这里只管加载与缓存——**改表不要改代码**。
    /// </summary>
    public static class TableLoader
    {
        static readonly Dictionary<string, object> Cache = new Dictionary<string, object>();

        public static T Load<T>(string tableName) where T : class
        {
            if (Cache.TryGetValue(tableName, out var hit)) return (T)hit;
            var asset = Resources.Load<TextAsset>("Data/" + tableName);
            if (asset == null)
                throw new System.Exception($"读不到表 {tableName}：Assets/Resources/Data/{tableName}.json 不在（跑一下 Tools/export-tables.py）");
            var table = JsonConvert.DeserializeObject<T>(asset.text);
            if (table == null) throw new System.Exception("表解析失败：" + tableName);
            Cache[tableName] = table;
            return table;
        }

        public static void Clear() => Cache.Clear();
    }
}
