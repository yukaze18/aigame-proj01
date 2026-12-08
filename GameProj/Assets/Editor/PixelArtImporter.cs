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
/// 建立 2026-12-08（配合 mira 立绘入库）
/// </summary>
public class PixelArtImporter : AssetPostprocessor
{
    const string ArtRoot = "Assets/Resources/Art/";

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
    }
}
