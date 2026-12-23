using System.Collections.Generic;
using UnityEngine;
using Game.Core;

namespace Game.UI
{
    /// <summary>
    /// 柜台的操作层——**与 HTML 原型逐条对齐**：
    ///   · **长按拖动**（约 0.3 秒）拿起；**框选多选**后长按其中一件 = **整组拖动**（相对位置不变）
    ///   · **空白处按住拖出选框** → 框住的高亮；空白处**点一下** = 清空选择
    ///   · **Alt＋左键** 快捷上架／拿回；**双击容器物品** = 打开／关闭它的内网格（背包）
    ///   · 拖动中或选中时按 **Q／E** 旋转
    ///   · 落在不允许的区 / 连片空格不够 → 弹回原处
    /// </summary>
    public class CounterInput : MonoBehaviour
    {
        const float LongPressSeconds = 0.3f;
        const float DoubleClickSeconds = 0.35f;

        CounterScreen _screen;
        float _pressAt;
        bool _holding;
        ItemInstance _pressed;
        Vector2 _pressPos;
        ItemInstance _lastClicked;
        float _lastClickAt = -9f;
        bool _winDrag;
        bool _machineWinDrag;
        bool _trashDrag;

        // 框选
        bool _marquee;
        Vector2 _marqueeStart;

        public void Init(CounterScreen screen, Canvas canvas)
        {
            _screen = screen;
        }

        void Update()
        {
            if (_screen == null) return;
            var screen = (Vector2)Input.mousePosition;
            _screen.TickOverlays();

            // ---- GM 面板（F2，本人 2026-12-11）：开着的时候只让 uGUI 处理（输入框／按钮），F2／Esc 关 ----
            if (Input.GetKeyDown(KeyCode.F2))
            {
                if (!_screen.AtTitleNow && !_screen.GameOver && !_screen.SlotsOpenNow
                    && !_screen.ConfirmOpenNow && !_screen.SysMenuOpen)
                    _screen.ToggleGm();
                return;
            }
            if (_screen.GmOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) _screen.HideGm();
                var gwheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(gwheel) > 0.01f) _screen.GmScroll(gwheel);
                return;
            }

