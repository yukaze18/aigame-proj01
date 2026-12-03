using System.Collections;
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
        watch.Stop();
        Debug.Log($"[AppBootstrap] 就绪：{watch.ElapsedMilliseconds} ms（表 → 状态 → 界面）");

        // 自测截图：命令行传了 -screenshot <路径> 就截一张
        var args = System.Environment.GetCommandLineArgs();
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
