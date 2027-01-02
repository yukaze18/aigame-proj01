using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Game.Data;

namespace Game.Core
{
    /// <summary>一个槽位的读取结果（18 篇《存档文件与版本规则》）。</summary>
    public enum SaveSlotStatus { Empty, Readable, Corrupt, Incompatible }

    /// <summary>容器窗口位置随槽位状态保存（18 篇《存档内容规则》：每件容器窗口的位置）。</summary>
    public class SaveWindowPosition
    {
        public int ItemId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
    }

    public class SaveItemDto
    {
        public int Id { get; set; }
        public int ItemId { get; set; }
        public string Zone { get; set; }
        public int Col { get; set; }
        public int Row { get; set; }
        public bool Rotated { get; set; }
        public string Origin { get; set; }
        public string Tag { get; set; }
        public int Parent { get; set; }
        public int Charge { get; set; }
        public bool Equipped { get; set; }
        public Dictionary<string, int> Attrs { get; set; }
        public bool Enchanted { get; set; }
        public bool GiftPending { get; set; }
        public int Quality { get; set; }
        public int RemainingMl { get; set; }
        public int MachineId { get; set; }
        public string MachineArea { get; set; }
    }

    public class SaveJobDto
    {
        public int RecipeId { get; set; }
        public int Progress { get; set; }
        public int WorkPerNight { get; set; }
        public int Sublimation { get; set; }
        public int Maintenance { get; set; }
        public int NightsWorked { get; set; }
        public int Strikes { get; set; }
        public int OutputQuality { get; set; }
        public bool WillFail { get; set; }
    }

    public class SaveMachineDto
    {
        public int MachineId { get; set; }
        public int? SelectedRecipeId { get; set; }
        public int Heat { get; set; }
        public SaveJobDto Job { get; set; }
        public Dictionary<int, int> LiquidMl { get; set; }
        public Dictionary<int, List<int>> LiquidQuality { get; set; }
    }

    /// <summary>
    /// 存档里的 `state`：**只存状态、不存派生值**，字段名沿用运行时状态名（18 篇《存档内容规则》）。
    /// </summary>
    public class SaveStateDto
    {
        public int Day { get; set; }
        // 19 篇：职业选择（可选字段；旧档缺省 0，不算损坏）
        public int ProfessionId { get; set; }
        public int Cash { get; set; }
        public bool Opened { get; set; }
        public bool GameOver { get; set; }
        public int Owed { get; set; }
        public int OweCount { get; set; }
        // 04 篇：日历欠费横条起点＋夜间报告「昨天」四项（可选字段，旧档缺省 0）
        public int OwedSinceDay { get; set; }
        public int DayDeals { get; set; }
        public int DayIncome { get; set; }
        public int DaySpend { get; set; }
        public int LastNightDeals { get; set; }
        public int LastNightIncome { get; set; }
        public int LastNightSpend { get; set; }
        public int LastNightGuests { get; set; }
        public int Seq { get; set; }
        public int Budget { get; set; }
        public int CustomersToday { get; set; }
        public int CustomersDone { get; set; }
        public bool CustomerPresent { get; set; }
        public int CurrentEvent { get; set; }
        public int CurrentNpc { get; set; }
        public int TodayIndex { get; set; }
        public List<int> Today { get; set; }
        public List<string> Flags { get; set; }
        public Dictionary<int, int> EventPlays { get; set; }
        public List<SaveItemDto> Items { get; set; }
        public List<int> ReadRecipes { get; set; }
        // 13 篇第三版（2026-12-23）：成长线状态按 skill_line.id 记。
        public Dictionary<int, int> SkillLevels { get; set; }
        public Dictionary<int, int> SkillExps { get; set; }
        // 旧档（按 craft_id 记的熟练度）：只用于向后兼容读取，新存档不再写。
        public Dictionary<int, int> CraftLevels { get; set; }
        public Dictionary<int, int> CraftExps { get; set; }
        public Dictionary<int, SaveMachineDto> Machines { get; set; }
        public List<SaveWindowPosition> ContainerWindows { get; set; }
        // ---- 11 篇 人物与好感度（2026-12-22）：**可选字段**——旧档缺省 null，不算损坏；
        //      不加入 RequiredStateFields，旧档照常能读（熟识度按 0、已说过的对话按空）。 ----
        public Dictionary<int, int> Affection { get; set; }
        public Dictionary<int, float> Faction { get; set; }
        public List<int> SparedNpcs { get; set; }
        public List<int> ReportedNpcs { get; set; }
        public List<int> SeenDialogues { get; set; }
        // ---- 12 篇 常客频率（2026-12-22）：可选字段，旧档缺省按空；不进 RequiredStateFields ----
        public int RegularWeekStamp { get; set; }
        public Dictionary<int, int> RegularWeekCount { get; set; }
        public Dictionary<int, int> RegularLastDay { get; set; }
        public Dictionary<int, int> RegularStreak { get; set; }
        public Dictionary<int, string> RegularLastKind { get; set; }
        // ---- SY-19 夜晚行动（15 篇第五版）：**可选字段**——旧档缺省 null/0，不算损坏；
        //      这六项不加入 RequiredStateFields，避免旧档变 Corrupt。 ----
        public List<HiredExplorer> HiredExplorers { get; set; }
        public List<int> SquadExplorerIds { get; set; }
        public List<int> HireWindowIds { get; set; }
        public int ExpeditionCount { get; set; }
        public int ExploredTonight { get; set; }
        public int NightStage { get; set; }
        // ---- 17 篇 环境状态（可选字段，旧档缺省 null）：随机生效集合与冷却；读档按存档恢复，不重抽 ----
        /// <summary>随机环境状态：env_state.id → 剩余天数（含存档当天）。</summary>
        public Dictionary<int, int> EnvActiveRemaining { get; set; }
        /// <summary>随机环境状态冷却：env_state.id → 可再被抽中的起始日。</summary>
        public Dictionary<int, int> EnvCooldownUntil { get; set; }
    }

