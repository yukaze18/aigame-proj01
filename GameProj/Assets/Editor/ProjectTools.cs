using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// 编辑器／命令行两用的工程脚本。
    ///
    /// 口径（架构方案 §3.4，写死）：**`Assets/Scenes/Main.unity` 一个场景，里面只挂一个空物体 ＋ `AppBootstrap`**；
    /// 界面全部由代码生成，编辑器里什么都不用摆；命令行与编辑器 Play **走同一个入口**。
    ///
    /// 命令行：
    ///   Tuanjie.exe -batchmode -nographics -quit -projectPath "G:/AIGame_Proj01" \
    ///     -executeMethod Game.EditorTools.ProjectTools.GenerateSceneAndBuild \
    ///     -logFile "G:/AIGame_Proj01/_linkcheck/build.log"
    /// </summary>
    public static class ProjectTools
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string EntryType = "AppBootstrap";
        public const string GameTitle = "新月巷魔法屋";
        public const string GameTitleEn = "Crescent Lane Magic Shop";
        public const string PackageName = "com.yukaze18.crescentlanemagicshop";
        public const string ExecutableName = "CrescentLaneMagicShop.exe";

        /// <summary>
        /// 出的包默认 **1600×900 窗口化**（本人 2026-12-03 要求：别全屏、别抢屏）。
        /// 每次出包都会强制一遍，不依赖谁手点编辑器。
        /// </summary>
        [MenuItem("项目/应用播放器设置（1600×900 窗口化）")]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = GameTitle;      // 2027-01-02 正式作品名（窗口标题/存档目录）
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, PackageName); // 2027-01-02 包名
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            Debug.Log("[ProjectTools] 播放器设置：默认 1600×900 窗口化（可缩放）");
        }

        [MenuItem("项目/生成 Main.unity 场景")]
        public static void GenerateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 相机（Screen Space Overlay 其实不需要，但没有相机会刷警告）
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.13f, 0.15f, 0.14f);
            cam.orthographic = true;
            camGo.tag = "MainCamera";

            // 唯一入口：一个空物体挂 AppBootstrap
            var bootGo = new GameObject("AppBootstrap");
            bootGo.AddComponent(System.Type.GetType(EntryType + ", Assembly-CSharp"));

            EditorSceneManager.SaveScene(scene, ScenePath);

            // 进构建列表，且是唯一一个
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectTools] 已生成场景：" + ScenePath + "（相机 ＋ AppBootstrap）");
        }

        /// <summary>
        /// 产物目录：**只有一个** <c>GameProj/Build/win64</c>（本人 2026-12-03 定：不要多出 exe）。
        /// 出包前如果这份正在跑（或编辑器开着工程），命令行会失败——**这时要提醒本人关掉，再继续**，
        /// 不要偷偷换个目录出第二份。
        /// </summary>
        static string OutputDir()
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, "Build/win64");
        }

        [MenuItem("项目/出 Windows exe")]
        public static void BuildWindows()
        {
            ApplyPlayerSettings();                       // 窗口标题 / 包名 / 1600×900 每次出包强制同步
            var outDir = OutputDir();
            Directory.CreateDirectory(outDir);
            var report = BuildPipeline.BuildPlayer(
                new[] { ScenePath },
                Path.Combine(outDir, ExecutableName),
                BuildTarget.StandaloneWindows64,
                BuildOptions.None);
            var summary = report.summary;
            Debug.Log($"[ProjectTools] 构建完成：结果 {summary.result} · 大小 {summary.totalSize / 1024 / 1024} MB · 输出 {summary.outputPath}");
            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("构建失败：" + summary.result);
        }

        /// <summary>命令行一次做完：生成场景 → 出包。</summary>
        public static void GenerateSceneAndBuild()
        {
            ApplyPlayerSettings();
            GenerateScene();
            BuildWindows();
        }

        /// <summary>只编译检查（快）：直接开场景、读表、建界面，出错就抛。</summary>
        public static void SmokeCheck()
        {
            GenerateScene();
            EditorSceneManager.OpenScene(ScenePath);
            var go = new GameObject("SmokeCheck");
            var boot = go.AddComponent<AppBootstrap>();
            boot.LogTableSummary = true;
            boot.SmokeCheckInit();              // 同步真正跑完初始化（协程 Start 不能用 SendMessage 执行）
            if (boot.RuntimeCanvas != null) Object.DestroyImmediate(boot.RuntimeCanvas);
            Object.DestroyImmediate(go);
            Debug.Log("[ProjectTools] SmokeCheck 通过：表读到了、界面建起来了");
        }

        /// <summary>
        /// **只做导入**（命令行用，配合 `Tools/check-meta.py --fix`）：
        /// 刷新资源库、让引擎为缺失/损坏的 `.meta` **重新生成**，然后保存。
        ///
        /// 为什么需要它：**`.meta` 是引擎生成的产物，不能手写／复制**。
        /// 2026-12-10 实测：手写的 guid（32 字节随机 → base64，**44 字符**）不被接受，
        /// 因为本引擎的 guid 是 **56 字符**；构建日志只会淡淡写一句
        /// `does not have a valid GUID ... will be ignored`，
        /// 结果是**那张图被整个忽略、`Resources.Load` 返回 null、立绘在游戏里不显示**。
        /// 修法＝删掉那个 `.meta` 再跑这一条（`PixelArtImporter` 会自动套好导入设置）。
        /// </summary>
        [MenuItem("项目/只导入资源（修 .meta）")]
        public static void ImportAssets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectTools] 资源已导入并保存：缺失/损坏的 .meta 由引擎重新生成");
        }
    }
}
