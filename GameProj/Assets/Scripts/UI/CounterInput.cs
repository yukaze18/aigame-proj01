using System.Collections.Generic;
using UnityEngine;
using Game.Core;

namespace Game.UI
{
    /// <summary>
    /// 柜台的**操作**（照 01 篇《上架操作规则》写死）：
    ///   · **长按拖动**（约 0.3 秒）拿起，拖到别的格子区放开 → 落格；放不下/不被允许 → 弹回原处
    ///   · **Alt＋左键** → 快捷送上台面（已在台面上的则拿回原处）
    ///   · 拖动中点 **Q／E** 旋转（换朝向再落格）
    /// 目标区与落点由 <see cref="CounterScreen"/> 算（它知道每个区的坐标与格数）。
    /// </summary>
    public class CounterInput : MonoBehaviour
    {
        const float LongPressSeconds = 0.3f;

        CounterScreen _screen;
        float _pressAt;
        bool _holding;
        bool _altOnPress;
        ItemInstance _pressed;
        Canvas _canvas;

        public void Init(CounterScreen screen, Canvas canvas)
        {
            _screen = screen;
            _canvas = canvas;
        }

        void Update()
        {
            if (_screen == null) return;
            var screen = (Vector2)Input.mousePosition;

            if (Input.GetMouseButtonDown(0))
            {
                var hit = _screen.ItemAt(screen);
                _altOnPress = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
                if (hit != null && _altOnPress)
                {
                    _screen.QuickMove(hit);          // Alt＋左键：快捷上架／拿回
                    _pressed = null;
                    _holding = false;
                    return;
                }
                _pressed = hit;
                _pressAt = Time.unscaledTime;
                _holding = _pressed != null;
            }

            if (_holding && _pressed != null)
            {
                if (Input.GetMouseButton(0) && Time.unscaledTime - _pressAt >= LongPressSeconds)
                {
                    _screen.BeginDrag(_pressed);     // 长按到点 → 拿起
                    _pressed = null;
                    _holding = false;
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    _holding = false;
                    _pressed = null;                 // 短按不拖：当作选择（先不做别的）
                }
            }

            if (_screen.Dragging != null)
            {
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E)) _screen.RotateDragged();
                if (Input.GetMouseButton(0)) _screen.DragTo(screen);
                if (Input.GetMouseButtonUp(0)) _screen.DropAt(screen);
            }
        }
    }
}