    public class SaveSlotInfo
    {
        public int Slot { get; set; }
        public SaveSlotStatus Status { get; set; }
        public string SavedAt { get; set; }
        public DateTime SavedAtTime { get; set; }
        public string SavedAtText { get; set; }
        public int Day { get; set; }
        public int Cash { get; set; }
        public bool HasShotFile { get; set; }
        public SaveStateDto State { get; set; }
        public string Error { get; set; }
    }

    /// <summary>
    /// **SY-03 存档**：10 个槽位（`save_01.json`～`save_10.json` ＋ `save_01.png`～`save_10.png`）
    /// 的状态读写、校验与成对覆盖（18 篇第五版）。
    /// 不依赖界面：截图字节由调用方提供。
    /// </summary>
    public static class SaveSystem
    {
        public const int FormatVersion = 1;
        public const int SlotCount = 10;
        public const int ShotWidth = 480;
        public const int ShotHeight = 270;
        public const int ThumbWidth = 256;
        public const int ThumbHeight = 144;
        const string SavedAtFormat = "yyyy-MM-dd'T'HH:mm:ss";

        /// <summary>测试／截图时把存档目录改到别处；正式运行留空＝`Application.persistentDataPath`。</summary>
        public static string SaveRootOverride;

        /// <summary>自测用来模拟写入失败（失败时旧 JSON 与旧 PNG 必须原样保留）。</summary>
        public static bool SimulateWriteFailure;

        static bool _legacySaveChecked;
        static string _resolvedSaveDir;

        /// <summary>
        /// 2027-01-02 改名《新月巷魔法屋》后 productName 从 baseproj 变了，persistentDataPath 跟着变。
        /// 新目录还没有任何存档时，把同一 company 下旧 productName/baseproj 的 save_* 复制过来，避免玩家以为丢档。
        /// </summary>
        static string ResolveSaveDir()
        {
            var current = Application.persistentDataPath;
            if (_legacySaveChecked) return _resolvedSaveDir ?? current;
            _legacySaveChecked = true;
            _resolvedSaveDir = current;
            try
            {
                var hasCurrent = Directory.Exists(current)
                                 && Directory.GetFiles(current, "save_*.json").Length > 0;
                if (hasCurrent) return current;
                var parent = Directory.GetParent(current);
                if (parent == null) return current;
                var legacy = Path.Combine(parent.FullName, "baseproj");
                if (!Directory.Exists(legacy)) return current;
                var files = Directory.GetFiles(legacy, "save_*.*");
                var copied = false;
                foreach (var file in files)
                {
                    var name = Path.GetFileName(file);
                    if (!(name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                          || name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))) continue;
                    var dst = Path.Combine(current, name);
                    if (File.Exists(dst)) continue;
                    if (!copied) { Directory.CreateDirectory(current); copied = true; }
                    File.Copy(file, dst);
                }
            }
            catch { /* 迁移失败不影响新档；旧目录原样保留 */ }
            return current;
        }

        public static string SaveDir
            => string.IsNullOrEmpty(SaveRootOverride) ? ResolveSaveDir() : SaveRootOverride;

        public static string JsonPath(int slot)
            => Path.Combine(SaveDir, "save_" + slot.ToString("00", CultureInfo.InvariantCulture) + ".json");

        public static string PngPath(int slot)
            => Path.Combine(SaveDir, "save_" + slot.ToString("00", CultureInfo.InvariantCulture) + ".png");

        static readonly string[] RequiredStateFields =
        {
            "Day", "Cash", "Opened", "GameOver", "Owed", "OweCount", "Seq", "Budget",
            "CustomersToday", "CustomersDone", "CustomerPresent", "CurrentEvent", "CurrentNpc",
            "TodayIndex", "Today", "Flags", "EventPlays", "Items", "ReadRecipes",
            "Machines", "ContainerWindows",
        };

        // ------------------------------------------------------------------ 读取／分类

