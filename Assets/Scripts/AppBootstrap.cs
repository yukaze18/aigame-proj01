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
/// </summary>
public class AppBootstrap : MonoBehaviour
{
    public bool LogTableSummary = true;

    void Awake()
    {
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Tables.LoadAll();                                  // 1) 读表（xlsx → JSON → POCO）
        var state = DemoState.CreateDemo();                // 2) 建状态（现在用表里的种子货）
        var canvas = BuildCanvas();                        // 3) 代码生成界面
        CounterScreen.Build(canvas.transform, state);      //    柜台屏
        watch.Stop();
        Debug.Log($"[AppBootstrap] 就绪：{watch.ElapsedMilliseconds} ms（表 → 状态 → 界面）");
    }

    static Canvas BuildCanvas()
    {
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
