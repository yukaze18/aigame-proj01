using System.Collections;
using System.Collections.Generic;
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
///   <c>DeepSpacePawnshop.exe -screenshot "G:/…/shot.png" -quitAfterShot</c>
///   —— 建完界面后截一张图再退出，用来在没有人盯屏幕时验证"画面到底画出来了没有"。
/// </summary>
public class AppBootstrap : MonoBehaviour
{
    public bool LogTableSummary = true;

    void Awake()
    {
        Application.targetFrameRate = 60;
    }

    IEnumerator Start()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Tables.LoadAll();                                  // 1) 读表（xlsx → JSON → POCO）
        var state = DemoState.CreateDemo();                // 2) 建状态（现在用表里的种子货）
        var canvas = BuildCanvas();                        // 3) 代码生成界面
        var screen = CounterScreen.Build(canvas.transform, state);
        var input = canvas.gameObject.AddComponent<CounterInput>();
        input.Init(screen, canvas);                        // 4) 接上操作（长按拖 / Alt / Q·E）
        watch.Stop();
        Debug.Log($"[AppBootstrap] 就绪：{watch.ElapsedMilliseconds} ms（表 → 状态 → 界面）");

        var args = System.Environment.GetCommandLineArgs();

        // 自测：命令行传 -selftest → 把这条买卖链跑一遍并打印 PASS/FAIL（无窗口也能跑）
        if (System.Array.IndexOf(args, "-selftest") >= 0)
        {
            SelfTest(screen, state);
            yield return null;
#if !UNITY_EDITOR
            Application.Quit(0);
            yield return new WaitForSeconds(2f);
            System.Diagnostics.Process.GetCurrentProcess().Kill();
#endif
            yield break;
        }
        // 出"有货"的示意图用：-stageDemo 先把两件货摆上台面（这样截图里能看见面板清单）
        if (System.Array.IndexOf(args, "-stageDemo") >= 0)
        {
            screen.ClickShop();
            foreach (var it in state.Items)
                if (it.Zone == Zone.Floor && it.Def != null && (it.Name.Contains("药水") || it.Name.Contains("匕首")))
                    screen.QuickMove(it);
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
    static void SelfTest(CounterScreen scr, DemoState st)
    {
        int pass = 0, fail = 0;
        void Check(bool ok, string what)
        {
            if (ok) { pass++; Debug.Log("[自测] PASS " + what); }
            else { fail++; Debug.LogError("[自测] FAIL " + what); }
        }

        // ① 开业／结束营业两道闸门
        Check(scr.ModeNow == CounterScreen.Mode.Closed, "开门前：面板「未开业」");
        Check(scr.LeftCountNow == 1, "开门前（早晨未开业）：剩余客人 = 1，**不是 0**（今天还有 1 位没结束交易）");
        Check(!scr.PortraitVisible, "开业前：客人不在场（立绘不显示）");
        Check(scr.NpcShelfCount == 0, "开业前：NPC 物品柜台是空的");
        scr.ClickShop();
        Check(scr.ModeNow == CounterScreen.Mode.None, "开业后：台面空 →「无可交易」");
        Check(!scr.PortraitVisible, "开业只开门：客人还没来（要手动点【下一位】）");
        Check(scr.LeftCountNow == 1, "开业后客人还没来：剩余客人**仍是 1**（他还没结束交易）");
        Check(scr.NpcShelfCount == 0, "客人没来时：NPC 柜台仍然空着");
        scr.ClickNext();
        Check(scr.PortraitVisible, "点【下一位】：客人上场，立绘出现");
        Check(scr.LeftCountNow == 1, "点【下一位】后：剩余客人 = 1（人在场上，也算在里面）");
        Check(scr.NpcShelfCount == 4, "客人上场：他的货摆上了 NPC 物品柜台（4 件）");
        scr.ClickShop();
        Check(scr.ModeNow != CounterScreen.Mode.Closed, "还有客人没走：结束营业被拦住");

        // ② Alt＋左键上架（买入优先）
        var npcItem = st.Items.Find(i => i.Zone == Zone.Npc);
        scr.QuickMove(npcItem);
        Check(npcItem.Zone == Zone.Counter, "Alt＋左键：客人的货上了台面");
        Check(scr.ModeNow == CounterScreen.Mode.Buy, "买入优先：面板进买入态");
        var buyTotal = scr.TotalNow;
        Check(buyTotal == 70, $"买入态：1 件可结算，总计 {buyTotal} μ（= price_buy 70，**②商店加价不参与买入**）");
        Check(scr.ListText.Contains("旧匕首"), "面板清单：列出了这件货的名称");
        Check(!scr.ListText.Contains("商店默认加价"), "面板清单：买入态**不列**「商店默认加价」（方向不对不写）");

        // ③ 结算（买入）：钱少了、货自动落店铺主物品栏
        var cash0 = st.Cash;
        scr.ClickPrimary();
        Check(npcItem.Zone == Zone.Floor, "结算：买入的货自动落店铺主物品栏");
        Check(st.Cash == cash0 - buyTotal, $"结算：钱 {cash0} → {st.Cash}（扣 {buyTotal}）");

        // ④ 卖出：自己的药水（客人要「药品」）上台面 → 切卖出态 → 结算
        var potion = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("药水"));
        scr.QuickMove(potion);
        Check(potion.Zone == Zone.Counter, "Alt＋左键：自己的货上了台面");
        Check(scr.ModeNow == CounterScreen.Mode.Sell, "台面没有客人的货 → 自动切卖出态");
        var sellTotal = scr.TotalNow;
        var budget0 = st.Budget;
        var cash1 = st.Cash;
        Check(sellTotal == 207, $"卖出态：总计 {sellTotal} μ（= 180 × 1.15）");
        Check(scr.ListText.Contains("市场与商人"), "面板清单：卖出态有来源条「市场与商人」");
        Check(scr.ListText.Contains("基础价格 180 μ"), "面板清单：列出「基础价格 180 μ」");
        Check(scr.ListText.Contains("商店默认加价"), "面板清单：列出「商店默认加价 (+15%)」");
        scr.ClickPrimary();
        Check(st.Cash == cash1 + sellTotal, $"结算：钱 {cash1} → {st.Cash}（收 {sellTotal}）");
        Check(st.Budget == budget0 - Mathf.Min(budget0, sellTotal), $"结算：客人预算 {budget0} → {st.Budget}");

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
        var p1 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("药水"));
        var p2 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("匕首"));
        Check(p1 != null && p2 != null, "主物品栏里有两件可以框选的货（药水＋匕首）");
        if (p1 == null || p2 == null) { Debug.Log("[自测] 结果：PASS " + pass + " · FAIL " + fail); return; }
        var rectA = scr.ItemScreenPoint(p1);
        var rectB = scr.ItemScreenPoint(p2);
        var picked = scr.SelectInRect(new Vector2(rectA.x - 6, rectA.y - 6), new Vector2(rectB.x + 6, rectB.y + 6));
        Check(picked >= 2, $"框选：选中 {picked} 件（≥2）");
        // 整组拖到交易柜台
        scr.BeginDrag(p1);
        Check(scr.DragOffsets == 2, $"整组拖动：带着 {scr.DragOffsets} 件的相对位置");
        scr.DropAt(scr.ZoneCenterScreen(Zone.Counter));
        Check(p1.Zone == Zone.Counter && p2.Zone == Zone.Counter, "整组拖动：两件一起落到台面");
        // 整组拿回
        scr.BeginDrag(p1); scr.DropAt(scr.CellScreenPoint(Zone.Floor, 1, 5));   // 落到已知空格
        Check(p1.Zone == Zone.Floor && p2.Zone == Zone.Floor, "整组拖动：两件一起拿回主物品栏");

        // ⑧ 背包（容器）：双击开内网格 → 往里装一件 → 关掉
        var bag = st.Items.Find(i => i.Def != null && !string.IsNullOrEmpty(i.Def.InnerGrid));
        Check(bag != null, "主物品栏里有容器物品（旅行背包）");
        Check(scr.ToggleBagFor(bag) && scr.BagOpen, "双击背包：打开内网格");
        Check(scr.BagCells == 9, $"内网格格数 = {scr.BagCells}（3×3）");
        var into = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("银锭"));
        scr.BeginDrag(into);
        scr.DropAt(scr.ZoneCenterScreen(Zone.Bag));
        Check(into.Zone == Zone.Bag, "物品能装进背包");
        // 从背包拿出来
        scr.BeginDrag(into);
        scr.DropAt(scr.ZoneCenterScreen(Zone.Floor));
        Check(into.Zone == Zone.Floor, "物品能从背包拿出来");
        scr.ToggleBagFor(bag);
        Check(!scr.BagOpen, "再双击：背包内网格关掉");

        // ⑨ 旋转：Q／E 换朝向
        var rot = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("匕首"));
        var wBefore = rot.W; var hBefore = rot.H;
        scr.SetSelected(new List<ItemInstance> { rot });
        scr.RotateSelected();
        Check(rot.W == hBefore && rot.H == wBefore, $"旋转：{wBefore}×{hBefore} → {rot.W}×{rot.H}");
        scr.RotateSelected();

        // ⑩ 对话／睡袋：接上了（与原型一致：先只回话）
        Check(scr.HasButton("btn-dialog") && scr.HasButton("sleep"), "对话 与 睡袋 按钮都在");

        // ⑪ 面板开关（查真的存在与可见，不只是标志位）
        Check(scr.HasButton("tp-close"), "面板右上角有 ✕ 按钮");
        Check(scr.HasButton("tp-open"), "柜台右侧有【交易详情】按钮");
        scr.TogglePanel(false);
        Check(!scr.PanelOpen && !scr.PanelVisible && scr.OpenButtonVisible, "收起后：面板隐藏、【交易详情】出现");
        scr.TogglePanel(true);
        Check(scr.PanelOpen && scr.PanelVisible && !scr.OpenButtonVisible, "重开后面板可见、入口隐藏");

        // ⑦ 赶走 → 台面清空 → 可以结束营业
        scr.ClickLeave();
        Check(scr.LeftCountNow == 0, "赶走后：剩余客人归 0（这位已结束交易）");
        Check(hide.Zone == hide.Origin || hide.Zone == Zone.Floor, "离场：台面上的货退回原处");
        scr.ClickShop();
        Check(scr.ModeNow == CounterScreen.Mode.Closed, "客人走完：能结束营业（回到未开业）");

        // ⑫ 自动开合 / 离场隐藏立绘 / 成交台词与交易记录（照 01 篇）
        scr.ClickSleep();                                   // 新的一天：把名单重新装上（调度篇没接前的权宜）
        scr.ClickShop();                                    // 开业只开门
        scr.ClickNext();                                    // 请客人上场
        Check(scr.PortraitVisible, "重新开张：客人上场，立绘出现");
        Check(scr.PortraitVisible, "客人上场：立绘（剪影）可见");
        var log0 = scr.TradeLogCount;
        var potion3 = st.Items.Find(i => i.Zone == Zone.Floor && i.Def != null && i.Name.Contains("药水"));
        if (potion3 != null) scr.QuickMove(potion3);
        Check(scr.PanelOpen, "台面从空变有货：面板自动展开");
        scr.ClickPrimary();
        Check(scr.TradeLogCount == log0 + 1, $"结算后记了一条交易记录（{log0} → {scr.TradeLogCount}，模式 {scr.ModeNow}，可结算 {scr.SettleableNow} 件，有药水 {potion3 != null}）");
        Check(scr.BubbleText.Contains("交易完成"), "结算后播成交台词（现在=" + scr.BubbleText + "）");
        scr.ClickLeave();
        Check(!scr.PortraitVisible, "客人离场后：立绘隐藏");
        Check(scr.NpcShelfCount == 0, "客人离场后：他把自己柜台的货全部带走了");
        Check(scr.NameText.Contains("空闲") || scr.NameText.Contains("柜台"), "客人离场后：名字位置回「柜台空闲」（现在=" + scr.NameText + "）");
        Check(!scr.PanelOpen, "离场后台面清空：面板自动收起");
        Debug.Log($"[自测] 结果：PASS {pass} · FAIL {fail}");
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
