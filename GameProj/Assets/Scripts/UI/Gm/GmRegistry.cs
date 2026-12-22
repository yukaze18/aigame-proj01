using System;
using System.Collections.Generic;
using Game.Core;
using Game.Data;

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
                // ---- 11 篇 人物与好感度（2026-12-22）：置旗／加熟识度／加势力关系——调常客线用 ----
                new GmTool
                {
                    Id = "set_flag", Name = "置一个旗子",
                    Desc = "往状态旗子里加一个名字（如 next:21005:2；撤旗在对话效果里用 flag-）。下次【开业】抽事件时生效",
                    InputLabel = "旗名", DefaultValue = "next:21005:2",
                    Run = (scr, v) =>
                    {
                        var flag = (v ?? "").Trim();
                        if (flag.Length == 0) throw new ArgumentException("旗子名不能为空");
                        scr.StateNow.Flags.Add(flag);
                        return "已置旗「" + flag + "」（第 " + scr.StateNow.Day + " 天；下次开业抽事件时生效）";
                    }
                },
                new GmTool
                {
                    Id = "add_affection", Name = "加／减熟识度",
                    Desc = "写法 人物id:增减量（如 21005:1）；只改状态，不播到档台词，也不显示数字",
                    InputLabel = "人物:增减", DefaultValue = "21005:1",
                    Run = (scr, v) =>
                    {
                        var p = (v ?? "").Split(':');
                        if (p.Length != 2) throw new ArgumentException("写法是 人物id:增减量，例如 21005:1");
                        int id, delta;
                        if (!int.TryParse(p[0].Trim(), out id) || !int.TryParse(p[1].Trim(), out delta))
                            throw new ArgumentException("人物 id 和增减量都要是整数");
                        if (!Tables.Npcs.ContainsKey(id)) throw new ArgumentException("没有这个人物 id：" + id);
                        var old = scr.StateNow.AffectionOf(id);
                        StoryEffects.AddAffection(scr.StateNow, id, delta, null);
                        return "「" + Tables.Npcs[id].Name + "」熟识度 " + old + " → " + scr.StateNow.AffectionOf(id);
                    }
                },
                new GmTool
                {
                    Id = "add_faction", Name = "加／减势力关系",
                    Desc = "写法 派系id:增减量（如 20001:-1；教廷 20001／商会 20002／贵族 20003）；范围 −100..100",
                    InputLabel = "派系:增减", DefaultValue = "20001:-1",
                    Run = (scr, v) =>
                    {
                        var p = (v ?? "").Split(':');
                        if (p.Length != 2) throw new ArgumentException("写法是 派系id:增减量，例如 20001:-1");
                        int id, delta;
                        if (!int.TryParse(p[0].Trim(), out id) || !int.TryParse(p[1].Trim(), out delta))
                            throw new ArgumentException("派系 id 和增减量都要是整数");
                        if (!Tables.Factions.ContainsKey(id)) throw new ArgumentException("没有这个派系 id：" + id);
                        var old = scr.StateNow.FactionOf(id);
                        StoryEffects.AddFaction(scr.StateNow, id, delta);
                        return "「" + Tables.Factions[id].Name + "」关系 " + old + " → " + scr.StateNow.FactionOf(id);
                    }
                },
            };
        }
    }
}