            // ---- 18 篇的模态浮层：Esc 关最上面一层，其余输入交给 uGUI 按钮 ----
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_screen.ConfirmOpenNow) { _screen.CancelConfirm(); return; }
                if (_screen.SlotsOpenNow) { _screen.CloseSlots(); return; }
                if (_screen.SysMenuOpen) { _screen.CloseSystemMenu(); return; }
            }
            if (_screen.ConfirmOpenNow || _screen.SlotsOpenNow || _screen.SysMenuOpen) return;
            // 04／13 篇：日程弹窗打开时整块输入交给它自己的页签／【升级】按钮
            if (_screen.DayOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) _screen.CloseDayDialog();
                return;
            }
            if (_screen.AtTitleNow) return;
            if (_screen.GameOver) return;          // 本局结束：不再响应任何操作

            // ---- SY-19 夜间窗口：整块输入交给 NightTick（鼠标/长按拖动/框选/滚轮/右键/Q/E；
            //      Esc、F5、确认弹窗的守卫都在 NightTick 里；店铺 Ctrl/Alt/Shift/Delete/垃圾桶不再进入）----
            if (_screen.NightInputActive) { _screen.NightTick(screen); return; }

            // ---- 固定 F5 保存：拖动／对话／弹窗时由 PressF5 判掉 ----
            var dragInput = _winDrag || _machineWinDrag || _trashDrag || _holding || _marquee;
            if (Input.GetKeyDown(KeyCode.F5)) { if (!dragInput) _screen.PressF5(); return; }

            // ---- Esc：逐层关闭窗口；都没有时打开系统菜单 ----
            if (Input.GetKeyDown(KeyCode.Escape)) { _screen.EscapeInGame(); return; }

            // 液体用量弹窗为模态：先交给弹窗按钮；点外面只关闭弹窗，不触发下层操作。
            if (_screen.LiquidDialogOpen)
            {
                if (Input.GetMouseButtonDown(0)) _screen.TryHandleLiquidDialogClick(screen);
                if (Input.GetKeyDown(KeyCode.Escape)) _screen.CloseLiquidDialogOnEscape();
                return;
            }

            _screen.TickHover(screen);            // 详情卡 0.4 秒延迟 + 飘字到期

            // ---- 拖垃圾桶窗口标题栏（02 篇：垃圾桶也是容器窗口）----
            if (_trashDrag)
            {
                if (Input.GetMouseButton(0)) _screen.DragTrashBy(screen - _pressPos);
                if (Input.GetMouseButtonUp(0)) _trashDrag = false;
                return;
            }

            // ---- 拖窗口标题栏：容器窗口可拖动（02 篇）----
            if (_winDrag)
            {
                if (Input.GetMouseButton(0)) _screen.DragWindowTo(screen, screen - _pressPos);
                if (Input.GetMouseButtonUp(0)) { _screen.EndWindowDrag(); _winDrag = false; }
                return;
            }

            // ---- 拖机械窗标题栏（2026-12-17：机械窗可拖动并记住上次位置）----
            if (_machineWinDrag)
            {
                if (Input.GetMouseButton(0)) _screen.DragMachineWindowTo(screen, screen - _pressPos);
                if (Input.GetMouseButtonUp(0)) { _screen.EndMachineWindowDrag(); _machineWinDrag = false; }
                return;
            }

            // ---- 右键：有选中/装备时先"取消"（不弹菜单）；否则才弹物品/区域菜单 ----
            if (Input.GetMouseButtonDown(1))
            {
                if (_screen.HasActiveSelection) { _screen.CancelSelection(); return; }   // 本人 2026-12-07
                var hitR = _screen.ItemAt(screen);
                if (hitR != null) _screen.ShowItemMenu(hitR, screen);
                else if (_screen.TargetAt(screen, out var tz, out var tpid))
                    _screen.ShowAreaMenu(tz, screen, tz == Zone.Bag ? _screen.ContainerOfWindow(tpid) : null);
                else _screen.HideMenu();
            }

            // ---- Delete：把光标下那件丢进垃圾桶 ----
            if (Input.GetKeyDown(KeyCode.Delete))
            {
                var hitD = _screen.ItemAt(screen);
                if (hitD != null) _screen.Discard(hitD);
            }

            // ---- 左键按下 ----
            if (Input.GetMouseButtonDown(0))
            {
                // 容器窗／机械窗：点到哪个就把它置顶（后打开的在上面；被遮挡的窗口点露出来的部分也能提上来）
                _screen.RaiseOverlayAt(screen);
                // 配方选择／配方书／液体用量弹窗上的点击交给 uGUI 按钮（不穿透到背后的储藏区／机械窗）
                if (_screen.PopupUnder(screen)) return;
                if (_screen.TryHandleMachinePotClick(screen)) return;
                // 先看是不是压在垃圾桶窗口的标题栏上（02 篇：垃圾桶也是容器窗口）
                if (_screen.StartTrashDrag(screen)) { _trashDrag = true; _pressPos = screen; return; }
                // 再看不压容器窗口的标题栏上（那是拖窗口，不是点物品）
                if (_screen.StartWindowDrag(screen)) { _winDrag = true; _pressPos = screen; return; }
                // 机械窗标题栏（标题栏本身可拖，位置会记住）
                if (_screen.StartMachineWindowDrag(screen)) { _machineWinDrag = true; _pressPos = screen; return; }

                var hit = _screen.ItemAt(screen);
                // **压在菜单上的左键要交给按钮**（按钮在"松开"时才 onClick；一按下就藏菜单 = 永远点不到，本人 2026-12-08）
                if (_screen.MenuOpen)
                {
                    if (_screen.PointerOverMenu(screen)) { _pressed = null; _holding = false; return; }
                    _screen.HideMenu();
                }

                // **双击＝主交互**（02 篇：使用／装备／开容器；容器双击＝一次开关，靠去抖保证只算一次）
                if (hit != null && hit == _lastClicked && Time.unscaledTime - _lastClickAt <= DoubleClickSeconds)
                {
                    _lastClicked = null;
                    _screen.UsePrimary(hit);
                    _pressed = null; _holding = false;
                    return;
                }
                _lastClicked = hit;
                _lastClickAt = Time.unscaledTime;

                var alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
                if (hit != null && alt)
                {
                    _screen.QuickMove(hit);                 // Alt＋左键：去固定去处
                    _pressed = null; _holding = false;
                    return;
                }
                var ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                if (hit != null && ctrl)
                {
                    _screen.CtrlMove(hit);                  // Ctrl＋左键：按"它现在在哪"智能流转（02 篇）
                    _pressed = null; _holding = false;
                    return;
                }
                var shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (hit != null && shift)
                {
                    _screen.ShiftToDisplay(hit);            // Shift＋左键：送到展示柜（02 篇《快捷移动规则》）
                    _pressed = null; _holding = false;
                    return;
                }

                if (hit == null)
                {
                    _marquee = true;                        // 空白处 → 拉选框
                    _marqueeStart = screen;
                    _pressed = null; _holding = false;
                }
                else
                {
                    _pressed = hit; _pressAt = Time.unscaledTime; _pressPos = screen; _holding = true;
                    _screen.SetPressed(hit, true);            // 按下去立刻有反馈（描边）
                }
            }

            // ---- 按住：长按进拖动 ----
            if (_holding && _pressed != null)
            {
                // **移动即拖**：手指/鼠标一挪（>4px）立刻进入拖动，不用等长按倒计时；
                // 原地按住到 0.3 秒也进拖动（文档里那条"长按"照旧成立）
                var isBox = _pressed.Def != null && !string.IsNullOrEmpty(_pressed.Def.InnerGrid);
                // **容器要挪得更明显才算拖动**，而且**容器不长按进拖动**——否则手慢一点/手抖一下，
                // "单击开关窗口"就被吃掉（本人 2026-12-07 的实测问题）
                var moved = (screen - _pressPos).magnitude > (isBox ? 8f : 5f);
                var longPress = !isBox && Time.unscaledTime - _pressAt >= LongPressSeconds;
                if (Input.GetMouseButton(0) && (moved || longPress))
                {
                    _screen.SetPressed(_pressed, false);
                    if (!_screen.Selected.Contains(_pressed)) _screen.SetSelected(new List<ItemInstance> { _pressed });
                    _screen.BeginDrag(_pressed);
                    _pressed = null; _holding = false;
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    _screen.SetPressed(_pressed, false);
                    // **单击＝打开或选中**（02 篇）：容器单击就打开；其余＝选中并配成"施加源＋对象"再执行
                    _screen.ClickItem(_pressed);
                    _holding = false; _pressed = null;
                }
            }

            // ---- 框选进行中 ----
            if (_marquee)
            {
                if (Input.GetMouseButton(0)) _screen.MarqueeShow(_marqueeStart, screen, true);
                if (Input.GetMouseButtonUp(0))
                {
                    _screen.MarqueeShow(_marqueeStart, screen, false);
                    _screen.SelectInRect(_marqueeStart, screen);               // 框住的高亮；没框到就清空
                    // 已经选了"施加源"时：框住一批对象 → **逐件施加一次**（02 篇《物品间交互规则》）
                    if (_screen.SourceOf != null) _screen.ApplyToSelection();
                    else if (_screen.ProcessToolArmed) _screen.ApplyProcessToSelection();
                    _marquee = false;
                }
            }

            // ---- 滚轮：面板清单滚动 ----
            var wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && _screen.PointerOverList(screen)) _screen.ScrollList(wheel);

            // ---- 拖动中 ----
            if (_screen.Dragging != null)
            {
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E)) _screen.RotateDragged();
                if (Input.GetMouseButton(0)) _screen.DragTo(screen);
                if (Input.GetMouseButtonUp(0)) _screen.DropAt(screen);
            }
            else if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E))
            {
                _screen.RotateSelected();                                      // 没拖也能转选中的
            }
        }
    }
}