        public static SaveSlotInfo Inspect(int slot)
        {
            var info = new SaveSlotInfo { Slot = slot, Status = SaveSlotStatus.Empty };
            if (slot < 1 || slot > SlotCount) { info.Status = SaveSlotStatus.Corrupt; info.Error = "槽位号越界"; return info; }
            var jsonPath = JsonPath(slot);
            info.HasShotFile = File.Exists(PngPath(slot));
            if (!File.Exists(jsonPath)) return info;

            string text;
            try { text = File.ReadAllText(jsonPath, Encoding.UTF8); }
            catch (Exception e) { info.Status = SaveSlotStatus.Corrupt; info.Error = "读取失败：" + e.Message; return info; }

            JObject root;
            try
            {
                // 默认 DateParseHandling 会把 ISO 时间串自动变成 Date token；这里要保留原始字符串。
                using (var sr = new StringReader(text))
                using (var jr = new JsonTextReader(sr) { DateParseHandling = DateParseHandling.None })
                    root = JObject.Load(jr);
            }
            catch (Exception e) { info.Status = SaveSlotStatus.Corrupt; info.Error = "无法解析 JSON：" + e.Message; return info; }

            var fv = root["format_version"];
            if (fv == null || fv.Type != JTokenType.Integer)
            {
                info.Status = SaveSlotStatus.Corrupt; info.Error = "缺少 format_version"; return info;
            }
            var ver = fv.Value<int>();
            if (ver != FormatVersion)
            {
                info.Status = SaveSlotStatus.Incompatible; info.Error = "format_version=" + ver; return info;
            }

            var savedTok = root["saved_at"];
            if (savedTok == null || savedTok.Type != JTokenType.String)
            {
                info.Status = SaveSlotStatus.Corrupt; info.Error = "缺少 saved_at"; return info;
            }
            var savedRaw = savedTok.Value<string>();
            if (!TryParseSavedAt(savedRaw, out var savedTime))
            {
                info.Status = SaveSlotStatus.Corrupt; info.Error = "saved_at 不是合法时间"; return info;
            }
            info.SavedAt = savedRaw;
            info.SavedAtTime = savedTime;
            info.SavedAtText = savedTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            var stateTok = root["state"] as JObject;
            if (stateTok == null) { info.Status = SaveSlotStatus.Corrupt; info.Error = "缺少 state"; return info; }
            foreach (var key in RequiredStateFields)
                if (stateTok[key] == null) { info.Status = SaveSlotStatus.Corrupt; info.Error = "state 缺少字段 " + key; return info; }

            SaveStateDto dto;
            try { dto = stateTok.ToObject<SaveStateDto>(); }
            catch (Exception e) { info.Status = SaveSlotStatus.Corrupt; info.Error = "state 解析失败：" + e.Message; return info; }
            if (dto == null) { info.Status = SaveSlotStatus.Corrupt; info.Error = "state 为空"; return info; }

            var err = ValidateState(dto);
            if (err != null) { info.Status = SaveSlotStatus.Corrupt; info.Error = err; return info; }

            info.State = dto;
            info.Day = dto.Day;
            info.Cash = dto.Cash;
            info.Status = SaveSlotStatus.Readable;
            return info;
        }

        public static SaveSlotInfo[] InspectAll()
        {
            var list = new SaveSlotInfo[SlotCount + 1];
            for (var i = 1; i <= SlotCount; i++) list[i] = Inspect(i);
            return list;
        }

        public static bool HasAnyJsonFile()
        {
            for (var i = 1; i <= SlotCount; i++) if (File.Exists(JsonPath(i))) return true;
            return false;
        }

        /// <summary>可读槽位里 `saved_at` 最晚的一个；同一时间取槽位号较小的（18 篇《继续游戏规则》）。</summary>
        public static int LatestReadableSlot()
        {
            var best = 0;
            var bestTicks = long.MinValue;
            for (var i = 1; i <= SlotCount; i++)
            {
                var info = Inspect(i);
                if (info.Status != SaveSlotStatus.Readable) continue;
                var ticks = info.SavedAtTime.Ticks;
                if (best == 0 || ticks > bestTicks || (ticks == bestTicks && i < best))
                {
                    best = i; bestTicks = ticks;
                }
            }
            return best;
        }

        static bool TryParseSavedAt(string raw, out DateTime dt)
        {
            dt = default;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            var formats = new[] { SavedAtFormat, "yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd HH:mm:ss" };
            if (!DateTime.TryParseExact(raw, formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt))
                return false;
            // 精确到秒：不允许小数秒（ISO 8601 到秒）
            return raw.Length == 19 || raw.Length == 25 || raw.Length == 19;
        }

