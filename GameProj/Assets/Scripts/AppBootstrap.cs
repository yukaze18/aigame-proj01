using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Core;
using Game.Data;
using Game.UI;

/// <summary>
/// **唯一入口**（架构方案 §3.4：`Main.unity` ＋ `AppBootstrap`，Play 即启动，没有第二个入口）。
///
/// 启动顺序：**读表 → 建状态 → 用代码生成界面 → 起流程**。
/// 界面不摆预制体；颜色/字号/底图名读 `ui_theme`，坐标与格数读 `ui_layout`，原文读 `ui_text`。
///
/// 自测（命令行，不用人看屏幕）：
///   <c>CrescentLaneMagicShop.exe -screenshot "G:/…/shot.png" -quitAfterShot</c>
///   —— 建完界面后截一张图再退出，用来在没有人盯屏幕时验证"画面到底画出来了没有"。
/// </summary>
public partial class AppBootstrap : MonoBehaviour
{
    public bool LogTableSummary = true;
    /// <summary>运行时由 BootstrapRuntime 创建的界面根（SmokeCheck 用来清理编辑器对象）。</summary>
    public GameObject RuntimeCanvas { get; private set; }

    void Awake()
    {
        Application.targetFrameRate = 60;
    }

    /// <summary>同步初始化：读表 → 建状态 → 建界面 → 接输入。Start 与编辑器 SmokeCheck 共用这一份。</summary>
    CounterScreen BootstrapRuntime(out DemoState state)
    {
        Tables.LoadAll();                                  // 1) 读表（xlsx → JSON → POCO）
        state = DemoState.CreateDemo();                    // 2) 建状态（现在用表里的种子货）
        var canvas = BuildCanvas();                        // 3) 代码生成界面
        RuntimeCanvas = canvas.gameObject;
        var screen = CounterScreen.Build(canvas.transform, state);
        var input = canvas.gameObject.AddComponent<CounterInput>();
        input.Init(screen, canvas);                        // 4) 接上操作（长按拖 / Alt / Q·E）
        return screen;
    }

    /// <summary>编辑器/命令行 SmokeCheck 入口：真正同步跑完初始化；出错会直接抛出。</summary>
    public void SmokeCheckInit() { BootstrapRuntime(out _); }

    IEnumerator Start()
    {
        var args = System.Environment.GetCommandLineArgs();
        var isSelfTest = System.Array.IndexOf(args, "-selftest") >= 0;
        var saveRootIdx = System.Array.IndexOf(args, "-saveRoot");
        if (saveRootIdx >= 0 && saveRootIdx + 1 < args.Length)
            SaveSystem.SaveRootOverride = args[saveRootIdx + 1];
        if (isSelfTest)
        {
            SaveSystem.SaveRootOverride = SaveSystem.NewTestRoot();
            SaveSystem.SimulateWriteFailure = false;
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var screen = BootstrapRuntime(out var state);
        var input = RuntimeCanvas.GetComponent<CounterInput>();
        watch.Stop();
        Debug.Log($"[AppBootstrap] 就绪：{watch.ElapsedMilliseconds} ms（表 → 状态 → 界面）");

        // 自测：命令行传 -selftest → 把这条买卖链跑一遍并打印 PASS/FAIL（无窗口也能跑）
        if (isSelfTest)
        {
            var fails = SelfTest(screen, state);
            var testRoot = SaveSystem.SaveRootOverride;
            SaveSystem.SaveRootOverride = null;
            SaveSystem.SimulateWriteFailure = false;
            try { if (!string.IsNullOrEmpty(testRoot) && Directory.Exists(testRoot)) Directory.Delete(testRoot, true); }
            catch { }
            yield return null;
#if !UNITY_EDITOR
            Application.Quit(fails > 0 ? 1 : 0);
            yield return new WaitForSeconds(2f);
            System.Diagnostics.Process.GetCurrentProcess().Kill();
#endif
            yield break;
        }
        // 截图用：-stageUi 摆出深色详情卡 ＋ 深色右键菜单；-stageDrag 摆出"拖附魔石＋目标绿边"
        // SY-19 夜间行动五窗口截图（-stageNight / -stageNightSquad / -stageNightExplore / -stageNightResult / -stageNightBag）
        if (System.Array.IndexOf(args, "-stageNight") >= 0 || System.Array.IndexOf(args, "-stageNightSquad") >= 0
            || System.Array.IndexOf(args, "-stageNightExplore") >= 0 || System.Array.IndexOf(args, "-stageNightResult") >= 0
            || System.Array.IndexOf(args, "-stageNightBag") >= 0 || System.Array.IndexOf(args, "-stageNightEntry") >= 0
            || System.Array.IndexOf(args, "-stageNightExploreTall") >= 0
            || System.Array.IndexOf(args, "-stageNightStrategy") >= 0 || System.Array.IndexOf(args, "-stageNightResolved") >= 0)
        {
            input.enabled = false;
            screen.EnterGameForTest();
            var tallBag = System.Array.IndexOf(args, "-stageNightExploreTall") >= 0;
            if (tallBag)
            {
                // 满编队伍（9×8 背包）：验底部小队背包固定 26px＋滚轮滚动
                state.Day = 15;
                foreach (var eid in new[] { 70019, 70020, 70021, 70022 })
                {
                    state.HiredExplorers.Add(new HiredExplorer { ExplorerId = eid, ExpireDay = state.Day + 7 });
                    state.SquadExplorerIds.Add(eid);
                }
                state.ExpeditionCount = 18;
                state.Place(Zone.SquadBag, 0, 0, 30001);      // 第 1 行：验顶部可视
                state.Place(Zone.SquadBag, 0, 7, 30009);      // 最后一行：验滚到底部才可见（1×1 附魔石）
            }
            else
            {
                // 造一支有 1 名佣兵的小队（已解锁 2 个地点 → 2 个佣兵空位，留 1 空位可雇佣）
                state.ExpeditionCount = 4;
                state.HiredExplorers.Add(new HiredExplorer { ExplorerId = 70011, ExpireDay = state.Day + 7 });
                state.SquadExplorerIds.Add(70011);
                state.HireWindowIds.Add(70012);
                state.HireWindowIds.Add(70013);
                state.HireWindowIds.Add(70014);
            }
            ExpeditionEngine.EnterNightAction(state);
            if (System.Array.IndexOf(args, "-stageNightEntry") >= 0)
            {
                // 验“关门后只出现入口按钮、不强制进夜间窗口”
                screen.EnterGameForTest();
                yield return null;
            }
            else
            {
            screen.NightOpenEntry();
            yield return null;
            }
            if (System.Array.IndexOf(args, "-stageNightSquad") >= 0)
            {
                screen.PressButton("night-squad");
                yield return null;
            }
            if (System.Array.IndexOf(args, "-stageNightExplore") >= 0 || System.Array.IndexOf(args, "-stageNightExploreTall") >= 0
                || System.Array.IndexOf(args, "-stageNightStrategy") >= 0
                || System.Array.IndexOf(args, "-stageNightResolved") >= 0 || System.Array.IndexOf(args, "-stageNightResult") >= 0)
            {
                screen.PressButton("night-main");           // 出发 → 探索窗停在策略阶段（未选策略、临时区为空）
                yield return null;
                if (System.Array.IndexOf(args, "-stageNightScroll") >= 0)
                {
                    screen.NightScrollAt(new Vector2(860f, 960f), -3f);
                    yield return null;
                }
                if (System.Array.IndexOf(args, "-stageNightResolved") >= 0 || System.Array.IndexOf(args, "-stageNightResult") >= 0)
                {
                    var runStage = state.Run;
                    if (runStage != null && runStage.PendingStrategy && runStage.CurrentEvent != null)
                    {
                        var strats = Tables.StrategiesForKind(runStage.CurrentEvent.Kind);
                        if (strats.Count > 0) screen.PressButton("explore-strategy-" + strats[0].Id);
                    }
                    yield return null;
                }
                if (System.Array.IndexOf(args, "-stageNightResult") >= 0)
                {
                    var movedOne = false;
                    for (var guard = 0; guard < 16 && !screen.NightResultOpenNow; guard++)
                    {
                        var runNow = state.Run;
                        if (runNow != null && runNow.PendingStrategy && runNow.CurrentEvent != null)
                        {
                            var strats = Tables.StrategiesForKind(runNow.CurrentEvent.Kind);
                            if (strats.Count > 0) screen.PressButton("explore-strategy-" + strats[0].Id);
                            yield return null;
                            if (!movedOne)
                            {
                                var firstTemp = state.Items.Find(i => i.Zone == Zone.ExpeditionTemp);
                                if (firstTemp != null)
                                {
                                    firstTemp.Zone = Zone.SquadBag; firstTemp.Col = 0; firstTemp.Row = 0; firstTemp.Parent = 0;
                                    movedOne = true;
                                }
                            }
                            continue;
                        }
                        if (screen.NightConfirmOpenNow) screen.PressButton("night-confirm-ok");
                        else screen.PressButton("explore-main");
                        yield return null;
                    }
                }
            }
            if (System.Array.IndexOf(args, "-stageNightBag") >= 0)
            {
                state.ExploredTonight = 1;        // 出发后才显示【小队背包】入口
                screen.Refresh();
                state.Place(Zone.SquadBag, 0, 0, 30024);
                state.Place(Zone.SquadBag, 2, 0, 30005);
                screen.PressButton("night-bag");
                yield return null;
            }
            yield return null;
        }
        // 截图用：-stageUi 摆出深色详情卡 ＋ 深色右键菜单；-stageDrag 摆出"拖附魔石＋目标绿边"
        if (System.Array.IndexOf(args, "-stageUi") >= 0 || System.Array.IndexOf(args, "-stageDrag") >= 0
            || System.Array.IndexOf(args, "-stageTip") >= 0 || System.Array.IndexOf(args, "-stageSelect") >= 0
            || System.Array.IndexOf(args, "-stageMarquee") >= 0 || System.Array.IndexOf(args, "-stageGroupDrag") >= 0
            || System.Array.IndexOf(args, "-stageBoxHover") >= 0)
        {
            input.enabled = false;          // 截图阶段：停掉输入层，画面才定得住（否则悬停逻辑会把详情卡收掉）
            var stoneI = state.Items.Find(i => i.Def != null && i.Def.Id == 30009);
            var swordI = state.Items.Find(i => i.Def != null && i.Def.Id == 30008);
            if (System.Array.IndexOf(args, "-stageUi") >= 0)
            {
                if (stoneI != null) screen.ShowTipAt(stoneI, screen.ItemScreenPoint(stoneI));
                if (swordI != null) screen.ShowItemMenu(swordI, screen.ItemScreenPoint(swordI));
            }
            // 只拍深色详情卡（菜单开着时按新口径会把它收掉，所以单开一个开关）
            if (System.Array.IndexOf(args, "-stageTip") >= 0 && stoneI != null)
                screen.ShowTipAt(stoneI, screen.ItemScreenPoint(stoneI));
            // 拍"单击选中附魔石 → 目标描绿边"（不拖动）
            if (System.Array.IndexOf(args, "-stageSelect") >= 0 && stoneI != null)
                screen.ClickItem(stoneI);
            // 拍"整组拖动：全员跟手 ＋ 原位半透明剪影"
            if (System.Array.IndexOf(args, "-stageGroupDrag") >= 0 && stoneI != null)
            {
                var swordG = state.Items.Find(x => x.Def != null && x.Def.Id == 30008);
                var armorG = state.Items.Find(x => x.Def != null && x.Def.Id == 30015);
                if (swordG != null && armorG != null)
                {
                    screen.SetSelected(new List<ItemInstance> { swordG, armorG });   // 只选这两件，截图干净
                    screen.BeginDrag(swordG);
                    screen.DragByCanvas(new Vector2(130f, -80f));      // 画布位移，截图才可复现
                }
            }
            // 拍"框选预览：框住一片，被框中的物品描黄色虚线"
            if (System.Array.IndexOf(args, "-stageMarquee") >= 0 && stoneI != null)
            {
                var a = screen.ItemScreenPoint(stoneI);
                screen.MarqueeShow(new Vector2(a.x - 30f, a.y - 30f), new Vector2(a.x + 330f, a.y + 150f), true);
            }
            if (System.Array.IndexOf(args, "-stageDrag") >= 0 && stoneI != null && swordI != null)
            {
                screen.BeginDrag(stoneI);
                screen.DragTo(screen.ItemScreenPoint(swordI));
            }
            // 拍"拖到容器上方：容器边缘绿框提示"
            if (System.Array.IndexOf(args, "-stageBoxHover") >= 0)
            {
                var bayS = state.Items.Find(x => x.Def != null && x.Def.Id == 30011);
                var looseS = state.Items.Find(x => x.Def != null && x.Def.Id == 30014 && x.Parent == 0);
                if (bayS != null && looseS != null)
                {
                    screen.BeginDrag(looseS);
                    screen.DragTo(screen.ItemScreenPoint(bayS));
                }
            }
            yield return null;
        }
        // 出"垃圾桶窗口"示意图用：-stageTrash 打开桶窗口，并往桶里放两件（02 篇《垃圾桶规则》）
        if (System.Array.IndexOf(args, "-stageTrash") >= 0)
        {
            input.enabled = false;
            screen.ToggleTrash();
            var put = 0;
            foreach (var it in state.Items)
            {
                if (put >= 2) break;
                if (it.Zone != Zone.Floor || it.Def == null || it.Equipped) continue;
                screen.Discard(it);                  // 空桶里随便落
                put++;
            }
            yield return null;
        }
        // 出 GM 面板示意图：-stageGm
        if (System.Array.IndexOf(args, "-stageGm") >= 0)
        {
            input.enabled = false;
            screen.ToggleGm();
            yield return null;
        }
        // 出"缴费日上门"示意图：-stageFee（跳到第 7 天、开业、走到商会干事上场）
        if (System.Array.IndexOf(args, "-stageFee") >= 0)
        {
            input.enabled = false;
            screen.JumpToDay(7);
            screen.ClickShop();
            for (var i = 0; i < 12; i++)
            {
                if (state.CurrentEvent != null && state.CurrentEvent.Id == 61008) break;
                if (screen.LeftCountNow <= 0) break;
                screen.ClickNext();
                if (state.CurrentEvent != null && state.CurrentEvent.Id == 61008) break;
                screen.ClickLeave();
            }
            yield return null;
        }
        // 出"拖到垃圾桶上描红框"示意图：-stageTrashDrag
        if (System.Array.IndexOf(args, "-stageTrashDrag") >= 0)
        {
            input.enabled = false;
            screen.ToggleTrash();
            var carry = state.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && !i.Equipped);
            if (carry != null)
            {
                screen.BeginDrag(carry);
                screen.DragTo(screen.TrashTitleScreen());     // 停在桶窗口上：红框
            }
            yield return null;
        }
        // 出"容器窗口"的示意图用：-stageBag 把两个容器窗口都打开（验多开与位置记忆）
        if (System.Array.IndexOf(args, "-stageBag") >= 0)
        {
            foreach (var it in state.Items)
                if (it.Def != null && (it.Def.Id == 30007 || it.Def.Id == 30011)) screen.OpenContainer(it);
            yield return null;
        }
        // 出"有货"的示意图用：-stageDemo 先把两件货摆上台面（这样截图里能看见面板清单）
        if (System.Array.IndexOf(args, "-stageDemo") >= 0)
        {
            screen.ClickShop();
            foreach (var it in state.Items)
                if (it.Zone == Zone.Floor && it.Def != null && (it.Def.Id == 30001 || it.Def.Id == 30002))
                    screen.QuickMove(it);
            yield return null;
        }

        // 出"面板两行（想要／不要）"的示意图用：-stageGuest 开学 → 请一位客人上场 → 摆一件他要的货
        if (System.Array.IndexOf(args, "-stageGuest") >= 0)
        {
            screen.ClickShop();
            screen.ClickNext();
            var wanted = state.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && state.IsWanted(i));
            if (wanted != null) screen.QuickMove(wanted);
            yield return null;
        }

        // 05 篇《界面 - 左墙的招牌位》：招牌位现在就是一块 4×2 的普通格子区，把两块 2×2 招牌并排挂上去
        if (System.Array.IndexOf(args, "-stageSignboard") >= 0)
        {
            var boards = state.Items.FindAll(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Kind == "signboard");
            boards.Sort((a, b) => a.Id.CompareTo(b.Id));
            if (boards.Count > 0) { screen.BeginDrag(boards[0]); screen.DropAt(screen.CellScreenPoint(Zone.Signboard, 0, 0)); }
            if (boards.Count > 1) { screen.BeginDrag(boards[1]); screen.DropAt(screen.CellScreenPoint(Zone.Signboard, 2, 0)); }
            yield return null;
        }

        // 出"招牌详情卡上的中文类型名"示意图用：-stageSignboardTip（挂上材料招牌并弹出它的详情卡）
        // 验收要求：详情卡上能看见中文类型名（不是列表里的色块）
        if (System.Array.IndexOf(args, "-stageSignboardTip") >= 0)
        {
            input.enabled = false;                                  // 停掉悬停逻辑，详情卡才定得住
            var s2 = screen.PlaceInMainInventory(30016);
            if (s2 != null) { screen.BeginDrag(s2); screen.DropAt(screen.CellScreenPoint(Zone.Signboard, 0, 0)); }
            yield return null;
            if (s2 != null) screen.ShowTipAt(s2, screen.CellScreenPoint(Zone.Signboard, 0, 0));
            yield return null;
        }

