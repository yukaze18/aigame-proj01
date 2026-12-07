using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>
    /// **物品形状**：外接矩形（`size` 宽×高）挖掉 `shape_holes`。
    /// 表里坐标一律 **(列,行)、从 1 起**（与 `size` 的宽×高同序）；内部用 0 起。
    /// 纯逻辑、不碰场景与界面 —— 架构方案 §三：规则类要能在命令行里被跑、被验证。
    /// </summary>
    public struct ItemShape
    {
        public int W;                 // 当前朝向下的外接宽（格）
        public int H;                 // 当前朝向下的外接高（格）
        public bool[] Solid;          // 长度 W*H；true = 实心格（false = 掏空）

        public bool IsSolid(int col, int row)
        {
            if (Solid == null) return true;
            if (col < 0 || row < 0 || col >= W || row >= H) return false;
            return Solid[row * W + col];
        }

        /// <summary>实占格数（挖空之后）。</summary>
        public int CellCount
        {
            get
            {
                if (Solid == null) return W * H;
                var n = 0;
                foreach (var b in Solid) if (b) n++;
                return n;
            }
        }

        /// <summary>外接矩形面积（整理排序用它，本人 2026-12-07）。</summary>
        public int BoxArea => W * H;

        /// <summary>按物品定义（未旋转）取形状。</summary>
        public static ItemShape Of(Item def)
        {
            Tables.ParseSize(def != null ? def.Size : "1x1", out var w, out var h);
            var s = new ItemShape { W = w, H = h, Solid = new bool[w * h] };
            for (var i = 0; i < s.Solid.Length; i++) s.Solid[i] = true;
            if (def != null) s.Carve(def.ShapeHoles);
            return s;
        }

        /// <summary>顺时针转 90°：外接矩形转置，掏空格跟着走。</summary>
        public ItemShape Rotated()
        {
            var s = new ItemShape { W = H, H = W, Solid = new bool[W * H] };
            for (var r = 0; r < H; r++)
                for (var c = 0; c < W; c++)
                    s.Solid[c * s.W + (H - 1 - r)] = IsSolid(c, r);   // (c,r) → (H-1-r, c)
            return s;
        }

        /// <summary>掏空：表里 `2,2;3,2` 这种写成 (列,行)、从 1 起。</summary>
        void Carve(string holes)
        {
            if (string.IsNullOrEmpty(holes)) return;
            foreach (var token in holes.Split(';', '；', '|'))
            {
                var t = token.Trim();
                if (t.Length == 0) continue;
                var parts = t.Split(',', '，');
                if (parts.Length != 2) continue;
                if (!int.TryParse(parts[0].Trim(), out var c)) continue;
                if (!int.TryParse(parts[1].Trim(), out var r)) continue;
                c -= 1; r -= 1;                                       // 表里从 1 起
                if (c < 0 || r < 0 || c >= W || r >= H) continue;     // 出界就当没写（导出器不校验形状，规则侧兜住）
                Solid[r * W + c] = false;
            }
        }

        /// <summary>两件货摆在各自位置时，**有没有实心格相撞**（挖空的地方能互相"咬合"）。</summary>
        public bool Hits(ItemShape other, int dCol, int dRow)
        {
            if (dCol + other.W <= 0 || W <= dCol) return false;
            if (dRow + other.H <= 0 || H <= dRow) return false;
            for (var r = 0; r < H; r++)
            {
                for (var c = 0; c < W; c++)
                {
                    if (!IsSolid(c, r)) continue;
                    if (other.IsSolid(c - dCol, r - dRow)) return true;
                }
            }
            return false;
        }

        /// <summary>整个形状落在区域里（起点 (col,row)）。</summary>
        public bool FitsAt(int col, int row, int areaCols, int areaRows)
            => col >= 0 && row >= 0 && col + W <= areaCols && row + H <= areaRows;
    }
}
