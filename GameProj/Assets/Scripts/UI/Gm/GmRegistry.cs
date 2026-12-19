using System;
using System.Collections.Generic;

namespace Game.UI
{
    /// <summary>
    /// **GM 面板的一行 ＝ 一个工具**（规范：仓库根 `GM面板·规范.md`）。
    ///
    /// 加一个 GM 只改这一处：往 <see cref="All"/> 里再写一条 `new GmTool { … }`。
    /// 界面（行高、输入框、执行按钮、滚动、日志）由 `CounterScreen` 的列表统一渲染，
    /// **不要在工具里画任何界面**，也不要自己读按键。
    /// </summary>
    public class GmTool
    {
        /// <summary>英文 id（snake_case）：日志、自测用它寻址。</summary>
        public string Id;
        /// <summary>行标题（中文，动宾短语）。</summary>
        public string Name;
        /// <summary>一行说明：做什么、影响什么、不动什么。</summary>
        public string Desc;
        /// <summary>输入框左侧的标签（空＝这一行没有输入框）。</summary>
        public string InputLabel;
        /// <summary>输入框默认值。</summary>
        public string DefaultValue;
        /// <summary>输入必须是整数（超范围／非数字由面板统一拦）。</summary>
        public bool NeedInt;
        /// <summary>执行：参数＝输入框原文，返回**一行结果**（面板底部显示，同时进日志）。</summary>
        public Func<CounterScreen, string, string> Run;
    }

    /// <summary>
    /// GM 工具的**唯一登记处**。顺序＝面板里的显示顺序（从上往下）。
    /// 加工具前先读 `GM面板·规范.md` 的四步清单。
    /// </summary>
    public static class GmRegistry
    {
        static List<GmTool> _all;

        public static List<GmTool> All
        {
            get { return _all ?? (_all = Build()); }
        }

        /// <summary>自测／重载用：按 id 找一条。</summary>
        public static GmTool Find(string id)
        {
            foreach (var t in All) if (t.Id == id) return t;
            return null;
        }

        static List<GmTool> Build()
        {
            return new List<GmTool>
            {
                new GmTool
                {
                    Id = "jump_day", Name = "跳到第 N 天",
                    Desc = "落到那天的营业前：名单清空、欠费清零；钱货保留",
                    InputLabel = "第", DefaultValue = "7", NeedInt = true,
                    Run = (scr, v) =>
                    {
                        var day = int.Parse(v);
                        if (day < 1) throw new ArgumentException("天数从 1 开始");
                        scr.JumpToDay(day);
                        return "已跳到第 " + day + " 天（未开业）";
                    }
                },
                new GmTool
                {
                    Id = "add_cash", Name = "加现金",
                    Desc = "给店铺现金加一笔（可为负）；不触发成交与记账",
                    InputLabel = "μ", DefaultValue = "500", NeedInt = true,
                    Run = (scr, v) =>
                    {
                        var n = int.Parse(v);
                        scr.AddCash(n);
                        return "现金 " + (n >= 0 ? "+" : "") + n + " → " + scr.CashNow + " μ";
                    }
                },
                new GmTool
                {
                    Id = "add_cook_kit", Name = "添加全部烹饪测试物品",
                    Desc = "创建/清空 GM 烹饪储存区（40×20），放入魔锅、配方书、食材、液体、火源与符文",
                    Run = (scr, v) => scr.GmAddCookKit()
                },
                new GmTool
                {
                    Id = "add_alchemy_kit", Name = "添加全部炼金测试物品",
                    Desc = "创建/清空 GM 炼金储存区（40×20），放入炼金釜、研磨器、萃取器、基底、药水与失败产物",
                    Run = (scr, v) => scr.GmAddAlchemyKit()
                },
            };
        }
    }
}