        static string ValidateState(SaveStateDto d)
        {
            if (d.Day < 1) return "Day 非法";
            if (d.Seq < 0) return "Seq 非法";
            if (d.Items == null || d.Today == null || d.Flags == null || d.EventPlays == null
                || d.ReadRecipes == null
                || d.Machines == null || d.ContainerWindows == null)
                return "state 数组为空";
            // 成长线状态：新档有 SkillLevels/Exps；旧档只有 CraftLevels/Exps（向后兼容读取）
            if ((d.SkillLevels == null || d.SkillExps == null)
                && (d.CraftLevels == null || d.CraftExps == null))
                return "成长线状态为空";

            var ids = new HashSet<int>();
            foreach (var it in d.Items)
            {
                if (it == null) return "物品项为空";
                if (it.Id <= 0 || !ids.Add(it.Id)) return "物品实例编号重复或非法";
                var def = Tables.Item(it.ItemId);
                if (def == null) return "物品 id 不在配置表：" + it.ItemId;
                if (!TryZone(it.Zone, out _)) return "物品区域非法：" + it.Zone;
                if (!string.IsNullOrEmpty(it.Origin) && !TryZone(it.Origin, out _)) return "物品 Origin 非法：" + it.Origin;
                if (it.Quality < 1 || it.Quality > 4) return "物品品质档非法：" + it.Quality;
            }
            foreach (var it in d.Items)
            {
                if (it.Parent != 0 && !ids.Contains(it.Parent)) return "容器归属引用失效：" + it.Parent;
                if (it.MachineId != 0 && !ids.Contains(it.MachineId)) return "机械引用失效：" + it.MachineId;
            }
            foreach (var id in d.Today) if (!Tables.Events.ContainsKey(id)) return "事件 id 不在配置表：" + id;
            if (d.CurrentEvent != 0 && !Tables.Events.ContainsKey(d.CurrentEvent)) return "当前事件 id 不在配置表：" + d.CurrentEvent;
            if (d.CurrentNpc != 0 && !Tables.Npcs.ContainsKey(d.CurrentNpc)) return "当前 NPC id 不在配置表：" + d.CurrentNpc;
            foreach (var kv in d.EventPlays) if (!Tables.Events.ContainsKey(kv.Key)) return "事件播放计数引用失效：" + kv.Key;
            foreach (var id in d.ReadRecipes) if (RecipeRegistry.Recipe(id) == null) return "配方 id 不在配置表：" + id;
            if (d.SkillLevels != null)
                foreach (var kv in d.SkillLevels) if (Tables.SkillLine(kv.Key) == null) return "成长线 id 不在配置表：" + kv.Key;
            if (d.SkillExps != null)
                foreach (var kv in d.SkillExps) if (Tables.SkillLine(kv.Key) == null) return "成长线 id 不在配置表：" + kv.Key;
            if (d.CraftLevels != null)
                foreach (var kv in d.CraftLevels) if (FindCraft(kv.Key) == null) return "玩法 id 不在配置表：" + kv.Key;
            if (d.CraftExps != null)
                foreach (var kv in d.CraftExps) if (FindCraft(kv.Key) == null) return "玩法 id 不在配置表：" + kv.Key;
            foreach (var kv in d.Machines)
            {
                if (!ids.Contains(kv.Key)) return "机械实例引用失效：" + kv.Key;
                var m = kv.Value;
                if (m == null) return "机械状态为空";
                if (m.SelectedRecipeId.HasValue && RecipeRegistry.Recipe(m.SelectedRecipeId.Value) == null)
                    return "选中配方 id 不在配置表：" + m.SelectedRecipeId.Value;
                if (m.Job != null && RecipeRegistry.Recipe(m.Job.RecipeId) == null)
                    return "在制配方 id 不在配置表：" + m.Job.RecipeId;
                if (m.LiquidMl != null)
                    foreach (var l in m.LiquidMl) if (Tables.Item(l.Key) == null) return "锅底液体 id 不在配置表：" + l.Key;
                if (m.LiquidQuality != null)
                    foreach (var l in m.LiquidQuality) if (Tables.Item(l.Key) == null) return "锅底液体品质引用失效：" + l.Key;
            }
            foreach (var w in d.ContainerWindows)
                if (w == null || !ids.Contains(w.ItemId)) return "容器窗口位置引用失效：" + (w != null ? w.ItemId : 0);
            // 18 篇：hired_explorers 中 explorer_id 在表里不存在＝关键引用失效（判存档损坏）；
            // squad_explorer_ids / hire_window_ids 的集合清洗交给读档后的 ExpeditionEngine.SanitizeState。
            if (d.HiredExplorers != null)
            {
                foreach (var h in d.HiredExplorers)
                {
                    if (h == null) return "已雇探险者条目为空";
                    if (!Tables.Explorers.ContainsKey(h.ExplorerId)) return "已雇探险者 id 不在配置表：" + h.ExplorerId;
                }
            }
            // 17 篇：随机环境状态与冷却引用必须指向 random 行；旧档缺省 null 按空处理
            if (d.EnvActiveRemaining != null)
            {
                foreach (var kv in d.EnvActiveRemaining)
                {
                    var es = Tables.EnvState(kv.Key);
                    if (es == null || (es.TriggerKind ?? "") != "random")
                        return "随机环境状态 id 不在配置表或不是 random：" + kv.Key;
                    if (kv.Value < 1) return "随机环境状态剩余天数非法：" + kv.Key;
                }
            }
            if (d.EnvCooldownUntil != null)
            {
                foreach (var kv in d.EnvCooldownUntil)
                {
                    var es = Tables.EnvState(kv.Key);
                    if (es == null || (es.TriggerKind ?? "") != "random")
                        return "环境状态冷却 id 不在配置表或不是 random：" + kv.Key;
                }
            }
            return null;
        }

        static Craft FindCraft(int id)
        {
            foreach (var c in Tables.Crafts) if (c.Id == id) return c;
            return null;
        }

        static bool TryZone(string s, out Zone z)
        {
            z = default;
            if (string.IsNullOrEmpty(s) || char.IsDigit(s[0]) || s[0] == '-') return false;
            return Enum.TryParse(s, false, out z) && Enum.IsDefined(typeof(Zone), z);
        }

        // ------------------------------------------------------------------ 写入

