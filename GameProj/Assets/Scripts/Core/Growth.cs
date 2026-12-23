using System;
using System.Collections.Generic;
using Game.Data;

namespace Game.Core
{
    /// <summary>
    /// 13 篇《熟练度与升级》第三版：通用成长线框架的规则层。
    /// 状态只按 skill_line.id 记（DemoState.SkillLevels / SkillExps）；本类不另存状态。
    /// </summary>
    public static class GrowthEngine
    {
        /// <summary>本次经验 n = max(1, floor(V / value_per_exp))。</summary>
        public static int ExpFromValue(double value, int valuePerExp)
        {
            if (valuePerExp <= 0) return 1;
            var n = (int)Math.Floor(value / valuePerExp);
            return n < 1 ? 1 : n;
        }

        public static double QualityMultiplier(int qualityLevel)
        {
            var q = Tables.QualityByLevel(qualityLevel);
            return q != null && q.Multiplier > 0 ? q.Multiplier : 1.0;
        }

        /// <summary>
        /// 本次成功产出价值：V = Σ(item.price_sell × quality.multiplier × 件数)；
        /// 液体按实际产出 ml ÷ item.liquid_ml 计。actualMl 传 0 时按 count 件（液体按 count×liquid_ml）。
        /// </summary>
        public static double OutputValue(int itemId, int count, int qualityLevel, int actualMl = 0)
        {
            var def = Tables.Item(itemId);
            if (def == null || count <= 0) return 0;
            double qty = count;
            if (def.LiquidMl > 0)
                qty = actualMl > 0 ? (double)actualMl / def.LiquidMl : count;
            return def.PriceSell * QualityMultiplier(qualityLevel) * qty;
        }

        public static int ExpForOutput(int lineId, int itemId, int count, int qualityLevel, int actualMl = 0)
        {
            var line = Tables.SkillLine(lineId);
            if (line == null) return 0;
            return ExpFromValue(OutputValue(itemId, count, qualityLevel, actualMl), line.ValuePerExp);
        }

        /// <summary>
        /// 成长事件：给线加 n 点经验。到 exp_to_next 即封顶，并**自动升级**（等级 +1、经验归零，
        /// 溢出不进位不结转）；不用花钱、不需要解锁物。最高级恒 0。
        /// 返回实际加上的点数；newLevel 返回事件后的等级（用于飘字）。
        /// </summary>
        public static int AddExp(DemoState st, int lineId, int n)
            => AddExp(st, lineId, n, out _);

        public static int AddExp(DemoState st, int lineId, int n, out int newLevel)
        {
            newLevel = st != null ? st.SkillLevelOf(lineId) : 1;
            if (st == null || n <= 0) return 0;
            var line = Tables.SkillLine(lineId);
            if (line == null) return 0;
            var level = st.SkillLevelOf(lineId);
            if (level >= line.MaxLevel) { newLevel = level; return 0; }
            var prof = Tables.Prof(lineId, level);
            if (prof == null || prof.ExpToNext <= 0) return 0;
            var cur = st.SkillExpOf(lineId);
            if (cur >= prof.ExpToNext)
            {
                // 旧档／直接置数把经验留在满值：自动升一级并清零，不结转
                st.SetSkillLevel(lineId, level + 1);
                st.SkillExps[lineId] = 0;
                newLevel = st.SkillLevelOf(lineId);
                return 0;
            }
            var add = Math.Min(n, prof.ExpToNext - cur);
            st.AddSkillExpRaw(lineId, add);
            if (st.SkillExpOf(lineId) >= prof.ExpToNext)
            {
                st.SetSkillLevel(lineId, level + 1);
                st.SkillExps[lineId] = 0;
            }
            newLevel = st.SkillLevelOf(lineId);
            return add;
        }
    }
}
