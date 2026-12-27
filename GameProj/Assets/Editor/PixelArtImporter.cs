using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 像素素材的导入设置：`Assets/Resources/Art/` 下的贴图一律
/// **Point 过滤 / 不压缩 / 无 Mipmap / Sprite 单图**。
///
/// 为什么需要它：Unity 默认是 **双线性过滤 + 压缩**，像素图的方块会被插值糊掉；
/// 而这个项目的美术是"像素风"，必须 Point 才锐利。
/// 放在 Assets/Editor 下 → 之后任何丢进 Art/ 的图都自动套用，不用每次进 Inspector 手改。
///
/// 9 宫格（2026-12-27 补）：`ui_theme` 里成对写
///   `<前缀>_sprite` = 资源名（如 `UI/PanelFrame`）
///   `<前缀>_border` = 边距（单值 `24` = 四边 24；或 `左,下,右,上`，单位像素）
/// 导入这张图时自动写 `TextureImporter.spriteBorder` 并把网格设成 FullRect；
/// 运行时 `UiKit.Panel` 用的是 `Image.Type.Sliced`，图一到位就自动 9 宫格。
/// 改完边距要等下次重新导入（改一下 xlsx → 导表 → 图被重新导入即可）。
///
/// 建立 2026-12-08（配合 mira 立绘入库）
/// </summary>
public class PixelArtImporter : AssetPostprocessor
{
    const string ArtRoot = "Assets/Resources/Art/";
    const string ResourcesPrefix = "Assets/Resources/";
    const string ThemeJson = "Assets/Resources/Data/ui_theme.json";

    static Dictionary<string, Vector4> _borders;
    static System.DateTime _themeStamp;

    /// <summary>读 ui_theme.json：`<前缀>_sprite` → `<前缀>_border` 配成 资源路径 → 边距。带文件时间戳缓存。</summary>
    static Dictionary<string, Vector4> Borders()
    {
        if (!File.Exists(ThemeJson)) return null;
        var stamp = File.GetLastWriteTimeUtc(ThemeJson);
        if (_borders != null && stamp == _themeStamp) return _borders;
        _themeStamp = stamp;
        _borders = new Dictionary<string, Vector4>();

        var text = File.ReadAllText(ThemeJson);
        var sprites = new Dictionary<string, string>();
        var borders = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(text, @"\{(?<b>[^{}]*)\}"))
        {
            var body = m.Groups["b"].Value;
            var km = Regex.Match(body, @"""key""\s*:\s*""([^""]*)""");
            var vm = Regex.Match(body, @"""value""\s*:\s*""([^""]*)""");
            if (!km.Success || !vm.Success) continue;
            var key = km.Groups[1].Value.Trim();
            var value = vm.Groups[1].Value.Trim();
            if (key.EndsWith("_sprite")) sprites[key] = value;
            else if (key.EndsWith("_border")) borders[key] = value;
        }
        foreach (var kv in borders)
        {
            if (string.IsNullOrEmpty(kv.Value)) continue;
            var spriteKey = kv.Key.Substring(0, kv.Key.Length - "_border".Length) + "_sprite";
            if (!sprites.TryGetValue(spriteKey, out var path) || string.IsNullOrEmpty(path)) continue;
            if (TryParseBorder(kv.Value, out var border)) _borders[path.Trim().TrimStart('/')] = border;
        }
        return _borders;
    }

    static bool TryParseBorder(string raw, out Vector4 border)
    {
        border = Vector4.zero;
        var parts = raw.Split(new[] { ',', '，', ';', '；', ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        float F(int i) => float.Parse(parts[i], CultureInfo.InvariantCulture);
        if (parts.Length == 1)
        {
            var n = F(0);
            if (n <= 0f) return false;
            border = new Vector4(n, n, n, n);
            return true;
        }
        if (parts.Length == 4)
        {
            border = new Vector4(F(0), F(1), F(2), F(3));      // 左, 下, 右, 上（Unity 顺序）
            return true;
        }
        return false;
    }

    void OnPreprocessTexture()
    {
        var path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(ArtRoot)) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType         = TextureImporterType.Sprite;
        ti.spriteImportMode    = SpriteImportMode.Single;
        ti.filterMode          = FilterMode.Point;                   // 关键：不插值，像素块锐利
        ti.textureCompression  = TextureImporterCompression.Uncompressed;  // 关键：压缩会产生色块杂讯
        ti.mipmapEnabled       = false;                              // UI 贴图不需要 mipmap
        ti.sRGBTexture         = true;
        ti.alphaIsTransparency = true;                               // 透明底立绘用
        ti.wrapMode            = TextureWrapMode.Clamp;

        // 9 宫格：ui_theme 里 <前缀>_sprite + <前缀>_border 成对配置的资源，导入时写边距
        var borders = Borders();
        if (borders == null || !path.StartsWith(ResourcesPrefix)) return;
        var resPath = path.Substring(ResourcesPrefix.Length);
        resPath = resPath.Substring(0, resPath.Length - Path.GetExtension(resPath).Length);
        if (!borders.TryGetValue(resPath, out var border)) return;

        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;           // 9 宫格必须 FullRect，Tight 会切坏
        ti.SetTextureSettings(settings);
        ti.spriteBorder = border;
    }
}
