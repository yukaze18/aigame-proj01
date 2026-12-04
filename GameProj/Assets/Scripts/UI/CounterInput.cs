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

            // ---- 按下 ----
            if (Input.GetMouseButtonDown(0))
            {
                var hit = _screen.ItemAt(screen);

                // 双击容器物品 → 开／关内网格（背包）
                if (hit != null && hit == _lastClicked && Time.unscaledTime - _lastClickAt <= DoubleClickSeconds)
                {
                    if (_screen.ToggleBagFor(hit)) { _lastClicked = null; return; }
                }
                _lastClicked = hit;
                _lastClickAt = Time.unscaledTime;

                var alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
                if (hit != null && alt)
                {
                    _screen.QuickMove(hit);                 // Alt＋左键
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
                var moved = (screen - _pressPos).magnitude > 4f;
                if (Input.GetMouseButton(0) && (moved || Time.unscaledTime - _pressAt >= LongPressSeconds))
                {
                    _screen.SetPressed(_pressed, false);
                    if (!_screen.Selected.Contains(_pressed)) _screen.SetSelected(new List<ItemInstance> { _pressed });
                    _screen.BeginDrag(_pressed);
                    _pressed = null; _holding = false;
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    _screen.SetPressed(_pressed, false);
                    _screen.SetSelected(new List<ItemInstance> { _pressed });   // 短按 = 只选它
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
