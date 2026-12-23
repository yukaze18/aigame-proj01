using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Data;
using Game.UI;

public partial class AppBootstrap
{
    /// <summary>
    /// 11 篇《人物与好感度》第 0／1 阶段引擎自测（2026-12-22）：
    /// 条件串／效果串、熟识度到档台词、常客回访池、对话运行器（鸦线三次到访）、存档往返。
    /// 全部用内存 state ＋ 新建的 DialogueRunner，不依赖点击 UI（界面另由截图/手玩验）。
    /// </summary>
    static void SelfTestStory(CounterScreen scr, DemoState st, Action<bool, string> Check)
    {
        // ---------- ① 表：鸦线数据齐、字段齐 ----------
        Check(Tables.Npcs.TryGetValue(21005, out var crow) && crow.IsRegular == 1
              && !string.IsNullOrEmpty(crow.Entrance) && !string.IsNullOrEmpty(crow.Story),
              "表：21005 鸦 is_regular=1、有 story 与 entrance（专属入场）");
        Check(Tables.Events.ContainsKey(61050) && Tables.Events.ContainsKey(61051) && Tables.Events.ContainsKey(61052),
              "表：鸦线三回事件 61050（第 5 天固定）／61051（回访·老样子）／61052（回访·附魔石）都在");
        Check(Tables.Events[61050].FixedDays != null && Tables.Events[61050].FixedDays.Contains(5)
              && Tables.Events[61051].CondFlag == "next:21005:2" && Tables.Events[61052].CondFlag == "next:21005:3",
              "表：61050 fixed_days=5；61051 cond_flag=next:21005:2；61052 cond_flag=next:21005:3（回访旗链）");
        Check(Tables.DialogueOf(17013) != null && (Tables.DialogueOf(17013).Effect ?? "").Contains("flag+next:21005:2")
              && Tables.OptionsOfDialogue(17014).Count == 2 && Tables.OptionsOfDialogue(17021).Count == 2
              && Tables.AffectionsOf(21005).Count >= 3 && Tables.Factions.ContainsKey(20001) && Tables.Factions.ContainsKey(20002),
              "表：17013 置回访旗；17014／17021 各 2 个选项；鸦 3 档熟识度；教廷／商会派系行在");
        Check(Tables.LinesOfDialogue(17017).Count == 1 && Tables.LinesOfDialogue(17017)[0].Text.Contains("，")
              && Tables.LinesOfDialogue(17012).Count == 2 && Tables.LinesOfDialogue(17012)[1].Text.Contains("烈酒，一瓶")
              && Tables.DialogueOf(17012) != null && !Tables.DialogueOf(17012).Desc.Contains("lines"),
              "表：台词改每行 1 句（dialogue_line）——17017 一行含中文逗号、17012 两行第二句含中文逗号，都完整");
        Check(Tables.LinesOfDialogue(17010).Count == 2
              && Tables.LinesOfDialogue(17010)[0].Speaker == "narrator"
              && Tables.LinesOfDialogue(17010)[1].Speaker == "npc",
              "表：dialogue_line 有行级 speaker（17010 第 1 句旁白=narrator、第 2 句人物=npc）");
        Check(Tables.GInt("regular_max_per_day", -1) == 1,
              "表：global.regular_max_per_day=1（回访池每天最多 1 位）");

        // ---------- ② 条件串 ----------
        var s = DemoState.CreateDemo();
        Check(StoryCond.Eval(s, "") && !StoryCond.Eval(s, "flag:nope") && StoryCond.Eval(s, "!flag:nope"),
              "条件串：空＝成立；flag 没置为假；!flag 取反为真");
        s.Flags.Add("next:21005:2");
        s.Affection[21005] = 2;
        s.Faction[20001] = -1;
        s.Day = 5;
        s.SeenDialogues.Add(17014);
        Check(StoryCond.Eval(s, "flag:next:21005:2;aff:21005>=2;fac:20001<=0;day>=5;seen:17014;!flag:other"),
              "条件串：多条用 ; 连接、全部满足才算通过（flag／aff／fac／day／seen／取反）");
        Check(!StoryCond.Eval(s, "aff:21005>=3") && !StoryCond.Eval(s, "day<5") && StoryCond.Eval(s, "day=5"),
              "条件串：>=／<／= 比较都对（不满足就拦下）");

        // ---------- ③ 效果串 ----------
        var e = DemoState.CreateDemo();
        var extra = StoryEffects.Apply(e, "flag+a;flag+b;flag-a;aff:21005+1;fac:20001-1");
        Check(e.Flags.Contains("b") && !e.Flags.Contains("a") && e.AffectionOf(21005) == 1 && e.FactionOf(20001) == -1,
              "效果串：置旗／撤旗／熟识度 +1／势力 −1 逐条执行");
        Check(extra.Count == 1 && extra[0] == "她今天没急着走，在柜台边多站了一会儿。",
              "效果串：熟识度跨过第 1 档时，把该档的 text 作为要接播的台词返回");
        var extra2 = StoryEffects.Apply(e, "aff:21005-5");
        Check(e.AffectionOf(21005) == 0 && extra2.Count == 0,
              "效果串：熟识度可以被减，且不低于 0；往下掉不播到档台词");

        // ---------- ④ 常客回访池 ----------
        var sNo = DemoState.CreateDemo();
        sNo.Day = 3;
        sNo.BeginDay();
        Check(!sNo.Today.Exists(x => x.Id == 61051), "回访池：没置回访旗 next:21005:2 时，61051 不进今天的名单");
        var sYes = DemoState.CreateDemo();
        sYes.Day = 3;
        sYes.Flags.Add("next:21005:2");
        sYes.RegularWeekStamp = sYes.RegularWeekOf(sYes.Day);
        sYes.RegularWeekCount[21001] = 5;       // 让米拉本周封顶，孤立测鸦的回访池
        sYes.BeginDay();
        Check(sYes.Today.Exists(x => x.Id == 61051), "回访池：置了 next:21005:2，第 3 天 61051 进今天的名单");
        var sDay5 = DemoState.CreateDemo();
        sDay5.Day = 5;
        sDay5.BeginDay();
        Check(sDay5.Today.Exists(x => x.Id == 61050), "必出：第 5 天 61050（fixed_days=5）在今天的名单里");
        var sDay2 = DemoState.CreateDemo();
        sDay2.Day = 2;
        sDay2.BeginDay();
        Check(!sDay2.Today.Exists(x => x.Id == 61051), "回访池：第 2 天没有回访旗，61051 不出现");
        var sQuota = DemoState.CreateDemo();
        sQuota.Day = 4;
        sQuota.Flags.Add("next:21005:2");
        sQuota.Flags.Add("next:21005:3");
        sQuota.RegularWeekStamp = sQuota.RegularWeekOf(sQuota.Day);
        sQuota.RegularWeekCount[21001] = 5;
        sQuota.BeginDay();
        var regCount = sQuota.Today.Count(x => x.NpcId == 21005);
        Check(regCount == 1, $"回访池配额：同时满足两条回访条件也只抽 1 位（现在＝{regCount}）；另一条旗子留着下次");

        // ---------- ⑤ 对话运行器：鸦线三回完整走一遍 ----------
        var s3 = DemoState.CreateDemo();
        var r = new DialogueRunner(s3);
        var leave = r.PlayLeave(17013);
        Check(leave.Count == 2 && s3.Flags.Contains("next:21005:2"),
              "鸦线第 1 回：离开对话立刻置旗 next:21005:2（不靠玩家多点一下），台词 2 句留给气泡翻");
        Check(r.Start(17012) && r.CurrentLine.Contains("几枚硬币"), "鸦线第 2 回：到来第一句＝「她把几枚硬币放在柜台上。」");
        Check(r.CurrentSpeakerKey == "narrator" && r.CurrentSpeakerLabel == "旁白",
              "说话人标签：旁白行 → 「旁白」");
        r.Advance();
        Check(r.CurrentLine.Contains("老样子"), "鸦线第 2 回：第二句＝「老样子。烈酒、一瓶。」");
        Check(r.CurrentSpeakerKey == "npc" && r.CurrentSpeakerLabel == "鸦",
              "说话人标签：npc 行 → 段头人物名（鸦）");
        r.Advance();
        Check(!r.Active, "鸦线第 2 回：到来台词翻完自动收（没选项、没效果）");
        Check(r.Start(17017) && r.CurrentLine.Contains("数出钱"), "成交挂点：17017 开播");
        r.Advance();      // 17017 说完 → 效果 aff+1 → 到档台词
        Check(s3.AffectionOf(21005) == 1 && r.CurrentLine == "她今天没急着走，在柜台边多站了一会儿。",
              "成交后：熟识度 21005 到 1，第 1 档台词接在气泡里播（不弹数字）");
        r.Advance();      // 到档台词翻完 → 跳 17014 问她那句
        Check(r.Active && r.CurrentLine.Contains("对旧伤有用吗"), "接着播 17014：她问「这药、对旧伤有用吗？」");
        r.Advance();      // 说完 → 撤回访旗 → 出现选项
        Check(r.WaitingChoice && r.Options.Count == 2 && s3.Flags.Contains("next:21005:3") && !s3.Flags.Contains("next:21005:2"),
              "问话说完：next:21005:2 撤掉、next:21005:3 置上；17014 出现 2 个选项");
        r.Choose(1);      // 不多问 → 熟识度 +1（到第 2 档）→ 先播到档台词
        Check(s3.AffectionOf(21005) == 2 && r.CurrentLine.Contains("把兜帽往后拨了拨") && !s3.Flags.Contains("yax_wound_asked"),
              "选「不多问」：熟识度到 2、先播第 2 档台词；不置 yax_wound_asked");
        r.Advance();      // 17014 到档台词翻完 → 跳 17016 第一句
        Check(r.Active && r.CurrentLine.Contains("接过酒瓶"), "选项效果台词播完 → 跳 17016（第一句「她接过酒瓶，点了下头。」）");
        r.Advance();      // 17016 第二句
        Check(r.CurrentLine.Contains("谢了"), "17016 第二句：「……谢了。」");
        r.Advance();
        Check(!r.Active && s3.SeenDialogues.Contains(18002) && s3.SeenDialogues.Contains(17017) && s3.SeenDialogues.Contains(17014),
              "选项／对话的 once 记下了（18002／17017／17014 都在 SeenDialogues 里）");
        // 第 3 回：没问过旧伤 → 只出现「上次我没多问」那一项
        Check(r.Start(17021) && r.CurrentLine.Contains("收下钱"), "鸦线第 3 回：成交挂点 17021 开播");
        r.Advance();      // 17021 第二句
        r.Advance();      // 17021 说完 → 效果 aff+1（2→3 无新档）→ 出选项
        Check(r.WaitingChoice && r.Options.Count == 1 && r.Options[0].Text.Contains("上次我没多问"),
              "第 3 回选项按旗子筛：没问过旧伤 → 只有「上次我没多问」那一项（18004）");
        r.Choose(0);
        Check(s3.AffectionOf(21005) == 4 && r.CurrentLine.Contains("半个自己人"),
              "选 18004：熟识度 2→3→4，跨过第 3 档，播第 3 档台词");
        r.Advance();      // 到档台词 → 跳 17023
        Check(r.Active && r.CurrentLine.Contains("现在不想"), "第 3 回选项效果播完 → 跳 17023");
        r.Advance(); r.Advance();
        Check(!r.Active, "第 3 回收尾：对话结束，运行器收");

        // 另一支：第 2 回选「问下去」→ 第 3 回只出现「你的旧伤，后来还疼吗？」
        var s4 = DemoState.CreateDemo();
        var r4 = new DialogueRunner(s4);
        r4.Start(17014);
        r4.Advance();
        Check(r4.WaitingChoice && r4.Options.Count == 2, "另一支：单开 17014 也出现两个选项");
        r4.Choose(0);
        Check(s4.Flags.Contains("yax_wound_asked") && s4.AffectionOf(21005) == 0 && r4.Active,
              "选「问下去」：只置 yax_wound_asked，不给熟识度（另一条路才加）");
        var r4b = new DialogueRunner(s4);
        r4b.Start(17021); r4b.Advance(); r4b.Advance(); r4b.Advance();
        Check(r4b.WaitingChoice && r4b.Options.Count == 1 && r4b.Options[0].Text.Contains("你的旧伤"),
              "另一支：问过旧伤 → 第 3 回只出现 18003「你的旧伤，后来还疼吗？」");

        // 只看一次的对话：once=1 的 17014 第二遍直接跳过；没标 once 的 17015 仍能播
        var s5 = DemoState.CreateDemo();
        var r5 = new DialogueRunner(s5);
        r5.Start(17014); r5.Advance(); r5.Choose(0); r5.Advance(); r5.Advance(); // 走完 17014→17015 并收
        Check(!r5.Start(17014) && r5.Start(17015),
              "once=1 管的是 17014 自己：说过的 17014 不再播；17015 这类没标 once 的仍能播");

        // ---------- ⑤b 12 篇：行级说话人／强制离开／离场段到档台词 ----------
        var s6 = DemoState.CreateDemo();
        var r6 = new DialogueRunner(s6);
        var l10 = Tables.LinesOfDialogue(17010);
        var oldSpeaker = l10[1].Speaker;
        try
        {
            l10[1].Speaker = "player";
            r6.Start(17010);
            r6.Advance();
            Check(r6.CurrentSpeakerKey == "player" && r6.CurrentSpeakerLabel == "你",
                  "说话人标签：speaker=player 的行 → 「你」");
        }
        finally { l10[1].Speaker = oldSpeaker; }

        Check(StoryEffects.HasLeave("flag+a;leave") && StoryEffects.HasLeave("leave")
              && !StoryEffects.HasLeave("flag+leave;aff:21005+1"),
              "效果串：能识别独立的 leave 指令（不被 flag+leave 误判）");
        var opt18001 = Tables.DialogueOptions[18001];
        var oldOptEffect = opt18001.Effect;
        try
        {
            opt18001.Effect = "flag+test_leave;leave";
            var sL = DemoState.CreateDemo();
            var rL = new DialogueRunner(sL);
            rL.Start(17014); rL.Advance();
            rL.Choose(0);
            Check(rL.PendingLeave && !rL.Active && sL.Flags.Contains("test_leave")
                  && rL.TakeForcedLeaveExtras().Count == 0,
                  "强制离开：选项 effect 含 leave → 效果照执行、对话立即中止、PendingLeave=true");
        }
        finally { opt18001.Effect = oldOptEffect; }

        var d24 = Tables.DialogueOf(17024);
        var oldD24 = d24.Effect;
        try
        {
            d24.Effect = "aff:21005+1";
            var sP = DemoState.CreateDemo();
            var rP = new DialogueRunner(sP);
            var leaveP = rP.PlayLeave(17024);
            Check(sP.AffectionOf(21005) == 1 && leaveP.Count == 2
                  && leaveP[0].Text.Contains("走了") && leaveP[1].Text.Contains("没急着走"),
                  "离场段：效果当场结算，熟识度到档台词接在离场段台词之后留在气泡里");
        }
        finally { d24.Effect = oldD24; }

        // ---------- ⑤c 12 篇·米拉常客线：表／每周上限／连续天数／来意交替／存档 ----------
        Check(Tables.Npcs.TryGetValue(21001, out var miraRow) && miraRow.IsRegular == 1
              && !string.IsNullOrEmpty(miraRow.Entrance)
              && Tables.Events.ContainsKey(61060) && Tables.Events.ContainsKey(61061)
              && Tables.Events[61060].Weight == 100 && Tables.Events[61061].Weight == 100
              && Tables.Events[61060].WeekCap == 5 && Tables.Events[61060].MaxStreakDays == 2
              && Tables.Events[61060].NoRepeatKind == 1 && Tables.Events[61061].WeekCap == 5
              && Tables.Events[61061].MaxStreakDays == 2 && Tables.Events[61061].NoRepeatKind == 1
              && Tables.Events[61060].TradeKind == "buy" && Tables.Events[61061].TradeKind == "sell",
              "表：米拉 is_regular=1＋专属入场；61060 买材料／61061 卖药水，权重 100，周上限 5／连 2 天／买卖交替");
        Check(Tables.Events[61001].DialogueArrive == 17030 && Tables.Events[61001].DialogueDealt == 17031
              && Tables.Events[61001].DialogueBroke == 17032 && Tables.Events[61001].DialogueLeave == 17033
              && Tables.LinesOfDialogue(17030).Count == 4 && Tables.LinesOfDialogue(17030)[0].Speaker == "narrator"
              && Tables.DialogueOf(17040) != null && Tables.DialogueOf(17040).Kind == "chat",
              "表：61001 首日四段对话已挂；米拉到来 4 句（首句旁白）＋闲聊段在");

        var mLast = DemoState.CreateDemo();
        mLast.Day = 2;
        mLast.RegularWeekStamp = mLast.RegularWeekOf(mLast.Day);
        mLast.RegularWeekCount[21001] = 1;
        mLast.RegularLastDay[21001] = 1;
        mLast.RegularStreak[21001] = 1;
        mLast.RegularLastKind[21001] = "buy";
        mLast.BeginDay();
        var mPick = mLast.Today.Find(x => x.NpcId == 21001);
        Check(mPick != null && mPick.TradeKind == "sell",
              "频率：上次是买（buy）→ 今天只抽卖药水（sell），不连续同向");

        var mStreak = DemoState.CreateDemo();
        mStreak.Day = 3;
        mStreak.RegularWeekStamp = mStreak.RegularWeekOf(mStreak.Day);
        mStreak.RegularWeekCount[21001] = 2;
        mStreak.RegularLastDay[21001] = 2;
        mStreak.RegularStreak[21001] = 2;
        mStreak.RegularLastKind[21001] = "sell";
        mStreak.BeginDay();
        Check(!mStreak.Today.Exists(x => x.Id == 61060 || x.Id == 61061),
              "频率：连续来满 2 天后第 3 天回访池不再抽米拉（不会连来 3 天回访）");

        var mCap = DemoState.CreateDemo();
        mCap.Day = 4;
        mCap.RegularWeekStamp = mCap.RegularWeekOf(mCap.Day);
        mCap.RegularWeekCount[21001] = 5;
        mCap.RegularLastDay[21001] = 3;
        mCap.RegularStreak[21001] = 1;
        mCap.RegularLastKind[21001] = "buy";
        mCap.BeginDay();
        Check(!mCap.Today.Exists(x => x.NpcId == 21001),
              "频率：本周已来 5 次（首日 61001 也计入）→ 不再进候选池，周日也不额外补");

        var mRec = DemoState.CreateDemo();
        mRec.Day = 1;
        mRec.Today = new List<Event> { Tables.Events[61001] };
        mRec.TodayIndex = 0;
        mRec.TakeNext();
        Check(mRec.RegularWeekCountOf(21001) == 1 && mRec.RegularLastKindOf(21001) == "buy"
              && mRec.RegularLastDayOf(21001) == 1,
              "频率记录：首日 61001 计 1 次（周计数 1／上次来意 buy／到访日 1）");
        mRec.Day = 8;
        mRec.Today = new List<Event> { Tables.Events[61060] };
        mRec.TodayIndex = 0;
        mRec.TakeNext();
        Check(mRec.RegularWeekCountOf(21001) == 1 && mRec.RegularStreakOf(21001) == 1,
              "频率记录：换自然周计数清零；隔天再来连续天数从 1 起");
        var dtoM = SaveSystem.BuildDto(mRec, new List<SaveWindowPosition>());
        var mRestore = DemoState.CreateDemo();
        SaveSystem.ApplyState(mRestore, dtoM);
        Check(mRestore.RegularWeekCountOf(21001) == 1 && mRestore.RegularLastKindOf(21001) == "buy"
              && mRestore.RegularLastDayOf(21001) == 8,
              "存档往返：常客频率记录（周计数／上次来意／到访日）跟着状态存读");

        // ---------- ⑥ 存档往返：熟识度／势力／已说过的对话 ----------
        var sa = DemoState.CreateDemo();
        sa.Affection[21005] = 4;
        sa.Faction[20001] = -1;
        sa.Faction[20002] = 2;
        sa.SeenDialogues.Add(17014);
        sa.SeenDialogues.Add(18002);
        sa.Flags.Add("next:21005:3");
        var dto = SaveSystem.BuildDto(sa, new List<SaveWindowPosition>());
        var sb = DemoState.CreateDemo();
        SaveSystem.ApplyState(sb, dto);
        Check(sb.AffectionOf(21005) == 4 && sb.FactionOf(20001) == -1 && sb.FactionOf(20002) == 2
              && sb.SeenDialogues.Contains(17014) && sb.SeenDialogues.Contains(18002)
              && sb.Flags.Contains("next:21005:3"),
              "存档往返：熟识度、势力关系、已说过的对话、回访旗都跟着状态一起存读");
        // 旧档（缺这三项）＝按空处理，不报损坏
        var dtoOld = SaveSystem.BuildDto(DemoState.CreateDemo(), new List<SaveWindowPosition>());
        dtoOld.Affection = null; dtoOld.Faction = null; dtoOld.SeenDialogues = null;
        var sc = DemoState.CreateDemo();
        sc.Affection[21005] = 9;
        SaveSystem.ApplyState(sc, dtoOld);
        Check(sc.AffectionOf(21005) == 0 && sc.FactionOf(20001) == 0 && sc.SeenDialogues.Count == 0,
              "旧档兼容：缺 Affection／Faction／SeenDialogues 时按空恢复，不报错");

        // ---------- ⑦ GM：置旗／熟识度工具能调（自测用主界面那条注册表） ----------
        Check(GmRegistry.Find("set_flag") != null && GmRegistry.Find("add_affection") != null && GmRegistry.Find("add_faction") != null,
              "GM：登记了置旗／加熟识度／加势力关系三个工具");
    }
}