        public static SaveStateDto BuildDto(DemoState st, IEnumerable<SaveWindowPosition> windows)
        {
            var d = new SaveStateDto
            {
                Day = st.Day,
                ProfessionId = st.ProfessionId,
                Cash = st.Cash,
                Opened = st.Opened,
                GameOver = st.GameOver,
                Owed = st.Owed,
                OweCount = st.OweCount,
                OwedSinceDay = st.OwedSinceDay,
                DayDeals = st.DayDeals,
                DayIncome = st.DayIncome,
                DaySpend = st.DaySpend,
                LastNightDeals = st.LastNightDeals,
                LastNightIncome = st.LastNightIncome,
                LastNightSpend = st.LastNightSpend,
                LastNightGuests = st.LastNightGuests,
                Seq = st.Seq,
                Budget = st.Budget,
                CustomersToday = st.CustomersToday,
                CustomersDone = st.CustomersDone,
                CustomerPresent = st.CustomerPresent,
                CurrentEvent = st.CurrentEvent != null ? st.CurrentEvent.Id : 0,
                CurrentNpc = st.CurrentNpc != null ? st.CurrentNpc.Id : 0,
                TodayIndex = st.TodayIndex,
                Today = new List<int>(),
                Flags = new List<string>(),
                EventPlays = new Dictionary<int, int>(),
                Items = new List<SaveItemDto>(),
                ReadRecipes = new List<int>(),
                SkillLevels = new Dictionary<int, int>(),
                SkillExps = new Dictionary<int, int>(),
                Machines = new Dictionary<int, SaveMachineDto>(),
                ContainerWindows = new List<SaveWindowPosition>(),
                Affection = new Dictionary<int, int>(),
                Faction = new Dictionary<int, float>(),
                SparedNpcs = new List<int>(),
                ReportedNpcs = new List<int>(),
                SeenDialogues = new List<int>(),
                RegularWeekStamp = st.RegularWeekStamp,
                RegularWeekCount = new Dictionary<int, int>(),
                RegularLastDay = new Dictionary<int, int>(),
                RegularStreak = new Dictionary<int, int>(),
                RegularLastKind = new Dictionary<int, string>(),
                HiredExplorers = new List<HiredExplorer>(),
                SquadExplorerIds = new List<int>(),
                HireWindowIds = new List<int>(),
                ExpeditionCount = st.ExpeditionCount,
                ExploredTonight = st.ExploredTonight,
                NightStage = st.NightStage,
                EnvActiveRemaining = new Dictionary<int, int>(st.EnvActiveRemaining),
                EnvCooldownUntil = new Dictionary<int, int>(st.EnvCooldownUntil),
            };
            foreach (var e in st.Today) d.Today.Add(e.Id);
            foreach (var f in st.Flags) d.Flags.Add(f);
            foreach (var kv in st.EventPlays) d.EventPlays[kv.Key] = kv.Value;
            foreach (var kv in st.Affection) d.Affection[kv.Key] = kv.Value;
            foreach (var kv in st.Faction) d.Faction[kv.Key] = kv.Value;
            foreach (var id in st.SparedNpcs) d.SparedNpcs.Add(id);
            foreach (var id in st.ReportedNpcs) d.ReportedNpcs.Add(id);
            foreach (var id in st.SeenDialogues) d.SeenDialogues.Add(id);
            foreach (var kv in st.RegularWeekCount) d.RegularWeekCount[kv.Key] = kv.Value;
            foreach (var kv in st.RegularLastDay) d.RegularLastDay[kv.Key] = kv.Value;
            foreach (var kv in st.RegularStreak) d.RegularStreak[kv.Key] = kv.Value;
            foreach (var kv in st.RegularLastKind) d.RegularLastKind[kv.Key] = kv.Value;
            foreach (var it in st.Items)
            {
                if (it == null || it.Def == null) continue;
                var attrs = new Dictionary<string, int>();
                if (it.Attrs != null) foreach (var kv in it.Attrs) attrs[kv.Key] = kv.Value;
                d.Items.Add(new SaveItemDto
                {
                    Id = it.Id,
                    ItemId = it.Def.Id,
                    Zone = it.Zone.ToString(),
                    Col = it.Col,
                    Row = it.Row,
                    Rotated = it.Rotated,
                    Origin = it.Origin.HasValue ? it.Origin.Value.ToString() : null,
                    Tag = it.Tag ?? "",
                    Parent = it.Parent,
                    Charge = it.Charge,
                    Equipped = it.Equipped,
                    Attrs = attrs,
                    Enchanted = it.Enchanted,
                    GiftPending = it.GiftPending,
                    Quality = it.Quality,
                    RemainingMl = it.RemainingMl,
                    MachineId = it.MachineId,
                    MachineArea = it.MachineArea ?? "",
                });
            }
            foreach (var id in st.ReadRecipes) d.ReadRecipes.Add(id);
            foreach (var kv in st.SkillLevels) d.SkillLevels[kv.Key] = kv.Value;
            foreach (var kv in st.SkillExps) d.SkillExps[kv.Key] = kv.Value;
            foreach (var kv in st.Machines)
            {
                var m = kv.Value;
                if (m == null) continue;
                var md = new SaveMachineDto
                {
                    MachineId = m.MachineId,
                    SelectedRecipeId = m.SelectedRecipeId,
                    Heat = m.Heat,
                    LiquidMl = new Dictionary<int, int>(),
                    LiquidQuality = new Dictionary<int, List<int>>(),
                };
                if (m.Job != null)
                    md.Job = new SaveJobDto
                    {
                        RecipeId = m.Job.RecipeId,
                        Progress = m.Job.Progress,
                        WorkPerNight = m.Job.WorkPerNight,
                        Sublimation = m.Job.Sublimation,
                        Maintenance = m.Job.Maintenance,
                        NightsWorked = m.Job.NightsWorked,
                        Strikes = m.Job.Strikes,
                        OutputQuality = m.Job.OutputQuality,
                        WillFail = m.Job.WillFail,
                    };
                foreach (var l in m.LiquidMl) md.LiquidMl[l.Key] = l.Value;
                foreach (var l in m.LiquidQuality) md.LiquidQuality[l.Key] = new List<int>(l.Value);
                d.Machines[kv.Key] = md;
            }
            if (windows != null)
                foreach (var w in windows)
                    if (w != null) d.ContainerWindows.Add(new SaveWindowPosition { ItemId = w.ItemId, X = w.X, Y = w.Y });
            if (st.HiredExplorers != null)
                foreach (var h in st.HiredExplorers)
                    if (h != null) d.HiredExplorers.Add(new HiredExplorer { ExplorerId = h.ExplorerId, ExpireDay = h.ExpireDay });
            if (st.SquadExplorerIds != null) d.SquadExplorerIds.AddRange(st.SquadExplorerIds);
            if (st.HireWindowIds != null) d.HireWindowIds.AddRange(st.HireWindowIds);
            return d;
        }