        // 详情卡：类型带 `item_kind.color`、标签带 `tag_color.color`，同时显示（本人 2026-12-12）
        if (System.Array.IndexOf(args, "-stageKindTip") >= 0)
        {
            input.enabled = false;
            var kt = state.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30013);   // 魔法水晶：treasure ＋ magic/relic
            if (kt != null) screen.ShowTipAt(kt, screen.ItemScreenPoint(kt));
            yield return null;
        }

        // 卖家被招牌招来时的到来台词：-stageSellerTalk（挂材料招牌 → 开业 → 让 61009 上场）
        if (System.Array.IndexOf(args, "-stageSellerTalk") >= 0)
        {
            var sb1 = state.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30016);
            if (sb1 != null) { screen.BeginDrag(sb1); screen.DropAt(screen.CellScreenPoint(Zone.Signboard, 0, 0)); }
            screen.ClickShop();
            state.Today.Insert(0, Tables.Events[61009]);
            state.TodayIndex = 0;
            screen.ClickNext();
            yield return null;
        }

        // 阈值 0 的买家（柜里摆武器/材料/药品就能来）：-stageBuyer0
        if (System.Array.IndexOf(args, "-stageBuyer0") >= 0)
        {
            state.Place(Zone.Display, 0, 0, 30008);      // 长剑（equip ＋ weapon 标签）
            state.Place(Zone.Display, 2, 0, 30004);      // 兽皮（material）
            state.Place(Zone.Display, 4, 2, 30001);      // 醒神药水（medicine）
            screen.Refresh();
            screen.ClickShop();
            state.Today.Insert(0, Tables.Events[61026]);  // 武器买家
            state.TodayIndex = 0;
            screen.ClickNext();
            yield return null;
        }

        // 场景化主界面截图（-stageShopScene）：进游戏 → 摆货 → 开业 → 第一位客人；
        // 加 -stagePanelClosed 收起交易面板（看得到完整的账本/背景）。图片核对用，不改玩法。
        if (System.Array.IndexOf(args, "-stageShopScene") >= 0)
        {
            input.enabled = false;
            screen.EnterGameForTest();
            screen.HideConsoleForTest();                  // 截图里别压住左下角
            state.Place(Zone.Display, 0, 0, 30008);      // 长剑
            state.Place(Zone.Display, 2, 0, 30004);      // 兽皮
            state.Place(Zone.Display, 4, 2, 30001);      // 醒神药水
            state.Place(Zone.Counter, 0, 0, 30008);      // 台面摆一件（交易面板自动展开）
            screen.Refresh();
            screen.ClickShop();
            state.Today.Insert(0, Tables.Events[61026]);  // 武器买家
            state.TodayIndex = 0;
            screen.ClickNext();
            yield return null;
            if (System.Array.IndexOf(args, "-stagePanelClosed") >= 0)
            {
                screen.PressButton("tp-close");
                yield return null;
            }
        }

        // 截图：① 从交易柜台拖招牌上墙（-stageCounterBoard）；② Shift＋单击把货送上展示柜（-stageShift）
        if (System.Array.IndexOf(args, "-stageCounterBoard") >= 0)
        {
            var bc = state.Place(Zone.Counter, 0, 0, 30016);
            screen.Refresh();
            screen.BeginDrag(bc);
            screen.DropAt(screen.CellScreenPoint(Zone.Signboard, 0, 0));
            yield return null;
        }
        if (System.Array.IndexOf(args, "-stageShiftIn") >= 0)
        {
            var sh = state.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30008);   // 长剑
            if (sh != null) screen.ShiftToDisplay(sh);
            yield return null;
        }
        if (System.Array.IndexOf(args, "-stageShiftOut") >= 0)
        {
            var sh2 = state.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30008);
            if (sh2 != null) { screen.ShiftToDisplay(sh2); screen.ShiftToDisplay(sh2); }   // 先进柜、再取出
            yield return null;
        }

        // 2026-12-15 魔法烹饪验收截图：选好菜的机械窗 / 处理在制 / 次日出品 / 配方书制作说明
        if (System.Array.IndexOf(args, "-stageCooking") >= 0 || System.Array.IndexOf(args, "-stageCookingDone") >= 0
            || System.Array.IndexOf(args, "-stageCookingProc") >= 0 || System.Array.IndexOf(args, "-stageRecipeBook") >= 0
            || System.Array.IndexOf(args, "-stageRecipePick") >= 0 || System.Array.IndexOf(args, "-stagePotTip") >= 0
            || System.Array.IndexOf(args, "-stageLiquidDialog") >= 0)
        {
            input.enabled = false;
            state.FillGmCookKit(out _, out _);
            screen.ResetMachineWindowPos();
            state.SetCraftLevel(CraftEngine.CookCraftId, 4);
            foreach (var r in Tables.Cooks) if (r.UnlockItemId > 0) state.ReadRecipes.Add(r.Id);
            if (System.Array.IndexOf(args, "-stageRecipeBook") >= 0)
            {
                var bk = state.Items.Find(i => i.Zone != Zone.Machine && i.Def != null && i.Def.Id == 30020);
                if (bk != null) { screen.UsePrimary(bk); screen.ShowRecipeDetailForStage(120101); }
            }
            else
            {
                var pot = PotOf(state);
                if (pot != null)
                {
                    screen.UsePrimary(pot);
                    if (System.Array.IndexOf(args, "-stageCookingProc") >= 0)
                    {
                        screen.MachineTestSelect(pot, 120101, out _);
                        AddLiq(state, pot, 30027, 2, out _);
                        PutIn(state, pot, 30101, "input", out _);
                        PutIn(state, pot, 30033, "input", out _);
                        PutIn(state, pot, 30038, "energy", out _);
                        screen.MachineTestExecute(pot);
                    }
                    else
                    {
                        screen.MachineTestSelect(pot, 120001, out _);
                        AddLiq(state, pot, 30027, 4, out _);
                        PutIn(state, pot, 30021, "input", out _);
                        PutIn(state, pot, 30025, "input", out _);
                        PutIn(state, pot, 30029, "input", out _);
                        PutIn(state, pot, 30039, "energy", out _);
                        if (System.Array.IndexOf(args, "-stageCookingDone") >= 0)
                        {
                            screen.MachineTestExecute(pot);
                        }
                    }
                    screen.Refresh();
                    if (System.Array.IndexOf(args, "-stageRecipePick") >= 0) screen.PressButton("m-recipe-open");
                    if (System.Array.IndexOf(args, "-stagePotTip") >= 0) screen.ShowTipAt(pot, screen.MachinePotScreenPoint);
                    if (System.Array.IndexOf(args, "-stageLiquidDialog") >= 0)
                    {
                        var liq = state.Items.Find(it => it.Zone != Zone.Machine && it.Def != null && it.Def.Id == 30027);
                        if (liq != null) screen.TryOpenLiquidDialog(liq);
                    }
                }
            }
            yield return null;
        }

        // 18 篇存档系统截图阶段（配合 -saveRoot 隔离演示存档）
        if (System.Array.IndexOf(args, "-stageSaveDemo") >= 0 || System.Array.IndexOf(args, "-stageSlots") >= 0
            || System.Array.IndexOf(args, "-stageMenu") >= 0 || System.Array.IndexOf(args, "-stageSlotsSave") >= 0
            || System.Array.IndexOf(args, "-stageConfirm") >= 0 || System.Array.IndexOf(args, "-stageSettle") >= 0
            || System.Array.IndexOf(args, "-stageTitleEmpty") >= 0)
        {
            input.enabled = false;
            if (System.Array.IndexOf(args, "-stageTitleEmpty") >= 0)
            {
                screen.ReturnToTitle();
                screen.ClearSaveSlotsForTest();
            }
            else
            {
                screen.SeedSaveDemoForStage();
                screen.ReturnToTitle();
                if (System.Array.IndexOf(args, "-stageSlots") >= 0)
                    screen.PressButton("title-load");
                else if (System.Array.IndexOf(args, "-stageMenu") >= 0)
                {
                    screen.PressButton("title-continue");
                    screen.PressButton("hud-menu");
                }
                else if (System.Array.IndexOf(args, "-stageSlotsSave") >= 0)
                {
                    screen.PressButton("title-continue");
                    screen.PressButton("hud-menu");
                    screen.PressButton("menu-save");
                }
                else if (System.Array.IndexOf(args, "-stageConfirm") >= 0)
                {
                    screen.PressButton("title-new");
                    screen.PressButton("slot-row-1");
                }
                else if (System.Array.IndexOf(args, "-stageSettle") >= 0)
                {
                    screen.PressButton("title-continue");
                    screen.EndRunForTest();
                    screen.PressButton("settle-load");
                }
            }
            yield return null;
        }

        var idx = System.Array.IndexOf(args, "-screenshot");
        if (idx >= 0 && idx + 1 < args.Length)
        {
            var path = args[idx + 1];
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[AppBootstrap] 截图 → " + path);
            yield return new WaitForSeconds(1.5f);
            if (System.Array.IndexOf(args, "-quitAfterShot") >= 0)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit(0);
                // 兜底：绝不把进程留在后台（曾经留过一次，打扰到本人）
                yield return new WaitForSeconds(2f);
                System.Diagnostics.Process.GetCurrentProcess().Kill();
#endif
            }
        }
    }

    /// <summary>
    /// 命令行自测：把"开业 → 买入 → 结算 → 卖出 → 结算 → 不可交易 → 面板开关 → 赶走 → 结束营业"
    /// 整条链跑一遍，打 PASS/FAIL。**无窗口也能跑**（-batchmode），所以我不用打扰本人就能验证。
    /// </summary>
    static int SelfTest(CounterScreen scr, DemoState st)
    {
        int pass = 0, fail = 0;
        scr.ToggleDebounce = 0f;        // 自测里连续调用要都能生效（真实游戏里靠它把双击吃成一次）
        scr.EnterGameForTest();         // 18 篇后启动停在标题画面：旧断言仍在柜台主界面上跑
        void Check(bool ok, string what)
        {
            if (ok) { pass++; Debug.Log("[自测] PASS " + what); }
            else { fail++; Debug.LogError("[自测] FAIL " + what); }
        }

        // ⓪ 类型名读数据：`item_kind`（字典）→ `item.kind_cn`（导出列）→ 界面（本人 2026-12-12 定）
        var missKind = new List<string>();
        foreach (var it in Tables.Items.Values)
            if (it == null || !Tables.ItemKinds.ContainsKey(it.Kind ?? "")) missKind.Add((it != null ? it.Id.ToString() : "?") + ":" + (it != null ? it.Kind : ""));
        Check(missKind.Count == 0,
              "表：`item_kind` 覆盖了 `item` 里出现的每个 kind（缺：" + (missKind.Count == 0 ? "无" : string.Join(",", missKind)) + "）");
        var badCn = new List<string>();
        foreach (var it in Tables.Items.Values)
        {
            var want = Tables.ItemKinds.TryGetValue(it.Kind ?? "", out var krow) ? krow.Cn : "";
            if (it.KindCn != want) badCn.Add(it.Id + "（" + it.Kind + "：" + it.KindCn + " ≠ " + want + "）");
        }
        Check(badCn.Count == 0,
              "表：每个 `item.kind_cn` 与它在 `item_kind.cn` 的字一致（导出侧按 kind 解析；不一致："
              + (badCn.Count == 0 ? "无" : string.Join("；", badCn)) + "）");
        var matKind = Tables.ItemKinds.TryGetValue("material", out var matRow) ? matRow.Cn : "";
        var signKind = Tables.ItemKinds.TryGetValue("signboard", out var signRow) ? signRow.Cn : "";
        var matItem = st.Items.Find(i => i.Def != null && i.Def.Id == 30009);      // 附魔石 = material
        var signItem = Tables.Item(30016);                                         // 收购招牌·材料
        Check(!string.IsNullOrEmpty(matKind) && !string.IsNullOrEmpty(signKind),
              "表：`item_kind` 有 material／signboard 的中文名（现在＝" + matKind + "／" + signKind + "）");
        Check(matItem != null && CounterScreen.KindName(matItem.Def) == matKind,
              "界面：物品的类型名取数据（附魔石 → `item.kind_cn` ＝ " + matKind + "，代码里没有第二份名字表）");
        Check(matItem != null && scr.TipText(matItem).Contains("类型")
              && scr.TipText(matItem).Contains(matKind) && scr.TipText(matItem).Contains("<color="),
              "界面：物品详情卡正文里能看见「类型 " + matKind + "」且带 `item_kind.color`（现在＝"
              + (matItem == null ? "缺" : scr.TipText(matItem).Replace("\n", " ／ ")) + "）");
        Check(scr.SignboardLine(signItem).Contains(matKind) && !scr.SignboardLine(signItem).Contains("kind="),
              "界面：招牌详情卡的「收购 …」那行用 `item_kind.cn` 且**不带 `kind=` 字段名**（现在＝"
              + scr.SignboardLine(signItem) + "）");
        // 详情卡去重：类型只留「类型 〈中文〉」一行；标签走 tag_color.cn；正文不留英文原始值（本人 2026-12-12）
        Check(ItemRules.TagsOf(signItem) == "",
              "详情卡：招牌卡不再重复原始 [signboard]（类型只留「类型 " + signKind + "」一行，现在标签＝"
              + (ItemRules.TagsOf(signItem) == "" ? "空" : ItemRules.TagsOf(signItem)) + "）");
        Check(matItem != null && ItemRules.TagsOf(matItem.Def) == "[魔法]",
              "详情卡：标签读 `tag_color.cn`（附魔石 → " + (matItem != null ? ItemRules.TagsOf(matItem.Def) : "?") + "）");
        Check(matItem != null && !scr.TipText(matItem).Contains("weapon") && !scr.TipText(matItem).Contains("magic")
              && !scr.TipText(matItem).Contains("material"),
              "详情卡：正文里没有英文原始值（weapon／magic／material 都不出现）");

        // ① 开业／结束营业两道闸门
        Check(scr.ModeNow == CounterScreen.Mode.Closed, "开门前：面板「未开业」");        Check(scr.LeftTextNow == "", "开门前：当前客人**不显示**（事件还没开抽，本人 2026-12-09）");
        Check(!scr.PortraitVisible, "开业前：客人不在场（立绘不显示）");
        Check(scr.NpcShelfCount == 0, "开业前：NPC 物品柜台是空的");
        scr.ClickShop();
        Check(scr.ModeNow == CounterScreen.Mode.None, "开业后：台面空 →「无可交易」");
        // 状态卡**实时**（本人 2026-12-10 指出原来写死"星期三 · 12月3日"）：第 1 天＝周一，距交租 6 天
        Check(scr.CardDayNow.Contains("第 1 天") && scr.CardDayNow.Contains("周一"),
              $"状态卡：第 N 天 ＋ 星期几 ＋ 日期 都是实时的（现在＝{scr.CardDayNow}）");
        Check(scr.CardRentNow.Contains("距缴费") && scr.CardRentNow.Contains("6 天"),
              $"状态卡：距缴费按 `global.fee_period_days` 算（现在＝{scr.CardRentNow}）——房租已改名商会管理费（本人 2026-12-11）");
        Check(scr.LeftTextNow.Contains("5"), "开业那一刻：当前客人才有数（现在＝**5 位**：4 位客人 ＋ 首日提醒的商会干事）");
        Check(st.Today.Count == 5 && st.Today[0].Id == 61001 && st.Today[st.Today.Count - 1].Id == 61007,
              "开业抽取：**第 1 天 5 件** ＝ 等级 1 的 3 位散客 ＋ 米拉（`fixed_days=1`）＋ **首日提醒的商会干事（`source=calendar`，排最后）**——没有首日特判");
        Check(!scr.PortraitVisible, "开业只开门：客人还没来（要手动点【下一位】）");
        Check(scr.LeaveButtonText == "下一位", $"合并按钮：台前没人时它的字是【下一位】（现在＝{scr.LeaveButtonText}）——本人 12-10 报的 bug");
        Check(scr.LeftCountNow == 5, "开业后客人还没来：当前客人**仍是 5**（都还没结束交易）");
        Check(scr.NpcShelfCount == 0, "客人没来时：NPC 柜台仍然空着");
        scr.ClickNext();
        while (scr.DialogueActiveNow && !scr.DialogueWaitingChoice) scr.ClickTalkArea();
        Check(scr.PortraitVisible, "点【下一位】：客人上场，立绘出现");
        Check(scr.LeaveButtonText == "赶走", $"合并按钮：客人上场后同一个按钮变成【赶走】（现在＝{scr.LeaveButtonText}）");
        Check(!scr.PortraitPlaceholderVisible, "有正式立绘时**剪影占位不显示**（不与米拉同框）——本人 2026-12-10 修的 bug");
        // ★ 立绘显示配置（2026-12-27）：全局放大/偏移/裁切 ＋ 按立绘名覆盖
        Check(UiSkin.ThemeFloat("portrait_zoom", 0f) >= 1f && UiSkin.ThemePx("portrait_clip_y", 0) > 0,
              "立绘显示：ui_theme 全局 portrait_zoom / portrait_clip_y 已配置");
        Check(Tables.ArtLayout("durin") != null && Tables.ArtLayout("durin").OffsetY < 0
              && Tables.ArtLayout("mira") != null && Tables.ArtLayout("mira").Zoom < 1f,
              "立绘显示：npc_art_layout 按立绘名覆盖（durin 上移 / mira 缩小）");
        Check(Tables.ArtLayouts.Count >= 63,
              $"立绘显示：npc_art_layout 覆盖全部立绘（现在 {Tables.ArtLayouts.Count} 张）");
        Check(Mathf.Abs(scr.PortraitZoomNow - UiSkin.ThemeFloat("portrait_zoom", 1f) * Tables.ArtLayout("mira").Zoom) < 0.001f,
              $"立绘显示：场上 mira 按全局 zoom × 覆盖倍率显示（现在 {scr.PortraitZoomNow:0.00}）");

        // ★ 一个角色多形象（本人 2026-12-10）：**形象由事件决定**（`event.npc_art`），**留空＝`npc.art` 默认**
        var luneRow = Tables.Npc(21004);
        Check(luneRow != null && luneRow.Art == "lune"
              && luneRow.ArtVariants != null && luneRow.ArtVariants.Contains("lune_bag_dark"),
              "表：露恩声明两态 —— npc.art = lune（默认）＋ art_variants = [lune_bag_dark]");
        Check(UiSkin.PortraitArtName(luneRow, null) == "lune",
              "形象解析：`event.npc_art` **留空 → 用 npc.art 默认**（本人：大部分都不用配）");
        Check(UiSkin.PortraitArtName(luneRow, "lune_bag_dark") == "lune_bag_dark",
              "形象解析：`event.npc_art` 有值 → **用事件指定的形象**");
        Check(UiSkin.NpcPortrait(luneRow, "lune_bag_dark") != null,
              "资源：变体立绘 `Art/Npc_Draw/lune_bag_dark` 真能加载（端到端：表 → 解析 → Resources.Load）");
        Check(UiSkin.NpcPortrait(Tables.Npc(21003), null) != null,
              "资源：小刃的立绘 `Art/Npc_Draw/scamp` 也能加载（2026-12-10 修 .meta 后复验）");
        // ★ 新角色入库必须钉一条端到端断言（表 → 解析 → Resources.Load），否则"图在游戏里不显示"只能靠人眼发现
        Check(Tables.Npc(21002) != null && Tables.Npc(21002).Art == "beggar"
              && UiSkin.NpcPortrait(Tables.Npc(21002), null) != null,
              "资源：乞丐老人的立绘 `Art/Npc_Draw/beggar` 也能加载（2026-12-12 入库）——`-selftest` 钉住");
        Check(Tables.Events.ContainsKey(61005) && string.IsNullOrEmpty(Tables.Events[61005].NpcArt),
              "表：61005 的 `npc_art` 留空（＝默认）——符合「大部分都不用配」");
        Check(st.CurrentEvent != null && st.CurrentNpc != null
              && UiSkin.PortraitArtName(st.CurrentNpc, st.CurrentEvent.NpcArt) == "mira",
              "场上这位（61001 米拉 · npc_art 空）解析到**默认形象** mira");
        Check(scr.LeftCountNow == 5, "点【下一位】后：当前客人 = 5（人在场上，也算在里面）");
        Check(scr.NpcShelfCount == 4, "客人上场：他的货摆上了 NPC 物品柜台（4 件）");
        Check(st.CurrentEvent != null && st.CurrentEvent.Id == 61001, "上场（03 篇《演出顺序规则》）：**由事件的 `npc_id` 带出演员**，台上是抽到的那件事");
        Check(st.Budget == 400, $"预算读事件（`event.budget` 400，现在 {st.Budget}）——**不在人身上**");
        scr.ClickShop();
        Check(scr.ModeNow != CounterScreen.Mode.Closed, "还有客人没接待完：点【结束营业】**不生效**（按钮置灰、不响应点击，本人 2026-12-09）");

        // ② Alt＋左键上架（买入优先）
        var npcItem = st.Items.Find(i => i.Zone == Zone.Npc);
        scr.QuickMove(npcItem);
        Check(npcItem.Zone == Zone.Counter, "Alt＋左键：客人的货上了台面");
        Check(scr.ModeNow == CounterScreen.Mode.Buy, "买入优先：面板进买入态");
        var buyTotal = scr.TotalNow;
        Check(buyTotal == 49, $"买入态：1 件可结算，总计 {buyTotal} μ（= price_buy 70 × 品质 0.7，**②商店加价不参与买入**）");
        Check(scr.ListText.Contains("旧匕首"), "面板清单：列出了这件货的名称");
        Check(!scr.ListText.Contains("商店默认加价"), "面板清单：买入态**不列**「商店默认加价」（方向不对不写）");

        // ③ 结算（买入）：钱少了、货自动落店铺主物品栏
        var cash0 = st.Cash;
        scr.ClickPrimary();
        Check(npcItem.Zone == Zone.Floor, "结算：买入的货自动落店铺主物品栏");
        Check(st.Cash == cash0 - buyTotal, $"结算：钱 {cash0} → {st.Cash}（扣 {buyTotal}）");
        Check(st.Budget == 400 + buyTotal, $"**预算是动态的**（03 篇）：玩家买走他的货 → 他的预算按成交额**增加**（400 → {st.Budget}）");
        while (scr.DialogueActiveNow && !scr.DialogueWaitingChoice) scr.ClickTalkArea();

        // ④ 卖出：自己的药水（客人要「药品」）上台面 → 切卖出态 → 结算
        var potion = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30001);
        if (potion == null) potion = st.PlaceFree(Zone.Floor, 30001);   // 初始清单里目前没有醒神药水，测试自备一件
        scr.QuickMove(potion);
        Check(potion.Zone == Zone.Counter, "Alt＋左键：自己的货上了台面");
        Check(scr.ModeNow == CounterScreen.Mode.Sell, "台面没有客人的货 → 自动切卖出态");
        var sellTotal = scr.TotalNow;
        var budget0 = st.Budget;
        var cash1 = st.Cash;
        Check(sellTotal == 207, $"卖出态：总计 {sellTotal} μ（= 180 × 品质 1.0 × 商店加价 1.15）");
        Check(scr.ListText.Contains("市场与商人"), "面板清单：卖出态有来源条「市场与商人」");
        Check(scr.ListText.Contains("基础价格 180 μ"), "面板清单：列出「基础价格 180 μ」");
        Check(scr.ListText.Contains("商店默认加价"), "面板清单：列出「商店默认加价 (+15%)」");
        scr.ClickPrimary();
        Check(st.Cash == cash1 + sellTotal, $"结算：钱 {cash1} → {st.Cash}（收 {sellTotal}）");
        Check(st.Budget == budget0 - Mathf.Min(budget0, sellTotal), $"结算：客人预算 {budget0} → {st.Budget}");
        while (scr.DialogueActiveNow && !scr.DialogueWaitingChoice) scr.ClickTalkArea();

        // ⑤ 客人不要的货：能摆台面、不进结算、结算后仍留在台面
        var hide = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("兽皮"));
        scr.QuickMove(hide);
        Check(hide.Zone == Zone.Counter, "客人不要的货也能摆在台面上");
        Check(scr.ModeNow == CounterScreen.Mode.Blocked, "只剩不要的货 →「有货但不可交易」");
        var cash2 = st.Cash;
        scr.ClickPrimary();
        Check(hide.Zone == Zone.Counter && st.Cash == cash2, "不可交易：不结算、货留在台面、钱不变");

        // ⑥ 拖动：模拟"长按拿起 → 拖到交易柜台 → 放手"
        var hide2 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("银锭"));
        if (hide2 != null)
        {
            scr.BeginDrag(hide2);
            Check(scr.Dragging == hide2, "长按拿起：进入拖动状态");
            scr.DragTo(scr.ZoneCenterScreen(Zone.Counter));
            scr.DropAt(scr.ZoneCenterScreen(Zone.Counter));
            Check(hide2.Zone == Zone.Counter, "拖到交易柜台放手：落格成功");
            // ⑮ **NPC 的货上过台面又放回去**：不能被当成"他刚买走的"（本人 2026-12-10 报的 bug）
        var npcBack = st.Items.Find(i => i.Zone == Zone.Npc && i.Tag != "买走");
        if (npcBack != null)
        {
            scr.QuickMove(npcBack);
            Check(npcBack.Zone == Zone.Counter, "NPC 的货能上台面");
            scr.QuickMove(npcBack);
            Check(npcBack.Zone == Zone.Npc, "放回去：货回到他的柜台");
            Check(npcBack.Tag != "买走", "**放回去不叫「他刚买走的」**（Tag 不是「买走」）——本人 2026-12-10 修的 bug");
            scr.QuickMove(npcBack);
            Check(npcBack.Zone == Zone.Counter, "放回去之后**还能再上台面**（没有被挡）");
            scr.QuickMove(npcBack);
        }
        else Check(false, "找不到「没被买走」的 NPC 货（这条断言要先有客人上台）");

        // 拖到一个不接它的地方（他刚买走的货不能再上台面）→ 应保持原位
            var npcSold = st.Items.Find(i => i.Zone == Zone.Npc && i.Tag == "买走");
            if (npcSold != null)
            {
                scr.BeginDrag(npcSold);
                scr.DropAt(scr.ZoneCenterScreen(Zone.Counter));
                Check(npcSold.Zone == Zone.Npc, "拖到不允许的区：弹回原处");
            }
            else Check(true, "（本次没有\"买走\"的货，跳过弹回检查）");
        }
        else Check(false, "找不到可拖的货（银锭）");

        // ⑦ 框选多选 + 整组拖动（照原型：选中 2 件 → 整组落下 2 件）
        if (hide2 != null) { scr.BeginDrag(hide2); scr.DropAt(scr.ZoneCenterScreen(Zone.Floor)); }   // 银锭先回物品栏
        var p1 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30001);
        var p2 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30002);
        if (p1 == null) p1 = st.PlaceFree(Zone.Floor, 30001);   // 初始清单当前不含醒神药水，测试自备
        Check(p1 != null && p2 != null, "主物品栏里有两件可以框选的货（药水＋匕首）");
        if (p1 == null || p2 == null) { Debug.Log("[自测] 结果：PASS " + pass + " · FAIL " + fail); return fail; }
        var rectA = scr.ItemScreenPoint(p1);
        var rectB = scr.ItemScreenPoint(p2);
        var picked = scr.SelectInRect(new Vector2(rectA.x - 6, rectA.y - 6), new Vector2(rectB.x + 6, rectB.y + 6));
        Check(picked >= 2, $"框选：选中 {picked} 件（≥2）");
        scr.SetSelected(new List<ItemInstance> { p1, p2 });     // 2026-12-15：附近新增了烹饪演示套件；本段只验这两件的整组拖动
        // 整组拖到交易柜台
        scr.BeginDrag(p1);
        Check(scr.DragOffsets == 2, $"整组拖动：带着 {scr.DragOffsets} 件的相对位置");
        scr.DropAt(scr.ZoneCenterScreen(Zone.Counter));
        Check(p1.Zone == Zone.Counter && p2.Zone == Zone.Counter, "整组拖动：两件一起落到台面");
        // 整组拿回：**拖完会退出选中**（本人 2026-12-07），所以先重新框选同一组
        var ga = scr.ItemScreenPoint(p1);
        var gb = scr.ItemScreenPoint(p2);
        scr.SelectInRect(new Vector2(ga.x - 8, ga.y - 8), new Vector2(gb.x + 8, gb.y + 8));
        scr.BeginDrag(p1); scr.DropAt(scr.CellScreenPoint(Zone.Floor, 18, 8));   // 落到**确定是空**的格子
        Check(p1.Zone == Zone.Floor && p2.Zone == Zone.Floor, "整组拖动：两件一起拿回主物品栏");

        // ⑧ 容器窗口（02 篇）：单击＝打开（双击也打开）、关掉走 ✕／Esc；**可多开、可拖动、位置记忆**
        var bag = st.Items.Find(i => i.Def != null && i.Def.Id == 30007);
        Check(bag != null, "主物品栏里有容器物品（旅行背包）");
        Check(scr.OpenContainer(bag) && scr.BagOpen, "单击容器：打开内网格");
        Check(scr.BagCells == 30, $"内网格格数 = {scr.BagCells}（按这件容器自己的 5×6）");
        // 弹窗也算格子区：格径与场景一致（26 px／gap 2），窗口尺寸按内容算（本人 2026-12-12）
        Check(Mathf.Approximately(CounterScreen.BagCell, 26f) && Mathf.Approximately(CounterScreen.BagGap, 2f),
              $"弹窗格径：容器窗口内网格也是 {CounterScreen.BagCell} px／间距 {CounterScreen.BagGap}（全场景格径唯一）");
        var bmRow = Tables.Layout.ContainsKey("bag_modal") ? Tables.Layout["bag_modal"] : null;
        var twRow = Tables.Layout.ContainsKey("trash_win") ? Tables.Layout["trash_win"] : null;
        Check(bmRow != null && twRow != null
              && bmRow.W == 4 * 26 + 3 * 2 + 24 && bmRow.H == 42 + (4 * 26 + 3 * 2) + 12
              && twRow.W == 8 * 26 + 7 * 2 + 24 && twRow.H == 42 + (8 * 26 + 7 * 2) + 12,
              "弹窗尺寸按新格径重算：`bag_modal` 4×4 → 134×164、`trash_win` 8×8 → 246×276（现在 " +
              (bmRow == null ? "缺行" : bmRow.W + "×" + bmRow.H) + " / " +
              (twRow == null ? "缺行" : twRow.W + "×" + twRow.H) + "）");
        var into = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("银锭"));
        scr.BeginDrag(into);
        scr.DropAt(scr.BoxCenterScreen(bag));
        Check(into.Zone == Zone.Bag && into.Parent == bag.Id, $"物品装进背包：Zone={into.Zone} · Parent={into.Parent}（记着在哪件容器里）");
        scr.BeginDrag(into);
        scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
        Check(into.Zone == Zone.Floor && into.Parent == 0, "物品拿出来：Parent 清 0");

        // 多开：同时开第二个容器（储藏区 8×8）
        var bay = st.Items.Find(i => i.Def != null && i.Def.Id == 30011);
        if (bay != null)
        {
            Check(scr.OpenContainer(bay) && scr.WindowCount == 2, $"多开：同时开着 {scr.WindowCount} 个容器窗口");
            Check(scr.BagCells == 64, $"新窗口按它自己的 inner_grid：{scr.BagCells} 格（8×8）");
            Check(scr.IsWindowOpen(bag) && scr.IsWindowOpen(bay), "两个窗口都还在（不是替换）");
            // 多窗口层级（2026-12-19 本人反馈）：后打开的在上；点被遮挡窗口露出来的部分 → 该窗口置顶
            Check(scr.FocusContainer == bay, "多窗口层级：后打开的窗口在最上面");
            Check(scr.RaiseWindowAt(scr.WindowTitleScreen(bag)) && scr.FocusContainer == bag,
                  "点被遮挡窗口露出来的标题栏 → 该窗口置顶");
            Check(scr.RaiseWindowAt(scr.BoxCellScreen(bay, 7, 7)) && scr.FocusContainer == bay,
                  "再点另一个窗口露出来的格子 → 它又置顶（后点谁谁在上）");
            // 各装各的：往储藏区放一件
            var gem2 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30006);
            if (gem2 != null)
            {
                scr.BeginDrag(gem2);
                scr.DropAt(scr.BoxCenterScreen(bay));
                Check(gem2.Zone == Zone.Bag && gem2.Parent == bay.Id, $"放进储藏区：Parent={gem2.Parent}（≠ 背包 {bag.Id}）");
                Check(scr.CountIn(bay) == 1 && scr.CountIn(bag) == 0, $"两件容器各自记数：储藏区 {scr.CountIn(bay)} · 背包 {scr.CountIn(bag)}");
                scr.BeginDrag(gem2);
                scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
            }
            // 拖动窗口 + 位置记忆
            var winP0 = scr.WinPosOf(bag);
            var titlePt = scr.WindowTitleCanvasPoint(bag);
            Check(scr.StartWindowDragAtCanvas(titlePt), "按住标题栏：进入拖窗口");
            scr.DragWindowBy(new Vector2(60f, 40f));
            scr.EndWindowDrag();
            var winP1 = scr.WinPosOf(bag);
            Check(winP1 != winP0, $"拖动窗口：位置变了（{winP0} → {winP1}）");
            scr.CloseContainer(bag);                                        // ✕ 关背包那个窗口
            Check(!scr.IsWindowOpen(bag) && scr.WindowCount == 1, "关掉其中一个窗口，另一个还在");
            scr.OpenContainer(bag);
            Check(scr.WinPosOf(bag) == winP1, $"位置记忆：重开回到上次位置（{scr.WinPosOf(bag)}）");
            // 回归（2026-12-19 本人反馈）：拖一下容器窗口直接飞出屏幕、再也找不回来
            // 真实输入每帧传的是"当前光标－按下点"（累计位移）：必须按起点＋位移重算，不能每帧往上叠
            var winP2 = scr.WinPosOf(bag);
            Check(scr.StartWindowDragAtCanvas(scr.WindowTitleCanvasPoint(bag)), "拖窗回归：再按住标题栏");
            scr.DragWindowBy(new Vector2(30f, 20f));
            scr.DragWindowBy(new Vector2(60f, 40f));
            var winCum = scr.WinPosOf(bag);
            Check(Mathf.Abs(winCum.x - (winP2.x + 60f)) < 0.5f && Mathf.Abs(winCum.y - (winP2.y + 40f)) < 0.5f,
                  $"拖窗跟手：累计位移不重复叠加（{winP2} → {winCum}，应到 {winP2 + new Vector2(60f, 40f)}）");
            scr.DragWindowBy(new Vector2(99999f, 99999f));
            var winFly = scr.WinPosOf(bag);
            var winStage = UiSkin.Stage;
            Check(winFly.x >= 0f && winFly.y >= 0f && winFly.x <= winStage.x && winFly.y <= winStage.y
                  && scr.StartWindowDragAtCanvas(scr.WindowTitleCanvasPoint(bag)),
                  $"拖窗不出屏：拖到天边也停在舞台内、标题栏还能抓回来（{winFly}）");
            scr.DragWindowBy(winP2 - winFly);                    // 还原，别影响后面用例的点击落点
            scr.EndWindowDrag();
            Check((scr.WinPosOf(bag) - winP2).magnitude < 0.5f, "拖窗回归：窗口可拖回原位");
            scr.CloseAllContainer();
            Check(!scr.BagOpen, "全部关掉：容器窗口都收了");
        }

        // ⑧b1 场景化区域表 + 携带区（02 篇第五版）
        Check(Tables.SceneOf("floor") == Tables.SceneShop && Tables.SceneOf("trash") == Tables.SceneShop,
              "区域表带 scene 列：店铺场景声明了自己的区域");
        Check(Tables.LayoutOf(Tables.SceneTrip).Count == 0,
              "外出场景还没声明区域（它的区域由外出篇往 ui_layout 里加行）");
        if (bag != null)
        {
            scr.ToggleEquip(bag);                                          // 装备背包
            Check(scr.EquippedCount == 1 && ItemRules.EquippedContainer(st) == bag, "装备背包：占用装备位");
            Check(ItemRules.CarryArea(st, out var cc, out var rr) && cc == 5 && rr == 6,
                  $"装备后有了携带区 = 它的内网格 {cc}×{rr}（外出场景里那片格子）");
            var carry = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30005);
            Check(carry != null && !ItemRules.CanBringBack(st, carry), "没放进装备中的容器：带不回来");
            if (carry != null && scr.OpenContainer(bag))
            {
                scr.BeginDrag(carry);
                scr.DropAt(scr.BoxCenterScreen(bag));
                Check(carry.Zone == Zone.Bag && carry.Parent == bag.Id && ItemRules.CanBringBack(st, carry),
                      "放进装备中的容器：**这是带回来的唯一途径**");
                Check(ItemRules.CarryList(st).Contains(carry), "携带清单里有它");
                scr.BeginDrag(carry);
                scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
                scr.CloseAllContainer();
            }
            var pouch = st.Items.Find(i => i.Def != null && i.Def.Id == 30010);
            if (pouch != null)
            {
                scr.ToggleEquip(pouch);
                Check(scr.EquippedCount == 1 && ItemRules.EquippedContainer(st) == pouch, "装备位＝1：装魔法口袋时背包自动卸下");
                scr.ToggleEquip(pouch);
            }
            if (bag.Equipped) scr.ToggleEquip(bag);                        // 确保卸下（中间装过魔法口袋，会把背包挤下来）
            Check(!bag.Equipped && !ItemRules.CarryArea(st, out _, out _) && ItemRules.EquippedContainer(st) == null,
                  "卸下装备：携带区没了（没带容器就出门 → 带不回来）");
            scr.ClearSource();                                             // 装备态是"长期选中"，测完显式清掉
        }

        // ⑧d 02 篇第八版：深色菜单/详情卡 · 菜单开着不弹详情 · 容器开关式 · 拖附魔石给目标描绿边
        if (bag != null)
        {
            scr.CloseAllContainer();
            Check(scr.OpenContainer(bag) && scr.IsWindowOpen(bag), "（前置）背包窗口开着");
            Check(!scr.ToggleContainer(bag) && !scr.IsWindowOpen(bag), "再单击同一件容器＝关掉（开关式）");
            // **用户的真实路径**：ClickItem 一次开、再一次关
            scr.CloseAllContainer();
            scr.ClickItem(bag);
            Check(scr.IsWindowOpen(bag), "单击容器＝打开（真实点击路径）");
            scr.ClickItem(bag);
            Check(!scr.IsWindowOpen(bag), "再单击同一件容器＝关掉（真实点击路径）");
        }
        var sword8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30008);
        var stone8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30009);
        var armor8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30015);
        if (sword8 != null)
        {
            scr.ShowTip(sword8);
            Check(scr.TooltipOn, "（前置）详情卡开着");
            scr.ShowItemMenu(sword8, new Vector2(600f, 500f));
            scr.TickHover(new Vector2(600f, 500f));
            Check(!scr.TooltipOn, "菜单开着时：悬停不再弹详情卡（菜单优先）");
            scr.HideMenu();
        }
        if (sword8 != null && stone8 != null && armor8 != null)
        {
            // 拖着附魔石时：能被它作用的物品要描绿边
            scr.BeginDrag(stone8);
            Check(scr.WouldHighlightAsTarget(sword8), "拖着附魔石：长剑（weapon）会被描绿边");
            Check(scr.WouldHighlightAsTarget(armor8), "拖着附魔石：皮甲（armor）也会被描绿边");
            Check(!scr.WouldHighlightAsTarget(stone8), "附魔石自己不算目标");
            var broth8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30030);
            if (broth8 != null)
            {
                Check(!scr.WouldHighlightAsTarget(broth8), "拖着附魔石：月光盐不是附魔目标");
            }
            scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
            if (broth8 != null)
            {
                scr.ClearSource();
                scr.ClickItem(broth8);
                Check(!broth8.Enchanted && broth8.Attrs.Count == 0, "交互：点月光盐不会附魔或改属性");
                scr.ClearSource();
            }
        }

        // ⑧e 02 篇第十版：拖完取消选中 · 点自己取消（含取消装备）· 双击容器＝一次开关 · 右键任意位置取消
        var sw10 = st.Items.Find(i => i.Def != null && i.Def.Id == 30008);
        var st10 = st.Items.Find(i => i.Def != null && i.Def.Id == 30009);
        if (sw10 != null)
        {
            scr.ClearSource();
            scr.BeginDrag(sw10);
            scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
            Check(scr.SelectedCount == 0 && scr.SourceOf == null, "拖动放下后：退出选中状态");

            scr.ClickItem(sw10);
            Check(scr.SourceOf == sw10 && scr.HasActiveSelection, "单击＝选中（在场）");
            scr.ClickItem(sw10);
            Check(scr.SourceOf == null && scr.SelectedCount == 0, "再点自己＝取消选中");
        }
        if (st10 != null)
        {
            scr.ClearSource();
            scr.ToggleEquip(st10);
            Check(st10.Equipped, "（前置）附魔石处于装备态");
            scr.ClickItem(st10);
            Check(!st10.Equipped && scr.SourceOf == null, "单击装备中的自己＝取消装备");
            scr.ToggleEquip(st10);
            Check(st10.Equipped, "（前置）再装备一次");
            scr.UsePrimary(st10);
            Check(!st10.Equipped && scr.SourceOf == null, "双击装备中的自己＝取消装备");
            scr.ToggleEquip(st10);
            scr.CancelSelection();
            Check(!st10.Equipped && !scr.HasActiveSelection, "右键任意位置走 CancelSelection：装备态一起解除");
        }
        if (bag != null)
        {
            scr.CloseAllContainer();
            scr.ToggleDebounce = 0.35f;                       // 开去抖，模拟"双击/连点"
            scr.ResetToggleHistory();                         // 清掉前一段的连点历史，否则第一下也会被吃掉
            var o1 = scr.ToggleContainer(bag);
            var o2 = scr.ToggleContainer(bag);                // 连点第二下被吃掉
            Check(o1 && o2 && scr.IsWindowOpen(bag), "双击容器＝一次开关（第二下被去抖吃掉）");
            scr.ToggleDebounce = 0f;                          // 隔开去抖：下一次真的生效
            scr.ToggleContainer(bag);
            Check(!scr.IsWindowOpen(bag), "再点（隔开去抖后）＝关掉");
            scr.CloseAllContainer();
        }

        // ⑧f 02 篇第十一版：菜单项真的能点动 · 拖到容器上放进去 · 框选预览黄虚线
        scr.CloseAllContainer();
        var floorN = st.Items.FindAll(i => i.Zone == Zone.Floor).Count;
        scr.ShowAreaMenu(Zone.Floor, new Vector2(600f, 700f));
        Check(scr.MenuOpen, "（前置）区域菜单开着");
        scr.ClickMenuItem(1);                                   // 全选
        Check(!scr.MenuOpen, "点菜单项后菜单会关");
        Check(scr.SelectedCount == floorN, $"全选真的生效：选中 {scr.SelectedCount} = 该区 {floorN} 件");
        scr.ClearSource();
        scr.ShowAreaMenu(Zone.Floor, new Vector2(600f, 700f));
        scr.ClickMenuItem(0);                                   // 整理物品
        Check(!scr.MenuOpen && st.Items.FindAll(i => i.Zone == Zone.Floor).Count == floorN,
              "整理物品也点得动（且不丢件）");

        var bayBox = st.Items.Find(i => i.Def != null && i.Def.Id == 30011);      // 储藏区（accept_kind = *）
        var leather2 = st.Items.Find(i => i.Def != null && i.Def.Id == 30015);    // 皮甲
        if (bayBox != null && leather2 != null && leather2.Zone == Zone.Floor)
        {
            scr.BeginDrag(leather2);
            scr.DropAt(scr.ItemScreenPoint(bayBox));                              // 松手落点在容器上
            Check(leather2.Zone == Zone.Bag && leather2.Parent == bayBox.Id,
                  $"拖到容器上松手＝放进去（Parent={leather2.Parent}）");
            scr.BeginDrag(leather2);
            scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
            Check(leather2.Zone == Zone.Floor, "再从容器里拖回主物品栏");
        }

        var mrk = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null);
        if (mrk != null)
        {
            var mp = scr.ItemScreenPoint(mrk);
            scr.MarqueeShow(new Vector2(mp.x - 20f, mp.y - 20f), new Vector2(mp.x + 40f, mp.y + 40f), true);
            Check(scr.MarqueeMarkCount > 0, $"框选预览：框中物品描黄色虚线（{scr.MarqueeMarkCount} 段）");
            scr.MarqueeShow(new Vector2(mp.x - 20f, mp.y - 20f), new Vector2(mp.x + 40f, mp.y + 40f), false);
            Check(scr.MarqueeMarkCount == 0, "取消框选：虚线消失");
        }

        // ⑧g 02 篇第十二版：拖动双向可交互（A→B / B→A）· 框选一堆拖过去批量施加 · 整组跟手＋原位剪影
        var sw12 = st.Items.Find(i => i.Def != null && i.Def.Id == 30008);
        var st12 = st.Items.Find(i => i.Def != null && i.Def.Id == 30009);
        var ar12 = st.Items.Find(i => i.Def != null && i.Def.Id == 30015);
        if (sw12 != null && st12 != null)
        {
            sw12.Enchanted = false; sw12.Attrs.Clear();
            st12.Charge = 5; st12.Equipped = false;
            scr.ClearSource();
            // 反向：把**剑**拖到**附魔石**上松手 → 也该生效（A/B 互拖都算）
            scr.BeginDrag(sw12);
            Check(scr.GhostCount >= 1, $"整组跟手：原位置留了 {scr.GhostCount} 个半透明剪影");
            scr.DragTo(scr.ItemScreenPoint(st12));
            scr.DropAt(scr.ItemScreenPoint(st12));
            Check(sw12.Enchanted && sw12.Attrs.TryGetValue("atk", out var a12) && a12 == 5,
                  $"反向拖动也生效：剑拖到附魔石上 → atk {(sw12.Attrs.TryGetValue("atk", out var aa) ? aa : 0)}");
            Check(st12.Charge == 3, $"扣的是石的容量：→ {st12.Charge}");
            Check(scr.GhostCount == 0, "松手后剪影清掉");

            // 正向批量：框选「剑＋皮甲」→ 拖到附魔石 → 一次施加（剑已附过，会被跳过）
            if (ar12 != null)
            {
                ar12.Enchanted = false; ar12.Attrs.Clear();
                sw12.Enchanted = false; sw12.Attrs.Clear();
                st12.Charge = 5;
                scr.ClearSource();
                var sa = scr.ItemScreenPoint(sw12);
                var sb = scr.ItemScreenPoint(ar12);
                scr.SelectInRect(new Vector2(Mathf.Min(sa.x, sb.x) - 10f, Mathf.Min(sa.y, sb.y) - 10f),
                                 new Vector2(Mathf.Max(sa.x, sb.x) + 40f, Mathf.Max(sa.y, sb.y) + 40f));
                Check(scr.SelectedCount >= 2, $"框选：选中 {scr.SelectedCount} 件（要 ≥2）");
                scr.SetSelected(new List<ItemInstance> { sw12, ar12 });   // 2026-12-15：只把剑与皮甲交给批量施加（烹饪套件也在附近）
                scr.BeginDrag(sw12);
                Check(scr.DragMemberCount >= 2 && scr.GhostCount >= 2, $"整组跟手：{scr.DragMemberCount} 件一起拖、{scr.GhostCount} 个剪影");
                scr.DragTo(scr.ItemScreenPoint(st12));
                scr.DropAt(scr.ItemScreenPoint(st12));
                Check(sw12.Enchanted && ar12.Enchanted, "框选一批拖到附魔石：两件都被施加（批量）");
                Check(st12.Charge == 2, $"批量按各自 cost 扣：2+1 → 剩 {st12.Charge}");
            }
        }

        // ⑧h 落到物品上但作用不了／放不进 → **回原位**（本人 2026-12-08）
        var bottle8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30014);      // 空瓶
        var hide8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30004);        // 兽皮
        if (bottle8 != null && hide8 != null)
        {
            var z0 = bottle8.Zone; var c0 = bottle8.Col; var r0 = bottle8.Row;
            scr.ClearSource();
            scr.BeginDrag(bottle8);
            scr.DragTo(scr.ItemScreenPoint(hide8));
            scr.DropAt(scr.ItemScreenPoint(hide8));                                // 互相作用不了
            Check(bottle8.Zone == z0 && bottle8.Col == c0 && bottle8.Row == r0,
                  $"拖到作用不了的物品上＝回原位（{bottle8.Col},{bottle8.Row} 没变）");
        }
        var sw8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30008);
        var st8 = st.Items.Find(i => i.Def != null && i.Def.Id == 30009);
        if (sw8 != null && st8 != null)
        {
            sw8.Enchanted = true;                       // 已经附过魔的剑：拖上去不该生效
            var z1 = st8.Zone; var c1 = st8.Col; var r1 = st8.Row;
            scr.ClearSource();
            scr.BeginDrag(st8);
            scr.DragTo(scr.ItemScreenPoint(sw8));
            scr.DropAt(scr.ItemScreenPoint(sw8));
            Check(st8.Zone == z1 && st8.Col == c1 && st8.Row == r1,
                  "拖到已附魔的物品上：施加被拒、**吸附不成立就回原位**");
            sw8.Enchanted = false;
        }

        // ⑧i 从容器窗口里拖起不许瞬移 ＋ 拖到容器上方容器绿框提示（本人 2026-12-08）
        var bay9 = st.Items.Find(i => i.Def != null && i.Def.Id == 30011);        // 储藏区
        if (bay9 != null)
        {
            // 先确保容器里有一件（⑧f 末尾已经把它拖出来了）
            var leather9 = st.Items.Find(i => i.Def != null && i.Def.Id == 30015);
            if (leather9 != null && leather9.Parent == 0)
            {
                scr.BeginDrag(leather9);
                scr.DropAt(scr.ItemScreenPoint(bay9));
            }
            scr.OpenContainer(bay9);
            var inside = st.Items.Find(i => i.Parent == bay9.Id);
            if (inside != null)
            {
                var q0 = scr.ItemScreenPoint(inside);
                scr.BeginDrag(inside);
                var q1 = scr.ItemScreenPoint(inside);
                Check((q0 - q1).magnitude < 3f, $"从容器窗口里拖起：不瞬移（位移 {(q0 - q1).magnitude:0.0}px）");
                scr.DropAt(q1);
            }

            var loose = st.Items.Find(i => i.Def != null && i.Def.Id == 30014 && i.Parent == 0 && i.Zone == Zone.Floor);
            if (loose != null)
            {
                scr.BeginDrag(loose);
                scr.DragTo(scr.ItemScreenPoint(bay9));
                Check(scr.ContainerHighlightOn, "拖到放得进去的容器上：容器边缘绿框提示");
                scr.DropAt(scr.ItemScreenPoint(bay9));
                Check(!scr.ContainerHighlightOn, "放下后绿框消失");
            }
            scr.CloseAllContainer();
        }

        // ⑧b2 02 篇（第六版）：形状挖空 · 容器三条收容 · 容量与空壳 · 整理 · 全选 · Ctrl 快捷移动
        var charm = st.Items.Find(i => i.Def != null && i.Def.Id == 30012);      // 鱼形护符：外接 3×3、挖空 (1,1)(1,3)(3,3)
        Check(charm != null, "配表里有非矩形样板（鱼形护符）");
        if (charm != null)
        {
            Check(charm.Shape.W == 3 && charm.Shape.H == 3, $"外接矩形 = {charm.Shape.W}×{charm.Shape.H}（表里写 3x3）");
            Check(charm.Shape.CellCount == 6, $"实占格数 = {charm.Shape.CellCount}（9 格挖空 3 格）");
            Check(!charm.Shape.IsSolid(0, 0) && !charm.Shape.IsSolid(0, 2) && !charm.Shape.IsSolid(2, 2),
                  "挖空 (1,1)(1,3)(3,3)（坐标是 (列,行)）");
            Check(charm.Shape.IsSolid(1, 0) && charm.Shape.IsSolid(2, 0) && charm.Shape.IsSolid(0, 1)
                  && charm.Shape.IsSolid(1, 1) && charm.Shape.IsSolid(2, 1) && charm.Shape.IsSolid(1, 2),
                  "鱼形其余 6 格实心");
            var rt2 = charm.Shape.Rotated();
            Check(rt2.W == 3 && rt2.H == 3 && rt2.CellCount == 6, $"旋转后：{rt2.W}×{rt2.H}、实占 {rt2.CellCount} 格（挖空跟着转）");
            Check(!rt2.IsSolid(2, 0) && !rt2.IsSolid(0, 0) && !rt2.IsSolid(0, 2), "旋转 90°：挖空逐格跟着转");
        }
        // 2027-01-02 物品形状方案：P5（2×3 缺口）、全表 1×1 清单与最大尺寸
        var p5Def = Tables.Item(30042);           // 符文·升华·小：2×3，挖 (1,2)
        Check(p5Def != null && p5Def.Size == "2x3" && p5Def.ShapeHoles == "1,2",
              $"P5 缺口符：size={p5Def?.Size}、holes={p5Def?.ShapeHoles}");
        if (p5Def != null)
        {
            var p5Shape = ItemShape.Of(p5Def);
            Check(p5Shape.W == 2 && p5Shape.H == 3 && p5Shape.CellCount == 5,
                  $"P5 外接 {p5Shape.W}×{p5Shape.H}、实占 {p5Shape.CellCount} 格（6 格挖 1）");
            Check(!p5Shape.IsSolid(0, 1) && p5Shape.IsSolid(1, 1) && p5Shape.IsSolid(0, 0) && p5Shape.IsSolid(1, 2),
                  "P5 挖空 (1,2)：第 2 行只有右格实心");
            var p5r = p5Shape.Rotated();
            Check(p5r.W == 3 && p5r.H == 2 && p5r.CellCount == 5,
                  $"P5 旋转后：{p5r.W}×{p5r.H}、实占 {p5r.CellCount} 格");
            var holesOk = true;
            for (var r = 0; r < p5Shape.H; r++)
                for (var c = 0; c < p5Shape.W; c++)
                    if (p5r.IsSolid(p5Shape.H - 1 - r, c) != p5Shape.IsSolid(c, r)) holesOk = false;
            Check(holesOk, "P5 旋转后每个实心/挖空格都对得上（没有丢洞）");
            var dot = new ItemShape { W = 1, H = 1, Solid = new[] { true } };
            Check(!p5Shape.Hits(dot, 0, 1) && p5Shape.Hits(dot, 1, 1),
                  "P5 占位：1×1 放进 (1,2) 空洞不撞、放 (2,2) 实心格相撞");
        }
        var oneByOne = new List<int>();
        var maxBoxOk = true;
        foreach (var kv in Tables.Items)
        {
            Tables.ParseSize(kv.Value.Size, out var iw, out var ih);
            if (iw == 1 && ih == 1) oneByOne.Add(kv.Key);
            if (iw > 3 || ih > 4) maxBoxOk = false;
        }
        oneByOne.Sort();
        Check(Tables.Items.Count == 143 && maxBoxOk, $"物品表 {Tables.Items.Count} 件、最大不超过 3×4");
        Check(oneByOne.Count == 9 && oneByOne.Contains(30009) && oneByOne.Contains(30307) && oneByOne.Contains(30316)
              && !oneByOne.Contains(30014),
              $"1×1 只给 9 件极小件（实际 {oneByOne.Count} 件：{string.Join(",", oneByOne)}）");
        // 2027-01-02 物品图标：143 件全部有 item.art、Resources 里取得到、按 26px/格 入库；有图标后商品格不常驻名字
        var iconMissing = new List<string>();
        foreach (var kv in Tables.Items)
            if (string.IsNullOrEmpty(kv.Value.Art) || UiSkin.ItemIcon(kv.Value) == null) iconMissing.Add(kv.Key.ToString());
        Check(iconMissing.Count == 0,
              $"物品图标：{Tables.Items.Count} 件 item.art 非空且 Resources 里取得到（缺：{(iconMissing.Count == 0 ? "无" : string.Join(",", iconMissing))}）");
        var sampleIcon = UiSkin.ItemIcon(Tables.Item(30012));
        Check(sampleIcon != null && sampleIcon.texture != null && sampleIcon.texture.width == 3 * 26 && sampleIcon.texture.height == 3 * 26,
              "图标按 26px/格 入库（30012 鱼形 = 78×78）");
        scr.Refresh();
        var iconItem = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && UiSkin.ItemIcon(i.Def) != null);
        Check(iconItem != null && !scr.HasItemNameLabel(iconItem) && scr.TipText(iconItem).StartsWith(iconItem.Name),
              "有图标时商品格不再常驻名字；悬停详情卡仍以名字开头");

        var packDef = Tables.Item(30007);        // 旅行背包：is_container=1、accept_kind=*、reject_kind=storage
        var pouchDef = Tables.Item(30010);       // 魔法口袋：同上
        var bayDef = Tables.Item(30011);          // 储藏区：is_container=1、accept_kind=*、reject_kind 空
        var crystalDef = Tables.Item(30013);     // 魔法水晶（tag = magic）
        var gemDef = Tables.Item(30006);         // 宝石（普通）
        var potionDef = Tables.Item(30001);      // 药水（不是容器）
        Check(packDef != null && pouchDef != null && bayDef != null && crystalDef != null && gemDef != null
              && potionDef != null, "配表里有背包／魔法口袋／储藏区／魔法水晶／宝石／药水");
        Check(packDef.InnerGrid == "5x6" && pouchDef.InnerGrid == "6x8" && bayDef.InnerGrid == "8x8",
              $"容器内网格：背包 {packDef.InnerGrid}、魔法口袋 {pouchDef.InnerGrid}、储藏区 {bayDef.InnerGrid}");
        Tables.ParseSize(packDef.InnerGrid, out var packCols, out var packRows);
        Tables.ParseSize(pouchDef.InnerGrid, out var pouchCols, out var pouchRows);
        Tables.ParseSize(bayDef.InnerGrid, out var bayCols, out var bayRows);
        Check(packCols * packRows == 30 && pouchCols * pouchRows == 48 && bayCols * bayRows == 64,
              $"容器容量：背包 {packCols}×{packRows}={packCols * packRows}、魔法口袋 {pouchCols}×{pouchRows}={pouchCols * pouchRows}、储藏区 {bayCols}×{bayRows}={bayCols * bayRows}");

        // **是不是容器只看 is_container**（本人 2026-12-08）
        Check(ItemRules.IsContainer(packDef) && ItemRules.IsContainer(bayDef) && !ItemRules.IsContainer(potionDef),
              "是不是容器只看 is_container：背包/储藏区是、药水不是");
        Check(potionDef.SlotKinds != null && !potionDef.SlotKinds.Contains("container"),
              "slot_kinds 里已经没有 container 这个值了（只留区域）");

        if (packDef != null && pouchDef != null && bayDef != null && crystalDef != null && gemDef != null && potionDef != null)
        {
            // 魔法物品不再写死：**背包也收**（本人要的），收不收全看 accept_kind / reject_kind
            Check(ItemRules.TryEnter(packDef, crystalDef, out _), "魔法水晶 ✓ 背包（accept_kind = *，魔法规则已进配置）");
            Check(ItemRules.TryEnter(pouchDef, crystalDef, out _), "魔法水晶 ✓ 魔法口袋");
            Check(ItemRules.TryEnter(pouchDef, gemDef, out _), "普通物品 ✓ 魔法口袋（不再写死「只装魔法物品」）");
            Check(ItemRules.TryEnter(packDef, gemDef, out _), "普通物品 ✓ 背包");
            // **reject 优先**：背包与魔法口袋都把 storage 列进拒收清单
            Check(!ItemRules.TryEnter(packDef, bayDef, out var why3) && why3 != null,
                  $"储藏区 ✗ 进背包：{why3}（reject_kind = storage）");
            Check(ItemRules.TryEnter(bayDef, packDef, out _), "反过来：背包 ✓ 进储藏区（储藏区不拒）");
            // 不是容器就放不进
            Check(!ItemRules.TryEnter(potionDef, gemDef, out var why4) && why4 == "这里放不下这个东西",
                  $"药水不是容器：{why4}");
            // accept 为空 = 全收
            var emptyAccept = new Game.Data.Item { Id = 1, Name = "测试箱", IsContainer = true, AcceptKind = null };
            Check(ItemRules.TryEnter(emptyAccept, gemDef, out _), "accept_kind 留空 = 全收");
            var onlyTool = new Game.Data.Item { Id = 2, Name = "工具盒", IsContainer = true, AcceptKind = new List<string> { "tool" } };
            Check(ItemRules.TryEnter(onlyTool, Tables.Item(30002), out _) && !ItemRules.TryEnter(onlyTool, gemDef, out _),
                  "accept_kind 写具体项：只收 tool（旧匕首可、宝石不行）");
        }

        // 真拖一次：魔法水晶 → 背包，现在**能进**（以前被代码里的魔法规则挡着）
        var crystal = st.Items.Find(i => i.Def != null && i.Def.Id == 30013);
        if (bag != null && crystal != null && crystal.Parent == 0)
        {
            scr.OpenContainer(bag);
            scr.BeginDrag(crystal);
            scr.DropAt(scr.BoxCenterScreen(bag));
            Check(crystal.Parent == bag.Id, $"拖魔法水晶进背包：进得去了（Parent={crystal.Parent}）");
            scr.CloseContainer();
        }

        // 容量：附魔石 5 点、附武器一次扣 2（消耗量来自 effect_params 的 cost）
        var stone = st.Items.Find(i => i.Def != null && i.Def.Id == 30009);
        var enchantWeapon = ItemRules.EffectOf(30009, "enchant");
        Check(enchantWeapon != null && ItemRules.CostOf(enchantWeapon) == 2, $"附魔石→武器 的消耗 = {ItemRules.CostOf(enchantWeapon)}");
        if (stone != null && enchantWeapon != null)
        {
            stone.Charge = 5;                                   // 前面的测试用过容量，这里重置到满
            Check(stone.Charge == 5, $"初始容量 = {stone.Charge}（charge_max）");
            Check(ItemRules.SpendCharge(stone, enchantWeapon) && stone.Charge == 3, $"附一次：5 → {stone.Charge}");
            Check(ItemRules.SpendCharge(stone, enchantWeapon) && stone.Charge == 1, $"再附一次：→ {stone.Charge}");
            Check(!ItemRules.HasChargeFor(stone, enchantWeapon), "剩 1 点、要扣 2：这次不能附");
            stone.Charge = 0;
            Check(ItemRules.IsShell(stone), "扣到 0 = 空壳（物品还在，区=" + stone.Zone + "）");
        }

        // 区域菜单：整理物品（面积从大到小、从左上角落位）
        var beforeTidy = st.Items.FindAll(i => i.Zone == Zone.Floor).Count;
        scr.TidyZone(Zone.Floor);
        var floorItems = st.Items.FindAll(i => i.Zone == Zone.Floor);
        Check(floorItems.Count == beforeTidy, $"整理后主物品栏仍是 {floorItems.Count} 件（一件没丢）");
        var bad = false;
        foreach (var a in floorItems)
            foreach (var b in floorItems)
                if (a.Id < b.Id && a.Shape.Hits(b.Shape, b.Col - a.Col, b.Row - a.Row)) bad = true;
        Check(!bad, "整理后没有两件重叠（挖空形状也按逐格判）");
        Check(scr.SelectAllIn(Zone.Floor) == floorItems.Count, $"全选：选中 {scr.SelectedCount} 件 = 该区全部 {floorItems.Count} 件");

        // Ctrl 快捷移动（店铺场景分派表）
        var gem = st.Items.Find(i => i.Def != null && i.Def.Id == 30006);
        if (gem != null && bag != null)
        {
            scr.OpenContainer(bag);                                  // "最近打开的容器" = 旅行背包
            Check(scr.CtrlMove(gem) && gem.Zone == Zone.Bag, $"Ctrl（主物品栏 → 最近打开的容器）：→ {gem.Zone}");
            Check(scr.CtrlMove(gem) && gem.Zone == Zone.Floor, $"Ctrl（容器里 → 主物品栏）：→ {gem.Zone}");
            scr.CloseContainer();
        }
        var npcGoods = st.Items.Find(i => i.Zone == Zone.Npc && i.Tag != "买走");   // 客人自带的货（不是"买走"那些）
        if (npcGoods != null)
        {
            scr.CtrlMove(npcGoods);
            Check(npcGoods.Zone == Zone.Counter, $"Ctrl（NPC 柜台 → 交易柜台）：→ {npcGoods.Zone}");
            scr.CtrlMove(npcGoods);
            Check(npcGoods.Zone == Zone.Npc, $"Ctrl（台面·客人的货 → 回他那边）：→ {npcGoods.Zone}");
        }
        else Check(true, "（此刻客人自带的货不在 NPC 柜台，Ctrl 那两条跳过）");

        // ⑧c 02 篇（第一批）：双击＝主交互 · 物品间交互（附魔）· 容量与空壳 · 垃圾桶 · 两种右键菜单 · 详情卡
        var sword = st.Items.Find(i => i.Def != null && i.Def.Id == 30008);
        var stone2 = st.Items.Find(i => i.Def != null && i.Def.Id == 30009);
        Check(sword != null && stone2 != null, "配表里有附魔测试对（长剑＋附魔石）");
        if (sword != null && stone2 != null)
        {
            scr.ClearSource();                                          // 从干净状态开始测附魔
            stone2.Charge = 5;
            sword.Enchanted = false; sword.Attrs.Clear();
            var armorX = st.Items.Find(i => i.Def != null && i.Def.Id == 30015);
            if (armorX != null) { armorX.Enchanted = false; armorX.Attrs.Clear(); }

            scr.ClickItem(stone2);                                      // 单击＝选中成"施加源"
            Check(scr.SourceOf == stone2, "单击附魔石：成为当前的施加源");
            Check(scr.WouldHighlightAsTarget(sword), "选中后**不用拖**：可附魔的长剑已经描绿边");
            scr.ClickItem(sword);                                       // 再点对象 → 施加一次
            Check(sword.Attrs.ContainsKey("atk") && sword.Attrs["atk"] == 5,
                  $"附魔：长剑 atk = {(sword.Attrs.TryGetValue("atk", out var a0) ? a0 : 0)}（+5）");
            Check(stone2.Charge == 3, $"附魔扣容量：5 → {stone2.Charge}（cost=2）");
            Check(sword.Enchanted, "附过的物品进入「已附魔」状态");
            Check(scr.SourceOf == null, "一次性：施加完自动取消选中");

            scr.ClickItem(stone2);
            Check(!scr.WouldHighlightAsTarget(sword), "已附魔的不再是目标（不再描绿边）");
            scr.ClickItem(sword);
            Check(sword.Attrs["atk"] == 5 && stone2.Charge == 3, "已附魔不能重复附（攻击和容量都不变）");

            // 装备态：**持续选中**，可以连续施加到别的目标，直到右键取消
            scr.ClearSource();
            scr.UsePrimary(stone2);                                     // 双击＝装备态（持久选中）
            Check(stone2.Equipped && scr.SourceOf == stone2, "双击附魔石：装备态（持续选中）");
            if (armorX != null)
            {
                Check(scr.WouldHighlightAsTarget(armorX), "装备态下：皮甲被描绿边");
                scr.ClickItem(armorX);
                Check(armorX.Attrs.ContainsKey("def") && armorX.Attrs["def"] == 3, "连续施加：皮甲 def +3");
                Check(stone2.Charge == 2, $"扣的是这条配置的 cost（1）：→ {stone2.Charge}");
                Check(scr.SourceOf == stone2, "装备态下施加完仍保持选中");
            }
            scr.ToggleEquip(stone2);                                    // 右键「取消装备」走同一个开关
            Check(!stone2.Equipped && scr.SourceOf == null, "取消装备：装备态解除、施加源清空");
        }

        // 药水：用掉就销毁 ＋ 飘字（效果先不管，本人 2026-12-07）
        var potionUse = st.Items.Find(i => i.Def != null && i.Def.Id == 30001);
        if (potionUse != null)
        {
            var n0 = st.Items.Count;
            scr.UsePrimary(potionUse);
            Check(!st.Items.Contains(potionUse) && st.Items.Count == n0 - 1, "药水：使用后被销毁（数量 -1）");
        }

        // 物品按类别上色（方便测试）
        Check(CounterScreen.ItemTint(Tables.Item(30001)) != CounterScreen.ItemTint(Tables.Item(30003)),
              "物品按 kind 上色：成品与宝物不是同一个底色");

        // 垃圾桶（02 篇《垃圾桶规则》，本人 2026-12-11）：**按钮开窗、8 × 8、拖进去同容器**
        Check(!scr.TrashOpen, "垃圾桶：初始是关着的（左下角只有一个按钮）");
        scr.ToggleTrash();
        Check(scr.TrashOpen && scr.TrashGridCells == 64, $"单击按钮打开垃圾桶：8 × 8 ＝ {scr.TrashGridCells} 格");
        Check(scr.TargetAt(scr.TrashButtonScreen(), out var tzBtn, out _) && tzBtn == Zone.Trash,
              "按钮本身就是垃圾桶的落点（窗口关着也能丢）");
        var winBefore = scr.TrashWindowPos;
        Check(scr.StartTrashDrag(scr.TrashTitleScreen()), "按住垃圾桶窗口的标题栏＝拖窗口");
        scr.DragTrashBy(new Vector2(40f, 20f));
        Check(scr.TrashWindowPos != winBefore, $"窗口被拖走了（{winBefore} → {scr.TrashWindowPos}）");
        // 回归（2026-12-19）：垃圾桶窗口同一套累计位移 bug，拖一下也会飞出屏幕
        var trashStage = UiSkin.Stage;
        Check(scr.StartTrashDrag(scr.TrashTitleScreen()), "垃圾桶窗口：再按住标题栏");
        scr.DragTrashBy(new Vector2(99999f, 99999f));
        var trashFly = scr.TrashWindowPos;
        Check(trashFly.x >= 0f && trashFly.y <= 0f && trashFly.x <= trashStage.x && -trashFly.y <= trashStage.y
              && scr.StartTrashDrag(scr.TrashTitleScreen()),
              $"垃圾桶窗口拖不出屏（{trashFly}）");
        var intoTrash = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && !i.Equipped);
        if (intoTrash != null)
        {
            scr.BeginDrag(intoTrash);
            scr.DragTo(scr.CellScreenPoint(Zone.Trash, 0, 0));
            Check(scr.TrashHighlightOn, "拖着物品经过垃圾桶窗口：窗口描红框（与容器绿框同一套，本人 2026-12-11）");
            Check(scr.TrashAccepts(intoTrash), "红框只在放得进的时候出现（桶满／太大就不描）");
            scr.DropAt(scr.CellScreenPoint(Zone.Trash, 0, 0));
            Check(!scr.TrashHighlightOn, "放下之后：红框收起");
            Check(intoTrash.Zone == Zone.Trash && intoTrash.Col == 0 && intoTrash.Row == 0,
                  $"拖进桶的格子：落进 (0,0)（与放进容器同一套；现在＝{intoTrash.Zone} {intoTrash.Col},{intoTrash.Row}）");
            scr.CtrlMove(intoTrash);                      // 取回主物品栏：后面的用例还要用它
            Check(intoTrash.Zone == Zone.Floor && scr.TrashCount == 0, $"从桶里取回：回主物品栏、桶又空了（现在＝{intoTrash.Zone}／{scr.TrashCount} 件）");
        }
        scr.CloseTrash();
        Check(!scr.TrashOpen, $"再点按钮／✕ ＝ 关掉垃圾桶窗口");
        if (intoTrash != null && intoTrash.Zone == Zone.Floor)
        {
            scr.BeginDrag(intoTrash);
            scr.DragTo(scr.TrashButtonScreen());
            Check(scr.TrashHighlightOn, "窗口关着：拖到左下角按钮上也描红框");
            scr.DragTo(scr.CellScreenPoint(Zone.Floor, 21, 9));
            Check(!scr.TrashHighlightOn, "离开垃圾桶按钮：红框收起");
            scr.DropAt(scr.CellScreenPoint(Zone.Floor, 21, 9));
        }

        // 垃圾桶：丢进去 → 取回 → 再丢 → 过夜清空
        var bottle = st.Items.Find(i => i.Def != null && i.Def.Id == 30014);
        if (bottle != null)
        {
            Check(scr.Discard(bottle) && bottle.Zone == Zone.Trash, $"丢弃：进垃圾桶（{bottle.Zone}）");
            Check(scr.TrashCount == 1, $"桶里有 {scr.TrashCount} 件");
            scr.CtrlMove(bottle);
            Check(bottle.Zone == Zone.Floor, $"垃圾桶 → 取回主物品栏：{bottle.Zone}");
            Check(scr.Discard(bottle) && scr.TrashCount == 1, "再丢回去：桶里 1 件（过夜清空那步放到自测最后，别在这里收摊）");
        }

        // 两种右键菜单 + 详情卡
        if (sword != null)
        {
            scr.ShowItemMenu(sword, new Vector2(600f, 500f));
            var mt = scr.MenuTexts;
            Check(mt.Contains("丢弃"), $"物品菜单里有「丢弃」：{mt}");
            scr.HideMenu();
            Check(!scr.MenuOpen, "菜单能关掉");
            scr.ShowAreaMenu(Zone.Floor, new Vector2(600f, 700f));
            var at = scr.MenuTexts;
            Check(at.Contains("整理物品") && at.Contains("全选"), $"区域菜单＝整理物品＋全选：{at}");
            Check(scr.MenuZone == Zone.Floor, "区域菜单记得自己作用在哪个区");
            scr.HideMenu();
        }
        if (stone2 != null)                                 // 详情卡用附魔石验：它才有"使用配置"
        {
            scr.ShowTip(stone2);
            Check(scr.TooltipOn && scr.TooltipText.Contains("基础价格"), "详情卡：有「基础价格」一行");
            Check(scr.TooltipText.Contains("附魔"), $"详情卡：列出使用配置（{scr.TooltipText.Replace("\n", " / ")}）");
            Check(scr.TooltipText.Contains("剩余"), "详情卡：有容量的道具显示剩余");
            scr.HideTip();
            Check(!scr.TooltipOn, "详情卡能收起来");
        }

        // ⑨ 旋转：Q／E 换朝向
        var rot = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("匕首"));
        var wBefore = rot.W; var hBefore = rot.H;
        scr.SetSelected(new List<ItemInstance> { rot });
        scr.RotateSelected();
        Check(rot.W == hBefore && rot.H == wBefore, $"旋转：{wBefore}×{hBefore} → {rot.W}×{rot.H}");
        scr.RotateSelected();

        // ⑩ 对话／睡袋：接上了（与原型一致：先只回话）
        Check(scr.HasButton("talk-area") && scr.HasButton("btn-leave") && scr.HasButton("sleep"),
              "**对话按钮已删**：改为点【窗口与立绘】区域（talk-area）推进；【下一位】并进【赶走】；睡袋还在");

        // ⑪ 面板开关（查真的存在与可见，不只是标志位）
        Check(scr.HasButton("tp-close"), "面板右上角有 ✕ 按钮");
        Check(scr.HasButton("tp-open"), "柜台右侧有【交易详情】按钮");
        scr.TogglePanel(false);
        Check(!scr.PanelOpen && !scr.PanelVisible && scr.OpenButtonVisible, "收起后：面板隐藏、【交易详情】出现");
        scr.TogglePanel(true);
        Check(scr.PanelOpen && scr.PanelVisible && !scr.OpenButtonVisible, "重开后面板可见、入口隐藏");

        // ⑦ 赶走 → 台面清空 → 可以结束营业
        scr.ClickLeave();
        Check(scr.LeftCountNow == 4, "赶走后：当前客人 5 → 4（这位已结束交易）");
        Check(hide.Zone == hide.Origin || hide.Zone == Zone.Floor, "离场：台面上的货退回原处");
        // 第 1 天有 5 件（4 位客人 ＋ 首日提醒），**把剩下的都接待走**才能结业——走的是正常规则，不是特判
        for (var i = 0; i < 6 && !scr.CanCloseNow; i++) { scr.ClickNext(); scr.ClickLeave(); }
        Check(scr.CanCloseNow, "客人全部接待过（5 件都走了，含商会干事）：【结束营业】解锁（本人 2026-12-09）");
        scr.ClickShop();
        Check(scr.ModeNow == CounterScreen.Mode.Closed, "解锁后手动点【结束营业】：回到未开业");

        // ⑫ 自动开合 / 离场隐藏立绘 / 成交台词与交易记录（照 01 篇）
        // SY-19 v2：白天（NightStage=0）禁睡——点睡袋不跨天；所有 ClickSleep 前先进入夜间
        var dayBeforeDayCheck = st.Day;
        st.Opened = false; st.NightStage = 0;
        scr.ClickSleep();
        Check(st.Day == dayBeforeDayCheck, "白天禁睡：NightStage=0 时点睡袋不跨天（Day 不变）");
        st.Opened = false; st.NightStage = 1;
        // 当天唯一回访名额先让米拉封顶，隔离测「重新开张→成交→离场」的旧断言
        st.RegularWeekStamp = st.RegularWeekOf(st.Day);
        st.RegularWeekCount[21001] = 5;
        scr.ClickSleep();                                   // 新的一天：把名单重新装上（调度篇没接前的权宜）
        scr.ClickShop();                                    // 开业只开门
        scr.ClickNext();                                    // 请客人上场
        while (scr.DialogueActiveNow && !scr.DialogueWaitingChoice) scr.ClickTalkArea();
        Check(scr.PortraitVisible, "重新开张：客人上场，立绘出现");
        // **期望支持大类**（本人 2026-12-10）：`want_kind` 填 `item.kind` 的值
        if (!string.IsNullOrEmpty(st.WantKind))
        {
            Game.Data.Item wish = null;
            foreach (var d in Tables.Items.Values) if (d != null && d.Kind == st.WantKind) { wish = d; break; }
            Check(wish != null && st.IsWanted(new ItemInstance { Def = wish }),
                  $"期望按**大类**命中：`want_kind = {st.WantKind}` → {(wish == null ? "?" : wish.Name)}（{st.WantKind}）就算他要的");
        }
        // **细类并进 tags**（本人 2026-12-10）：`antique` 现在写在物品的 tags 上，不再是单独的列
        Check(ItemRules.HasTag(Tables.Item(30003), "antique"),
              "细类合并进 tags：长明灯（宝物）带 `antique` 标签——原来那是 `item.sub_kind`");
        Check(scr.PortraitVisible, "客人上场：立绘（剪影）可见");
        var log0 = scr.TradeLogCount;
        var potion3 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30001);
        if (potion3 != null) scr.QuickMove(potion3);
        Check(scr.PanelOpen, "台面从空变有货：面板自动展开");
        scr.ClickPrimary();
        Check(scr.TradeLogCount == log0 + 1, $"结算后记了一条交易记录（{log0} → {scr.TradeLogCount}，模式 {scr.ModeNow}，可结算 {scr.SettleableNow} 件，有药水 {potion3 != null}）");
        Check(scr.DialogueActiveNow || scr.BubbleText.Contains("交易完成"), "结算后播成交对话（或占位成交台词）（现在=" + scr.BubbleText + "）");
        while (scr.DialogueActiveNow && !scr.DialogueWaitingChoice) scr.ClickTalkArea();
        scr.ClickLeave();
        Check(!scr.PortraitVisible, "客人离场后：立绘隐藏");
        Check(scr.NpcShelfCount == 0, "客人离场后：他把自己柜台的货全部带走了");
        Check(scr.NameText.Contains("空闲") || scr.NameText.Contains("柜台"), "客人离场后：名字位置回「柜台空闲」（现在=" + scr.NameText + "）");
        Check(!scr.PanelOpen, "离场后台面清空：面板自动收起");

        // ⑬ 垃圾桶过夜清空（放最后：这一步会真的推进一天）
        var doomed = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Id == 30006)
                     ?? st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && !i.Equipped);
        Check(doomed != null, "手上还有东西可以丢进桶（验过夜清空）");
        if (doomed != null)
        {
            scr.Discard(doomed);
            Check(scr.TrashCount >= 1, $"睡前桶里有 {scr.TrashCount} 件（清空还没发生）");
        }
        // 第 2 天按等级 2 抽 1~2 位：把还没接待完的送走，才结得了业（正常规则，不特判）
        for (var i = 0; i < 8 && scr.ModeNow != CounterScreen.Mode.Closed && !scr.CanCloseNow; i++) { scr.ClickNext(); scr.ClickLeave(); }
        if (scr.ModeNow != CounterScreen.Mode.Closed) scr.ClickShop();      // 先结束营业，才睡得着
        st.Opened = false; st.NightStage = 1;
        scr.ClickSleep();
        Check(scr.TrashCount == 0, $"过夜：垃圾桶清空（现在 {scr.TrashCount} 件）");
        Check(scr.CardDayNow.Contains("第 3 天") && scr.CardDayNow.Contains("周三"),
              $"跨天：状态卡跟着变（现在＝{scr.CardDayNow}）");
        if (doomed != null) Check(!st.Items.Contains(doomed), "过夜清空＝那件真的从状态里移除（不可取回）");

        // ⑭ 赠送流程（03 篇《赠送事件规则》，本人 2026-12-09）：第 3 天点名 61004「米拉送空瓶」（gift）
        scr.ClickShop();                                     // 开业（第 3 天）
        Check(st.Today.Count >= 1 && st.Today[0].Id == 61004, "赠送日：第 3 天排在最前的是那件赠送（61004，`fixed_days=3` ＋ `priority=90`）");
        scr.ClickNext();
        Check(st.CurrentEvent != null && st.CurrentEvent.TradeKind == "gift", "赠送：台上这件事的形态是 gift");
        Check(st.Items.Find(i => i.Def != null && i.Def.Id == 30014 && i.Zone == Zone.Counter) != null,
              "赠送交付：货从「他的柜台」直接移到「交易柜台」");
        Check(scr.NpcShelfCount == 0, "赠送交付：他那边已经不留货了");
        Check(scr.ToastNow.Contains("收到了") && scr.ToastNow.Contains("赠送的"),
              "赠送交付：飘字「收到了〈人名〉赠送的〈物品名〉」（现在=" + scr.ToastNow + "）");

        // ⑮ 商会管理费（04 篇，本人 2026-12-11）：GM 跳日 → 缴费日上门 → 付清／欠费／第二次结束
        scr.ToggleGm();
        Check(scr.GmOpen, "F2／ToggleGm：GM 面板能打开");
        Check(scr.GmRowCount == GmRegistry.All.Count && scr.GmRowCount >= 2,
              $"GM 面板是**列表**：一行一个工具（登记 {GmRegistry.All.Count} 条，面板 {scr.GmRowCount} 行）");
        Check(GmRegistry.Find("jump_day") != null && GmRegistry.Find("add_cash") != null, "登记表里有 jump_day 与 add_cash");
        var cashBefore = st.Cash;
        scr.GmApply("add_cash", "100");
        Check(st.Cash == cashBefore + 100, $"GM「加现金」：{cashBefore} → {st.Cash} μ");
        Check(scr.GmApply("add_cash", "abc").Contains("整数"), "GM 工具的参数按登记表校验（非整数被拦下）");
        Check(scr.GmApply("no_such_tool", "") .Contains("没有这个 GM"), "未知 id：面板给一行提示，不抛异常");
        Check(scr.GmApply("jump_day", "7").Contains("第 7 天"), "GM「跳到第 N 天」走登记表执行");
        Check(!scr.GmOpen, "跳转后面板自己关掉");
        Check(st.Day == 7 && scr.CardDayNow.Contains("第 7 天"), $"GM 跳到第 7 天（现在＝{scr.CardDayNow}）");
        Check(!st.Opened && scr.ModeNow == CounterScreen.Mode.Closed, "跳完是**未开业**状态");
        scr.ClickShop();
        Check(st.Today.Count > 0 && st.Today[st.Today.Count - 1].Id == 61008,
              "缴费日：名单最后一位是「本周商会管理费」（`source=calendar`、`priority=-100`）");
        var feeNo1 = st.FeeNo;
        var feeBill1 = st.FeeBill;
        Check(feeNo1 == 1 && feeBill1 == st.FeeAt(1), $"第 7 天＝第 1 期：金额 {feeBill1} μ（公式 ⌊base×(1+g)^0⌋）");
        st.Cash = 1000;
        for (var i = 0; i < 12 && scr.LeftCountNow > 0; i++) { scr.ClickNext(); scr.ClickLeave(); }
        Check(st.Cash == 1000 - feeBill1 && st.Owed == 0, $"付清：现金 {1000} → {st.Cash} μ，欠费 0");
        Check(scr.ToastNow.Contains("已缴商会管理费"), "付清之后有飘字（现在=" + scr.ToastNow + "）");
        // 跳第 14 天、把现金压到 0 → 第一次付不出＝挂账
        scr.JumpToDay(14);
        scr.ClickShop();
        st.Cash = 0;
        for (var i = 0; i < 12 && scr.LeftCountNow > 0; i++) { scr.ClickNext(); scr.ClickLeave(); }
        Check(st.Owed > 0 && st.OweCount == 1, $"第一次付不出：挂账 {st.Owed} μ，本局继续");
        Check(scr.CardRentNow.Contains("未清"), "状态卡写「欠 X μ 未清」（现在=" + scr.CardRentNow + "）");
        // 跳第 21 天、还是 0 现金 → 第二次付不出＝本局结束
        scr.JumpToDay(21);        // GM 跳日会清欠费（调试用），这里手动把"欠过一次"补回去
        st.OweCount = 1; st.Owed = 50;
        scr.ClickShop();
        st.Cash = 0;
        for (var i = 0; i < 14 && scr.LeftCountNow > 0 && !st.GameOver; i++) { scr.ClickNext(); scr.ClickLeave(); }
        Check(st.GameOver && scr.SettleVisible, "第二次付不出：本局结束，结算画面出现");
        var endDay = st.Day;
        scr.ClickShop();
        st.Opened = false; st.NightStage = 1;
        scr.ClickSleep();
        Check(st.Day == endDay && !st.Opened && st.GameOver, "本局结束后：【开业】与【睡袋】都不能再改变状态");
        scr.JumpToDay(1);
        Check(!st.GameOver && !scr.SettleVisible, "GM 跳回第 1 天：本局结束状态复位");

        // ★ 05 篇《招牌与展示》：四池分开算 · 招牌招卖家 · 展示值换档 · 两个上限截断（2026-12-12）
        SelfTestPools(Check);

        // ★ 05 篇《界面 - 左墙的招牌位》《界面状态规则》：版面算式 · 挂上 · 同款拒收 · 替换 · Ctrl 取下 · 开业后当天不变
        SelfTestSignboardUi(scr, st, Check);

        // ★ 2026-12-12 新口径：item_kind 12 行＋色、tag_color 删两行、阈值 0 买家、卖家到来台词
        SelfTestNewCaliber(scr, st, Check);

        // ★ 2026-12-12：Shift＋单击 → 展示柜；招牌位 ↔ 所有能放物品的区域
        SelfTestShiftAndSignboardMoves(scr, st, Check);

        // ★ 2026-12-15：06/07 生产总纲 + 魔法烹饪（表改动、两条流程、七道校验、火候/魔火、锅底液体 10 ml、品质五键）
        SelfTestCrafting(scr, st, Check);
        // ★ 2026-12-18：08 第二版炼金术（共同生产管线＋研磨/萃取＋失败产物＋配方四键）
        SelfTestAlchemy(scr, Check);

        // ★ 规则回归：slot_kinds 生效、NPC 货不得进展示柜、垃圾桶级联清空
        var mapState = DemoState.CreateDemo();
        var sizes = new Dictionary<Zone, (int, int)>
        {
            { Zone.Npc, (18, 4) }, { Zone.Counter, (18, 4) }, { Zone.Display, (10, 6) },
            { Zone.Floor, (24, 10) }, { Zone.Bag, (3, 3) }, { Zone.Trash, (8, 8) },
        };
        var ruleMap = new ZoneMap(mapState, sizes);
        var bagItem = mapState.Items.Find(i => i.Def != null && i.Def.Id == 30007);
        Check(bagItem != null && !ruleMap.Allowed(bagItem, Zone.Counter),
              "slot_kinds：旅行背包只允许主物品栏，不能放上交易柜台");
        var guestGoods = mapState.Items.Find(i => i.Def != null && i.Def.Id == 30001);
        if (guestGoods == null) guestGoods = mapState.Place(Zone.Floor, 0, 0, 30001);
        guestGoods.Origin = Zone.Npc; guestGoods.Zone = Zone.Counter;
        Check(!ruleMap.Allowed(guestGoods, Zone.Display),
              "归属矩阵：客人的货（Origin=NPC）即使先摆上台面，也不能再搬进展示柜");
        var trashBag = mapState.Items.Find(i => i.Def != null && i.Def.Id == 30007);
        var inner = mapState.Items.Find(i => i.Def != null && i.Def.Id == 30001);
        if (inner == null) inner = mapState.Place(Zone.Floor, 0, 0, 30001);
        inner.Zone = Zone.Bag; inner.Parent = trashBag.Id;
        trashBag.Zone = Zone.Trash;
        var removed = mapState.ClearTrash();
        Check(removed >= 2 && !mapState.Items.Contains(trashBag) && !mapState.Items.Contains(inner),
              "垃圾桶过夜：容器与其内部物品一并永久移除，不留孤儿");

        // ★ 18 篇存档系统（SY-03，第五版）
        SelfTestSave(scr, st, Check);

        // ★ 15 篇夜晚行动（SY-19，第五版）：小队／雇佣／地点／事件产出／小队背包／存档
        SelfTestNight(Check);
        // ★ 2026-12-21：全部格子区单格像素统一为 26px——夜晚底部小队背包不再按行数缩小（6×9 时滚轮上下滚动）
        SelfTestNightGridUi(scr, st, Check);

        // ★ 11 篇 人物与好感度（SY-08，第 0／1 阶段）：条件／效果串、常客回访池、对话运行器（鸦线）、存档
        SelfTestStory(scr, st, Check);
        // ★ 16 篇第二版 派系与声望：小数声望、节点效果、放过/举报、价格、item_effect
        SelfTestFaction(scr, st, Check);
        // ★ 13 篇第三版 熟练度与升级：成长线表／价值折算／封顶／升级购买／交付／存档往返／状态页／item_effect
        SelfTestGrowth(scr, st, Check);
        // ★ 17 篇 环境状态：表／固定与随机排期／互斥与上限／冷却／价格④／权重／日历／存档
        SelfTestEnv(scr, st, Check);

        Debug.Log($"[自测] 结果：PASS {pass} · FAIL {fail}");
        return fail;
    }

    /// <summary>
    /// 2026-12-21 验收：夜晚《探险进行中》底部小队背包格径恒等于全游戏统一格径（26px），
    /// 6×9 满编队伍时可视 5 行（138px）、其余行靠滚轮滚动，不再把格子缩到 13px。
    /// </summary>
    static void SelfTestNightGridUi(CounterScreen scr, DemoState st, System.Action<bool, string> Check)
    {
        st.GameOver = false;
        st.Day = 15;
        st.Cash = 5000;
        st.Opened = false;
        st.NightStage = 0;
        st.ExploredTonight = 0;
        st.Run = null;
        st.Items.RemoveAll(i => i != null && i.Zone == Zone.ExpeditionTemp);
        st.HiredExplorers = new List<HiredExplorer>
        {
            new HiredExplorer { ExplorerId = 70019, ExpireDay = st.Day + 7 },
            new HiredExplorer { ExplorerId = 70020, ExpireDay = st.Day + 7 },
            new HiredExplorer { ExplorerId = 70021, ExpireDay = st.Day + 7 },
            new HiredExplorer { ExplorerId = 70022, ExpireDay = st.Day + 7 },
        };
        st.SquadExplorerIds = new List<int> { 70019, 70020, 70021, 70022 };
        st.HireWindowIds = new List<int>();
        st.ExpeditionCount = 100;
        ExpeditionEngine.EnterNightAction(st);
        scr.EnterGameForTest();          // SelfTestSave 之后可能停在标题层：先回到游戏画面
        var opened = scr.NightOpenEntry();
        var went = opened && scr.PressButton("night-main");
        Check(went && scr.NightExploreOpenNow && scr.NightBagRowsNow == 8
              && Mathf.Approximately(scr.NightBagCellPxNow, CounterScreen.GridCell)
              && Mathf.Approximately(scr.NightBagViewHNow, 138f) && scr.NightBagMaxScrollNow > 0f,
              $"夜晚底部小队背包 10×8：格子仍为 {scr.NightBagCellPxNow}px（＝全游戏统一 {CounterScreen.GridCell}px）、可视 5 行（{scr.NightBagViewHNow}px）、可滚动（max={scr.NightBagMaxScrollNow}）");
        scr.NightScrollAt(new Vector2(860f, 960f), -3f);
        Check(scr.NightBagScrollNow > 0f && scr.NightBagScrollNow <= scr.NightBagMaxScrollNow + 0.01f,
              $"夜晚底部小队背包滚轮：滚到 {scr.NightBagScrollNow}px（上限 {scr.NightBagMaxScrollNow}px）后仍保持 26px 格径");
    }

    /// <summary>
    /// 05 篇《招牌与展示》的自测：**卖家客池／买家客池／随机散客池分开算**、阈值换档、两个上限截断。
    /// 每段用一份**干净的店**（清掉种子货），只摆这一段要验的东西；抽取走 `DemoState.BeginDay`（＝【开业】那一刻）。
    /// </summary>
    static void SelfTestPools(System.Action<bool, string> Check)
    {
        DemoState Fresh(int day)
        {
            var s = DemoState.CreateDemo();
            s.Items.Clear();                 // 干净的店：种子货会干扰"空柜"与分类展示值
            s.Day = day;
            return s;
        }
        int CountWhere(List<Game.Data.Event> list, System.Func<Game.Data.Event, bool> f)
        {
            var n = 0;
            foreach (var e in list) if (f(e)) n++;
            return n;
        }
        System.Func<Game.Data.Event, bool> IsSeller = e
            => e.Source == "feature" && (e.TradeKind == "sell" || e.TradeKind == "both");
        System.Func<Game.Data.Event, bool> IsBuyer = e
            => e.Source == "feature" && (e.TradeKind == "buy" || e.TradeKind == "both");
        string IdsOf(List<Game.Data.Event> list, System.Func<Game.Data.Event, bool> f)
        {
            var parts = new List<string>();
            foreach (var e in list) if (f(e)) parts.Add(e.Id.ToString());
            return string.Join(",", parts);
        }

        // ---- 表：招牌是物品、效果行读 `attract_seller`（05 篇《item 的两个取值》《item_effect》）----
        var sign = Tables.Item(30016);
        Check(sign != null && sign.Kind == "signboard"
              && sign.SlotKinds != null && sign.SlotKinds.Contains("signboard"),
              "表：收购招牌是物品（`item.kind = signboard`、`slot_kinds` 含 `signboard`）");
        var signEff = Tables.EffectsOf(30016);
        Check(signEff.Exists(x => x.UseKind == "place" && x.EffectType == "attract_seller"
                                  && (x.EffectParams ?? "").Contains("kind=material")
                                  && (x.EffectParams ?? "").Contains("count=1")),
              "表：招牌效果行＝`use_kind=place` ＋ `effect_type=attract_seller` ＋ `kind=material;count=1`");
        Check(Tables.LevelFor(1).SellerMax == 1 && Tables.LevelFor(1).BuyerMax == 1
              && Tables.LevelFor(15).SellerMax == 4 && Tables.LevelFor(15).BuyerMax == 4,
              "表：`level.seller_max`／`buyer_max` 按等级 1/1 · 2/2 · 3/3 · 4/4（05 篇《数值需求整理》第 3 条）");
        Check(Scheduler.DisplayCountCap(0) == 0 && Scheduler.DisplayCountCap(100) == 1
              && Scheduler.DisplayCountCap(400) == 2 && Scheduler.DisplayCountCap(900) == 3,
              "表：`global.display_count_cap` 把总展示值翻译成件数（0 值→0、1–299→1、300–699→2、700+→3）");

        // ---- ① 招牌收两类，只有对得上的卖家进池 ----
        var st1 = Fresh(4);                                  // 4 天＝等级 2：seller_max 2
        st1.PlaceSignboard(0, 30016);                        // 材料招牌（kind=material）
        st1.PlaceSignboard(1, 30017);                        // 魔法宝物招牌（tags=magic）
        st1.BeginDay();
        var seller1 = CountWhere(st1.Today, IsSeller);
        Check(seller1 == 2, $"两块招牌各招 1 位卖家客（实际 {seller1} 位）");
        Check(st1.Today.Exists(e => e.Id == 61009) && st1.Today.Exists(e => e.Id == 61010),
              "招牌收两类：材料招牌招来 61009（货是 material）、魔法招牌招来 61010（货带 magic 标签）");
        Check(!st1.Today.Exists(e => e.Id == 61011),
              "只带工具（tool）的卖家 61011 两块招牌都不收 → **不进池**");

        // ---- ② 每块招牌按 `count`（默认 1）招，两位招牌最多 2 位 ----
        var st2 = Fresh(4);
        st2.PlaceSignboard(0, 30016);                        // 只挂材料招牌；材料卖家有 2 条（61009／61012）
        st2.BeginDay();
        var seller2 = CountWhere(st2.Today, IsSeller);
        Check(seller2 == 1, $"`count=1`：一块材料招牌只招 1 位，候选有 2 条也只要 1 位（实际 {seller2} 位）");
        Check(!st2.Today.Exists(e => e.Id == 61010 || e.Id == 61011), "没被这块招牌收的类（魔法／工具）一位都不来");
        Check(seller1 <= 2, "两块招牌（各 count=1）最多 2 位卖家客");

        // ---- ③ 空柜 → 买家客 0 位 ----
        var st3 = Fresh(4);
        st3.BeginDay();
        Check(st3.DisplayTotalValue() == 0 && CountWhere(st3.Today, IsBuyer) == 0,
              "空柜：总展示值 0 → 买家客 0 位（买家池不进抽）");

        // ---- ④ 一类展示值到 300 换一档、到 600 换二档（低档不再出现）----
        var st4 = Fresh(4);
        st4.Place(Zone.Display, 0, 0, 30006);                // 宝石 price_base 120 ×3 → 宝物类 360
        st4.Place(Zone.Display, 2, 0, 30006);
        st4.Place(Zone.Display, 4, 0, 30006);
        st4.BeginDay();
        Check(st4.DisplayTotalValue() == 360 && st4.Today.Exists(e => e.Id == 61020),
              "宝物类展示值 360 → 换成一档事件 61020（阈值 300）");
        Check(!st4.Today.Exists(e => e.Id == 61021 || e.Id == 61022), "只有一档时，高档事件还没进池");
        st4.Place(Zone.Display, 6, 0, 30006);                // 720 → 二档
        st4.Place(Zone.Display, 8, 0, 30006);
        st4.Place(Zone.Display, 0, 2, 30006);
        st4.BeginDay();
        Check(st4.DisplayTotalValue() == 720 && st4.Today.Exists(e => e.Id == 61021)
              && !st4.Today.Exists(e => e.Id == 61020),
              "宝物类展示值 720 → 换成二档 61021，**一档 61020 不再出现**（低档被取代）");
        for (var gi = 0; gi < 6; gi++) st4.Place(Zone.Display, (gi % 5) * 2, 2 + (gi / 5) * 2, 30006); // 1440 → 三档
        st4.BeginDay();
        Check(st4.DisplayTotalValue() == 1440 && st4.Today.Exists(e => e.Id == 61022)
              && !st4.Today.Exists(e => e.Id == 61021),
              "宝物类展示值 1440 → 换成三档 61022，二档不再出现");

        // ---- ⑤ 每类只出 1 位 ----
        var st5 = Fresh(4);
        for (var gi = 0; gi < 6; gi++) st5.Place(Zone.Display, (gi % 5) * 2, (gi / 5) * 2, 30006);  // 宝物 720
        for (var si = 0; si < 8; si++) st5.Place(Zone.Display, si, 4, 30008);                       // 成品 672
        st5.BeginDay();
        var buyer5 = CountWhere(st5.Today, IsBuyer);
        Check(st5.DisplayTotalValue() == 1392 && buyer5 == 2,
              $"成品 672 ＋ 宝物 720 → 两类各来 1 位买家客（实际 {buyer5} 位）");
        Check(st5.Today.Exists(e => e.Id == 61024) && st5.Today.Exists(e => e.Id == 61021),
              "两类各自换到自己那一档：成品 61024（二档）、宝物 61021（二档）");
        Check(CountWhere(st5.Today, e => IsBuyer(e) && e.WantKind == "treasure") == 1,
              "同一类只来 1 位（宝物摆两件也不来第二位）");

        // ---- ⑥ `level.buyer_max` 截断生效（1 级＝1 位）----
        var st6 = Fresh(1);
        st6.Place(Zone.Display, 0, 0, 30006);
        st6.Place(Zone.Display, 2, 0, 30006);
        st6.Place(Zone.Display, 0, 2, 30008);
        st6.Place(Zone.Display, 2, 2, 30008);
        st6.BeginDay();
        Check(CountWhere(st6.Today, IsBuyer) == 1,
              "`level.buyer_max`＝1（1 级）：两类都达标，件数取三者最小 → 只来 1 位买家客");
        var st8 = Fresh(1);
        st8.PlaceSignboard(0, 30016);
        st8.PlaceSignboard(1, 30017);
        st8.BeginDay();
        Check(CountWhere(st8.Today, IsSeller) == 1,
              "`level.seller_max`＝1（1 级）：两块招牌招来的 2 位被截断成 1 位");

        // ---- ⑦ 随机散客不被招牌／展示值影响 ----
        var st7a = Fresh(1);                                 // 1 级散客 3/3 固定 3 位
        st7a.BeginDay();
        var randomBase = IdsOf(st7a.Today, e => e.Source == "random");
        var st7b = Fresh(1);
        st7b.PlaceSignboard(0, 30016);                       // 招牌招卖家（演员 21005／21007）
        st7b.Place(Zone.Display, 0, 0, 30006);               // 展示柜招买家（演员 21008）：3 颗宝石 360
        st7b.Place(Zone.Display, 2, 0, 30006);
        st7b.Place(Zone.Display, 4, 0, 30006);
        st7b.BeginDay();
        var randomAfter = IdsOf(st7b.Today, e => e.Source == "random");
        Check(randomBase == randomAfter,
              $"随机散客不读招牌、不读展示值：同一份种子的散客名单不变（{randomBase} → {randomAfter}）");
        Check(CountWhere(st7b.Today, IsSeller) == 1 && CountWhere(st7b.Today, IsBuyer) == 1,
              "同一家店里：卖家客按招牌来 1 位、买家客按展示值来 1 位，与散客各占各的名额");
    }

    /// <summary>
    /// 05 篇《界面 - 左墙的招牌位》《界面状态规则》的自测：走**界面入口**（`BeginDrag`／`DropAt`／`CtrlMove`）
    /// 验一遍——版面算式、挂到空位、同款拒收、替换回主物品栏、Ctrl 取下、开业后当天判定不变。
    /// 用前面那条链跑完的那家店（招牌从主物品栏拖进招牌位，都读 `ui_layout`／`ui_theme` 的画法）。
    /// </summary>
    static void SelfTestSignboardUi(CounterScreen scr, DemoState st, System.Action<bool, string> Check)
    {
        // ① 版面：`ui_layout` 的 signboard 行与算式（4×2 格 ＝ 2 个位 · 每位 2×2 的招牌）
        UiLayout row = null;
        Tables.Layout.TryGetValue("signboard", out row);
        var geoOk = row != null
                    && row.W == row.Cols * row.Cell + (row.Cols - 1) * row.Gap
                    && row.H == row.Rows * row.Cell + (row.Rows - 1) * row.Gap;
        Check(geoOk && row.X == 660 && row.Y == 66 && row.W == 110 && row.H == 54
              && row.Cols == 4 && row.Rows == 2 && row.Cell == 26 && row.Gap == 2
              && row.Scene == Tables.SceneShop,
              "版面：`ui_layout.signboard` ＝ 660 · 66 ／ 110 × 54（4×2 格，v6 窗内左上悬挂木牌低位）；" +
              "w=cols*cell+(cols-1)*gap=4*26+3*2=110、h=rows*cell+(rows-1)*gap=2*26+1*2=54 —— 现在 " +
              (row == null ? "**缺这一行**" : $"{row.X}·{row.Y}／{row.W}×{row.H}（{row.Cols}×{row.Rows}、格 {row.Cell}）"));

        // ② 招牌本身改成 2×2，且首日主物品栏里就有两块（本人的验收前提）
        var d16 = Tables.Item(30016);
        var d17 = Tables.Item(30017);
        Check(d16 != null && d17 != null && d16.Size == "2x2" && d17.Size == "2x2",
              $"表：招牌物品尺寸改成 2×2（30016＝{(d16 == null ? "缺" : d16.Size)}、30017＝{(d17 == null ? "缺" : d17.Size)}）");
        var dayStartBoards = st.Items.FindAll(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Kind == "signboard");
        Check(dayStartBoards.Count >= 2,
              $"首日：主物品栏里就有收购招牌，玩家开局拿得到（现在 {dayStartBoards.Count} 块）");

        // ③ 招牌位是**普通格子区**（在 Zones.All 里，尺寸 4×2），占位走通用逻辑
        Check(System.Array.IndexOf(Zones.All, Zone.Signboard) >= 0 && scr.SignboardZoneCells == 8,
              $"招牌位进 `Zones.All`／`ZoneMap`：4 列 × 2 行 ＝ 8 格，走通用占位（现在 {scr.SignboardZoneCells} 格）");

        // ④ 挂第 1 块：主物品栏的 30016 拖到左上角那格
        var b1 = scr.PlaceInMainInventory(30016);
        var b2 = scr.PlaceInMainInventory(30017);
        Check(b1 != null && b2 != null, "自测准备：两块招牌（30016／30017）在店铺主物品栏里");
        if (b1 == null || b2 == null) return;

        scr.BeginDrag(b1);
        scr.DragTo(scr.CellScreenPoint(Zone.Signboard, 0, 0));
        scr.DropAt(scr.CellScreenPoint(Zone.Signboard, 0, 0));
        var h0 = st.Signboards().Find(x => x.Col == 0);
        Check(h0 != null && h0.Def != null && h0.Def.Id == 30016 && h0.W == 2 && h0.H == 2,
              $"挂上：招牌拖到招牌位放开 → 左上角那块格子被占住（现在 {(h0 == null ? "空" : h0.Name + " · " + h0.W + "×" + h0.H)}）");
        Check(string.IsNullOrEmpty(scr.LastDropReason), $"挂上：不报错（现在 {scr.LastDropReason ?? "—"}）");

        // ⑤ 挂第 2 块：右侧那两列插进去 —— 4×2 恰好两块 2×2（"最多两块"由容量自然成立）
        scr.BeginDrag(b2);
        scr.DropAt(scr.CellScreenPoint(Zone.Signboard, 2, 0));
        var h2 = st.Signboards().Find(x => x.Col == 2);
        Check(h2 != null && h2.Def != null && h2.Def.Id == 30017,
              $"挂上第 2 块：4×2 的招牌位里并排两块（现在 {(h2 == null ? "空" : h2.Name)}）");
        Check(st.Signboards().Count == 2 && h0.Col + h0.W == 2 && h2.Col + h2.W == 4,
              $"容量：两块 2×2 正好铺满 4×2（总数 {st.Signboards().Count}）");

        // ⑥ 同款只挂一块：容量拦不住同款，这条是单独判定（第二次拖同款进来要拒收 ＋ 飘字）
        var dup = scr.PlaceInMainInventory(30016);
        scr.BeginDrag(dup);
        scr.DropAt(scr.CellScreenPoint(Zone.Signboard, 0, 0));
        Check(st.Signboards().Count == 2 && st.Signboards().FindAll(x => x.Def != null && x.Def.Id == 30016).Count == 1,
              "同款：墙上仍只有一块 30016（第二块被拒收）");
        Check(scr.LastDropReason == "同款招牌只挂一块" && scr.ToastNow == "同款招牌只挂一块",
              $"同款：飘字「同款招牌只挂一块」（现在＝{scr.ToastNow}）");
        if (dup != null) { st.Items.Remove(dup); scr.Refresh(); }

        // ⑦ 不是招牌的东西拖上来 → 拒收（招牌位只挂收购招牌）
        var notSign = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Kind != "signboard");
        if (notSign != null)
        {
            scr.BeginDrag(notSign);
            scr.DropAt(scr.CellScreenPoint(Zone.Signboard, 0, 0));
            Check(st.Signboards().Count == 2 && scr.LastDropReason == "招牌位只挂收购招牌",
                  $"非招牌物品拖到招牌位：整次不生效 ＋ 飘字（现在 {scr.LastDropReason ?? "—"}）");
        }

        // ⑧ Ctrl＋左键取下：回店铺主物品栏（去处表读 02 篇《快捷移动规则》）
        var okCtrl = scr.CtrlMove(h2);
        Check(okCtrl && st.Signboards().Count == 1 && h2.Zone == Zone.Floor,
              "取下：Ctrl＋左键 → 招牌回店铺主物品栏，墙上剩一块");

        // ⑨ 开业后：角上写「已锁定」；营业中挂／取都照做，但**当天判定不变**
        scr.BeginDrag(b2);
        scr.DropAt(scr.CellScreenPoint(Zone.Signboard, 2, 0));
        if (!st.Opened) scr.ClickShop();
        Check(st.Opened && scr.SignboardLockedLabels == 1,
              $"开业后：招牌位角上写「已锁定」（现在 {scr.SignboardLockedLabels} 处）");

        string SellerIds()
        {
            var list = new List<string>();
            foreach (var e in st.Today)
                if (e.Source == "feature" && (e.TradeKind == "sell" || e.TradeKind == "both"))
                    list.Add(e.Id.ToString());
            return string.Join(",", list);
        }
        var sellersAtOpen = SellerIds();
        scr.CtrlMove(h0);                                              // 营业中把 30016 取下来
        Check(st.Signboards().Count == 1,
              "营业中：取下照做（墙上立刻少一块，05 篇《界面状态规则》）");
        Check(SellerIds() == sellersAtOpen,
              $"营业中改动**不改当天**：今天的卖家池还是开业那一刻抽的（{sellersAtOpen} → {SellerIds()}）");
        Check(h0.Zone == Zone.Floor, "营业中取下：招牌回店铺主物品栏");

        // ⑩ 详情卡：写明收哪几类、招几位，且**不出现 `kind=` 这种字段名**
        var tip = scr.TipText(b2);
        var tipLines = tip.Split('\n');
        Check(tip.Contains("收购") && tip.Contains("魔法") && !tip.Contains("kind="),
              $"详情卡：写成「收购 魔法 · 每块招 1 位」这种中文（现在末行＝{tipLines[tipLines.Length - 1]}）");
    }

    /// <summary>
    /// 2026-12-12 新口径的自测：`item_kind` 12 行（含 `color`）、`tag_color` 删 medicine／tool、
    /// 详情卡类型/标签同时带色、阈值 0 的买家吸引客（柜里有就进池／没摆不进）、卖家到来台词。
    /// </summary>
    static void SelfTestNewCaliber(CounterScreen scr, DemoState st, System.Action<bool, string> Check)
    {
        // ① 类型字典：12 行、删了 product／certificate、每件物品的 kind 都在表里
        var missing = new List<string>();
        foreach (var it in Tables.Items.Values)
            if (it != null && !string.IsNullOrEmpty(it.Kind) && !Tables.ItemKinds.ContainsKey(it.Kind)) missing.Add(it.Kind);
        Check(Tables.ItemKinds.Count == 14 && !Tables.ItemKinds.ContainsKey("product")
              && !Tables.ItemKinds.ContainsKey("certificate") && !Tables.ItemKinds.ContainsKey("station")
              && Tables.ItemKinds.ContainsKey("machine") && Tables.ItemKinds.ContainsKey("food")
              && Tables.ItemKinds.ContainsKey("rune") && missing.Count == 0,
              $"表：`item_kind` 14 行（功能台→机械；新增食物 34013／符文 34014），物品 kind 全在表里（缺 {missing.Count}）");
        Check(Tables.Item(30001).Kind == "medicine" && Tables.Item(30008).Kind == "equip" && Tables.Item(30015).Kind == "equip",
              "表：醒神药水 → medicine；长剑／皮甲 → equip（tags 未动）");
        Check(!string.IsNullOrEmpty(Tables.ItemKinds["medicine"].Color) && !string.IsNullOrEmpty(Tables.ItemKinds["storage"].Color),
              "表：`item_kind` 新增 `color` 列（药品 " + Tables.ItemKinds["medicine"].Color +
              " · 储藏区 " + Tables.ItemKinds["storage"].Color + "）");

        // ② 标签表：medicine／tool 已删（它们升成 kind 了）
        Check(!Tables.TagColors.ContainsKey("medicine") && !Tables.TagColors.ContainsKey("tool") && Tables.TagColors.Count == 8
              && Tables.TagColors.ContainsKey("liquid") && Tables.TagColors.ContainsKey("fire") && Tables.TagColors.ContainsKey("nutrient"),
              $"表：`tag_color` 删掉 medicine／tool、新增 liquid／fire／nutrient（现在 {Tables.TagColors.Count} 行）");

        // ③ 详情卡：类型带 kind 色、标签带 tag 色，同时显示，且不留英文原值
        var inst = st.Items.Find(i => i.Def != null && i.Def.Id == 30013);
        if (inst == null) inst = st.Place(Zone.Floor, 0, 0, 30013);
        scr.Refresh();
        var tip = scr.TipText(inst);
        Check(tip.Contains("<color=" + Tables.ItemKinds["treasure"].Color + ">宝物</color>")
              && tip.Contains("<color=" + Tables.TagColorOf("magic").Color + ">魔法</color>")
              && !tip.Contains("treasure") && !tip.Contains("magic"),
              "详情卡：类型「宝物」＋标签「魔法」同时显示、各带表里的色，无英文原值（现在＝" + tip.Replace("\n", " ／ ") + "）");

        // ④ 卖家到来台词：模板在 dialogue 表，类型名读 item_kind.cn／tag_color.cn
        st.PlaceSignboard(0, 30016);                     // 挂材料招牌，让 61009 的话说得出来
        var lines = scr.ArriveLines(Tables.Events[61009]);
        Check(Tables.Dialogues.Count >= 3 && lines.Count == 2 && lines[0].Contains("你店里收")
              && lines[0].Contains(Tables.ItemKinds["material"].Cn) && lines[1].Contains("兽皮"),
              "台词：61009 开场＝「" + (lines.Count > 0 ? lines[0] : "空") + "」（类型名读表）");
        var magicLines = scr.ArriveLines(Tables.Events[61010]);
        Check(magicLines.Count > 0 && magicLines[0].Contains("你店里收")
              && magicLines[0].Contains(Tables.TagColors["magic"].Cn),
              "台词：魔法招牌那句＝「" + (magicLines.Count > 0 ? magicLines[0] : "空") + "」（tag_color.cn）");

        // ⑤ 阈值 0 的买家：柜里有对应货就进池、没摆就不进
        DemoState Fresh(int day)
        {
            var s = DemoState.CreateDemo();
            s.Items.Clear();
            s.Day = day;
            return s;
        }
        var sWeapon = Fresh(4);
        sWeapon.Place(Zone.Display, 0, 0, 30008);        // 长剑：equip ＋ weapon
        sWeapon.BeginDay();
        Check(sWeapon.Today.Exists(e => e.Id == 61026),
              "阈值 0·武器：柜里摆长剑（weapon）→ 武器买家 61026 进池（不看展示值）");
        var sMat = Fresh(4);
        sMat.Place(Zone.Display, 0, 0, 30004);           // 兽皮：material
        sMat.BeginDay();
        Check(sMat.Today.Exists(e => e.Id == 61027),
              "阈值 0·材料：柜里摆兽皮（kind=material）→ 材料买家 61027 进池");
        var sMed = Fresh(4);
        sMed.Place(Zone.Display, 0, 0, 30001);           // 醒神药水：medicine
        sMed.BeginDay();
        Check(sMed.Today.Exists(e => e.Id == 61028),
              "阈值 0·药品：柜里摆醒神药水（kind=medicine）→ 药品买家 61028 进池");
        var sEmpty = Fresh(4);
        sEmpty.BeginDay();
        Check(!sEmpty.Today.Exists(e => e.Id == 61026 || e.Id == 61027 || e.Id == 61028),
              "阈值 0：空柜时三位都不来（总展示值档位＝0 拦住）");
        Check(!sMat.Today.Exists(e => e.Id == 61026 || e.Id == 61028),
              "阈值 0：柜里只有材料时，武器／药品买家都不进池（期望要对上）");
    }

    /// <summary>
    /// 2026-12-12 的两条验收：① `Shift＋单击` ＝ 送到展示柜（任意区域都能送）；② 招牌位 ↔ 所有能放物品的区域双向可放，
    /// 但**只有挂在招牌位才算数**（丢在台面/主物品栏时卖家池读不到它）。
    /// </summary>
    static void SelfTestShiftAndSignboardMoves(CounterScreen scr, DemoState st, System.Action<bool, string> Check)
    {
        // 先清空招牌位（前面那一段可能已经挂着东西），免得"同款只挂一块"挡住本段的搬动
        st.Items.RemoveAll(i => i.Zone == Zone.Signboard);
        scr.Refresh();
        // ① Shift：主物品栏 → 展示柜 → 再 Shift 取出（去处同 Alt＝交易柜台）
        var thing = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Def.Kind != "signboard"
                                       && i.Def.Kind != "bag" && i.Def.Kind != "storage");
        var shiftTarget = Zone.Floor;
        if (thing != null)
        {
            var id = thing.Id;
            var ok = scr.ShiftToDisplay(thing);
            Check(ok && thing.Zone == Zone.Display && st.Items.Find(x => x.Id == id && x.Zone == Zone.Floor) == null,
                  $"Shift＋单击：主物品栏的 {thing.Name} 进展示柜（Zone={thing.Zone}，主物品栏里已消失）");
            var back = scr.ShiftToDisplay(thing);
            shiftTarget = thing.Zone;
            Check(back && thing.Zone == Zone.Counter,
                  $"Shift＋单击（同一件再按一次）：从展示柜取出 → 交易柜台（Alt 的固定去处，现在 Zone={thing.Zone}）");
        }
        // ④ Alt 与 Shift 的去处在同一条规则上
        var altItem = st.Place(Zone.Floor, 0, 0, 30014);
        scr.Refresh();
        scr.QuickMove(altItem);
        Check(altItem.Zone == Zone.Counter && shiftTarget == Zone.Counter,
              $"Alt 与 Shift 同一去处：非台面物品都去交易柜台（Alt→{altItem.Zone}／Shift→{shiftTarget}）");
        // ③ 展示柜满了 → Shift 送不进去：弹回原区 ＋ 飘字
        for (var fi = 0; fi < 30; fi++) st.Place(Zone.Display, fi % 10, (fi / 10) * 2, 30014);
        scr.Refresh();
        var fullItem = st.Place(Zone.Floor, 22, 9, 30014);
        scr.Refresh();
        var okFull = scr.ShiftToDisplay(fullItem);
        Check(!okFull && fullItem.Zone == Zone.Floor && !string.IsNullOrEmpty(scr.LastDropReason),
              $"展示柜满：Shift 送不进去 → 留在主物品栏 ＋ 飘字（现在＝{scr.LastDropReason}）");
        st.Items.RemoveAll(x => x.Zone == Zone.Display && x.Def != null && x.Def.Id == 30014);
        scr.Refresh();
        // ② 不在展示柜里的货也一样：交易柜台上的东西 Shift＋单击 → 展示柜
        var onCounter = st.Place(Zone.Counter, 20, 3, 30014);      // 空瓶 1×2
        scr.Refresh();
        var ok2 = scr.ShiftToDisplay(onCounter);
        Check(ok2 && onCounter.Zone == Zone.Display,
              "Shift＋单击：商品从交易柜台也能直接送进展示柜（不只从主物品栏）");

        // ③ 招牌从**交易柜台**拖上招牌位 → 挂上
        var boardC = st.Place(Zone.Counter, 0, 0, 30016);
        scr.Refresh();
        scr.BeginDrag(boardC);
        scr.DropAt(scr.CellScreenPoint(Zone.Signboard, 0, 0));
        Check(boardC.Zone == Zone.Signboard && st.Signboards().Exists(x => x.Id == boardC.Id),
              "招牌：从**交易柜台**拖到招牌位 → 挂上（原来只许从主物品栏上来）");

        // ④ 从招牌位取下：slot_kinds 只允许回主物品栏；交易柜台不是招牌的合法落点
        scr.BeginDrag(boardC);
        scr.DropAt(scr.CellScreenPoint(Zone.Counter, 2, 0));
        Check(boardC.Zone == Zone.Signboard, "招牌：从招牌位拖到**交易柜台** → 被 slot_kinds 拒收，仍在招牌位");
        var tookDown = scr.CtrlMove(boardC);
        Check(tookDown && boardC.Zone == Zone.Floor, "招牌：从招牌位取下 → 回主物品栏");
        Check(!st.Signboards().Exists(x => x.Id == boardC.Id), "招牌：取下后不再参与招牌位抽取");
        var stPool = DemoState.CreateDemo();
        stPool.Items.Clear();
        stPool.Day = 4;
        stPool.Place(Zone.Counter, 0, 0, 30016);                    // 招牌丢在台面上，不在招牌位
        stPool.BeginDay();
        var selled = 0;
        foreach (var e in stPool.Today)
            if (e.Source == "feature" && (e.TradeKind == "sell" || e.TradeKind == "both")) selled++;
        Check(selled == 0, $"招牌丢在交易柜台上时卖家池读不到它（今天卖家客 {selled} 位）——只有挂在招牌位才生效");

        // ⑤ 从展示柜拖上招牌位也成立
        var boardD = st.Place(Zone.Display, 4, 4, 30017);
        scr.Refresh();
        scr.BeginDrag(boardD);
        scr.DropAt(scr.CellScreenPoint(Zone.Signboard, 2, 0));
        Check(boardD.Zone == Zone.Signboard, "招牌：从**展示柜**拖到招牌位也挂得上（双向可放）");
    }

    static Canvas BuildCanvas()    {
        // 事件系统（按钮要点得动）
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // 缩放：按 ui_theme 的基准分辨率等比铺满——**文档里的坐标就是这里的坐标**
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSkin.Stage;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }
}