        public static string BuildJson(DemoState st, DateTime now, IEnumerable<SaveWindowPosition> windows)
            => BuildJsonFromDto(BuildDto(st, windows), now);

        /// <summary>把一份 state DTO 包成完整存档 JSON（自测造旧档／坏档也走这里）。</summary>
        public static string BuildJsonFromDto(SaveStateDto dto, DateTime now)
        {
            var root = new JObject
            {
                ["format_version"] = FormatVersion,
                ["saved_at"] = now.ToString(SavedAtFormat, CultureInfo.InvariantCulture),
                ["state"] = JObject.FromObject(dto),
            };
            return root.ToString(Formatting.Indented);
        }

        /// <summary>
        /// 成对写入 JSON 与 PNG（18 篇《写入》）：先写两个 `.tmp`，都成功后分别替换正式文件；
        /// 任一失败 → 该槽位保留替换前的 JSON 与 PNG（并且清理临时文件）。
        /// </summary>
        public static bool TryWrite(int slot, DemoState st, byte[] png, DateTime now,
                                    IEnumerable<SaveWindowPosition> windows, out string error)
        {
            error = "";
            if (slot < 1 || slot > SlotCount) { error = "槽位号越界"; return false; }
            if (png == null || png.Length == 0) { error = "截图失败"; return false; }
            if (SimulateWriteFailure) { error = "模拟写入失败"; return false; }
            string json;
            try { json = BuildJson(st, now, windows); }
            catch (Exception e) { error = "生成存档数据失败：" + e.Message; return false; }

            string finalJson = JsonPath(slot), finalPng = PngPath(slot);
            string tmpJson = finalJson + ".tmp", tmpPng = finalPng + ".tmp";
            byte[] oldJson = null, oldPng = null;
            bool hadJson = File.Exists(finalJson), hadPng = File.Exists(finalPng);
            try
            {
                Directory.CreateDirectory(SaveDir);
                if (hadJson) oldJson = File.ReadAllBytes(finalJson);
                if (hadPng) oldPng = File.ReadAllBytes(finalPng);

                File.WriteAllBytes(tmpPng, png);
                File.WriteAllText(tmpJson, json, new UTF8Encoding(false));

                ReplaceFile(tmpPng, finalPng);
                try
                {
                    ReplaceFile(tmpJson, finalJson);
                }
                catch
                {
                    // 第二份替换失败：把第一份恢复回旧内容
                    RestoreFile(finalPng, hadPng, oldPng);
                    throw;
                }
                TryDelete(tmpPng);
                TryDelete(tmpJson);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                RestoreFile(finalPng, hadPng, oldPng);
                RestoreFile(finalJson, hadJson, oldJson);
                TryDelete(tmpPng);
                TryDelete(tmpJson);
                return false;
            }
        }

        static void ReplaceFile(string tmp, string final)
        {
            if (File.Exists(final)) File.Replace(tmp, final, null);
            else File.Move(tmp, final);
        }

        static void RestoreFile(string path, bool had, byte[] bytes)
        {
            try
            {
                if (had && bytes != null) File.WriteAllBytes(path, bytes);
                else if (!had && File.Exists(path)) File.Delete(path);
            }
            catch { /* 尽力回滚 */ }
        }

        static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        // ------------------------------------------------------------------ 载入

        /// <summary>
        /// 校验并恢复所选槽位到 `target`（不写任何槽位、不改截图）。失败时 `target` 保持不变。
        /// </summary>
        public static bool TryRestore(int slot, DemoState target, out SaveSlotInfo info, out string error)
        {
            info = Inspect(slot);
            error = "";
            if (info.Status == SaveSlotStatus.Empty) { error = "empty"; return false; }
            if (info.Status == SaveSlotStatus.Corrupt) { error = "corrupt"; return false; }
            if (info.Status == SaveSlotStatus.Incompatible) { error = "incompatible"; return false; }
            try
            {
                ApplyState(target, info.State);
                return true;
            }
            catch (Exception e)
            {
                error = "恢复失败：" + e.Message;
                return false;
            }
        }

        public static void ApplyState(DemoState st, SaveStateDto d)
        {
            st.Cash = d.Cash;
            st.ProfessionId = d.ProfessionId;
            st.Budget = d.Budget;
            st.Day = d.Day;
            st.CustomersToday = d.CustomersToday;
            st.CustomersDone = d.CustomersDone;
            st.Opened = d.Opened;
            st.GameOver = d.GameOver;
            st.Owed = d.Owed;
            st.OweCount = d.OweCount;
            st.OwedSinceDay = d.OwedSinceDay;
            st.DayDeals = d.DayDeals;
            st.DayIncome = d.DayIncome;
            st.DaySpend = d.DaySpend;
            st.LastNightDeals = d.LastNightDeals;
            st.LastNightIncome = d.LastNightIncome;
            st.LastNightSpend = d.LastNightSpend;
            st.LastNightGuests = d.LastNightGuests;
            st.CustomerPresent = d.CustomerPresent;
            st.Seq = d.Seq;

            st.Items.Clear();
            foreach (var it in d.Items)
            {
                var def = Tables.Item(it.ItemId);
                var shape = ItemShape.Of(def);
                if (it.Rotated) shape = shape.Rotated();
                var inst = new ItemInstance
                {
                    Id = it.Id,
                    Def = def,
                    Zone = (Zone)Enum.Parse(typeof(Zone), it.Zone, false),
                    Col = it.Col,
                    Row = it.Row,
                    W = shape.W,
                    H = shape.H,
                    Shape = shape,
                    Rotated = it.Rotated,
                    Origin = string.IsNullOrEmpty(it.Origin) ? (Zone?)null : (Zone)Enum.Parse(typeof(Zone), it.Origin, false),
                    Tag = it.Tag ?? "",
                    Parent = it.Parent,
                    Charge = it.Charge,
                    Equipped = it.Equipped,
                    Enchanted = it.Enchanted,
                    GiftPending = it.GiftPending,
                    Quality = it.Quality > 0 ? it.Quality : 1,
                    RemainingMl = it.RemainingMl > 0 ? it.RemainingMl : (def != null ? def.LiquidMl : 0),
                    MachineId = it.MachineId,
                    MachineArea = it.MachineArea ?? "",
                };
                if (it.Attrs != null) foreach (var kv in it.Attrs) inst.Attrs[kv.Key] = kv.Value;
                st.Items.Add(inst);
            }

            st.CurrentEvent = d.CurrentEvent != 0 && Tables.Events.TryGetValue(d.CurrentEvent, out var ev) ? ev : null;
            st.CurrentNpc = d.CurrentNpc != 0 && Tables.Npcs.TryGetValue(d.CurrentNpc, out var npc) ? npc : null;
            st.Today = new List<Game.Data.Event>();
            foreach (var id in d.Today) st.Today.Add(Tables.Events[id]);
            st.TodayIndex = d.TodayIndex;

            st.Flags.Clear();
            foreach (var f in d.Flags) st.Flags.Add(f);
            st.EventPlays.Clear();
            foreach (var kv in d.EventPlays) st.EventPlays[kv.Key] = kv.Value;
            // 11 篇：旧档没有这三项时按空处理
            st.Affection.Clear();
            if (d.Affection != null) foreach (var kv in d.Affection) st.Affection[kv.Key] = kv.Value;
            st.Faction.Clear();
            if (d.Faction != null) foreach (var kv in d.Faction) st.Faction[kv.Key] = kv.Value;
            st.SparedNpcs.Clear();
            if (d.SparedNpcs != null) foreach (var id in d.SparedNpcs) st.SparedNpcs.Add(id);
            st.ReportedNpcs.Clear();
            if (d.ReportedNpcs != null) foreach (var id in d.ReportedNpcs) st.ReportedNpcs.Add(id);
            st.SeenDialogues.Clear();
            if (d.SeenDialogues != null) foreach (var id in d.SeenDialogues) st.SeenDialogues.Add(id);
            // 12 篇：旧档没有常客频率记录时按空处理
            st.RegularWeekStamp = d.RegularWeekCount != null ? d.RegularWeekStamp : -1;
            st.RegularWeekCount.Clear();
            if (d.RegularWeekCount != null) foreach (var kv in d.RegularWeekCount) st.RegularWeekCount[kv.Key] = kv.Value;
            st.RegularLastDay.Clear();
            if (d.RegularLastDay != null) foreach (var kv in d.RegularLastDay) st.RegularLastDay[kv.Key] = kv.Value;
            st.RegularStreak.Clear();
            if (d.RegularStreak != null) foreach (var kv in d.RegularStreak) st.RegularStreak[kv.Key] = kv.Value;
            st.RegularLastKind.Clear();
            if (d.RegularLastKind != null) foreach (var kv in d.RegularLastKind) st.RegularLastKind[kv.Key] = kv.Value;

            st.ReadRecipes.Clear();
            foreach (var id in d.ReadRecipes) st.ReadRecipes.Add(id);
            st.SkillLevels.Clear();
            st.SkillExps.Clear();
            if (d.SkillLevels != null && d.SkillExps != null)
            {
                foreach (var kv in d.SkillLevels) st.SkillLevels[kv.Key] = kv.Value;
                foreach (var kv in d.SkillExps) st.SkillExps[kv.Key] = kv.Value;
            }
            else
            {
                // 旧档向后兼容：按 craft_id 记的等级/经验迁到该 craft 接入的 skill_line.id
                if (d.CraftLevels != null)
                    foreach (var kv in d.CraftLevels)
                    {
                        var lineId = DemoState.LineIdForCraft(kv.Key);
                        if (lineId > 0) st.SkillLevels[lineId] = kv.Value;
                    }
                if (d.CraftExps != null)
                    foreach (var kv in d.CraftExps)
                    {
                        var lineId = DemoState.LineIdForCraft(kv.Key);
                        if (lineId > 0) st.SkillExps[lineId] = kv.Value;
                    }
            }

            st.Machines.Clear();
            foreach (var kv in d.Machines)
            {
                var md = kv.Value;
                var ms = new MachineState
                {
                    MachineId = md.MachineId,
                    SelectedRecipeId = md.SelectedRecipeId,
                    Heat = md.Heat,
                };
                if (md.Job != null)
                    ms.Job = new MachineJob
                    {
                        RecipeId = md.Job.RecipeId,
                        Progress = md.Job.Progress,
                        WorkPerNight = md.Job.WorkPerNight,
                        Sublimation = md.Job.Sublimation,
                        Maintenance = md.Job.Maintenance,
                        NightsWorked = md.Job.NightsWorked,
                        Strikes = md.Job.Strikes,
                        OutputQuality = md.Job.OutputQuality,
                        WillFail = md.Job.WillFail,
                    };
                if (md.LiquidMl != null) foreach (var l in md.LiquidMl) ms.LiquidMl[l.Key] = l.Value;
                if (md.LiquidQuality != null) foreach (var l in md.LiquidQuality) ms.LiquidQuality[l.Key] = new List<int>(l.Value);
                st.Machines[kv.Key] = ms;
            }

            st.CraftLog.Clear();
            st.LastCraftNightLog = "";
            st.ApplyWantFieldsFromEvent();

            // SY-19 夜晚行动（可选字段：旧档缺省空/0）：恢复后统一清洗引用、清瞬时 Run/Temp、到期清理
            st.HiredExplorers = new List<HiredExplorer>();
            if (d.HiredExplorers != null)
                foreach (var h in d.HiredExplorers)
                    if (h != null)
                        st.HiredExplorers.Add(new HiredExplorer { ExplorerId = h.ExplorerId, ExpireDay = h.ExpireDay });
            st.SquadExplorerIds = d.SquadExplorerIds != null ? new List<int>(d.SquadExplorerIds) : new List<int>();
            st.HireWindowIds = d.HireWindowIds != null ? new List<int>(d.HireWindowIds) : new List<int>();
            st.ExpeditionCount = d.ExpeditionCount;
            st.ExploredTonight = d.ExploredTonight;
            st.NightStage = d.NightStage;
            // 17 篇：随机环境状态与冷却按存档恢复，**不重抽**；旧档没有这两项时清空并让当天重算一次
            st.EnvActiveRemaining.Clear();
            st.EnvCooldownUntil.Clear();
            if (d.EnvActiveRemaining == null)
            {
                st.EnvDayStamped = 0;
            }
            else
            {
                foreach (var kv in d.EnvActiveRemaining) st.EnvActiveRemaining[kv.Key] = kv.Value;
                if (d.EnvCooldownUntil != null)
                    foreach (var kv in d.EnvCooldownUntil) st.EnvCooldownUntil[kv.Key] = kv.Value;
                st.EnvDayStamped = d.Day;
            }
            st.Run = null;
            ExpeditionEngine.SanitizeState(st);
        }

        public static void DeleteAllForTest()
        {
            for (var i = 1; i <= SlotCount; i++)
            {
                TryDelete(JsonPath(i));
                TryDelete(PngPath(i));
                TryDelete(JsonPath(i) + ".tmp");
                TryDelete(PngPath(i) + ".tmp");
            }
        }

        public static string NewTestRoot()
        {
            var name = "selftest-" + Guid.NewGuid().ToString("N");
            var candidates = new[]
            {
                Path.Combine(Application.persistentDataPath, name),
                Path.Combine(Application.dataPath, "..", name),
                Path.Combine(Directory.GetCurrentDirectory(), name),
            };
            Exception last = null;
            foreach (var dir in candidates)
            {
                try { Directory.CreateDirectory(dir); return dir; }
                catch (Exception e) { last = e; }
            }
            throw new Exception("无法创建自测存档目录：" + (last != null ? last.Message : "未知"));
        }
    }
}
