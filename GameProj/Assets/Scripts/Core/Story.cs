using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Data;

namespace Game.Core
{
    /// <summary>对话气泡要显示的一行：文本 ＋ 说话人标签（空＝不显示标签，用于占位/离场兜底句）。</summary>
    public struct DialogueViewLine
    {
        public string Text;
        public string SpeakerLabel;
        public DialogueViewLine(string text, string speakerLabel)
        {
            Text = text ?? "";
            SpeakerLabel = speakerLabel ?? "";
        }
    }

    /// <summary>12 篇《对话与选项》：行级说话人（`dialogue_line.speaker`）到气泡标签的换算。</summary>
    public static class DialogueSpeaker
    {
        public static string Normalize(string raw)
        {
            var s = (raw ?? "").Trim();
            if (s == "player" || s == "narrator") return s;
            return "npc";
        }

        public static string Label(string raw, int npcId)
        {
            switch (Normalize(raw))
            {
                case "player": return "你";
                case "narrator": return "旁白";
                default:
                    return Tables.Npcs != null && Tables.Npcs.TryGetValue(npcId, out var npc) && npc != null
                        ? (npc.Name ?? "") : "";
            }
        }
    }

    /// <summary>
    /// **11 篇《人物与好感度》第 0／1 阶段落地**：条件串、效果串、常客好感与对话运行器。
    ///
    /// 两个小语法（完整速查表见 `策划/功能文档/11-人物与好感度.md`《效果串与条件串（给人看的备注）》）：
    ///   · 效果串：`flag+名字` 置旗 ／ `flag-名字` 撤旗 ／ `aff:人物id+1` 熟识度 ／ `fac:派系id-1` 势力关系；
    ///     多个用 `;` 分隔，按从左到右执行。
    ///   · 条件串：`flag:名字` ／ `!flag:名字` ／ `aff:人物id>=N` ／ `fac:派系id>=N` ／ `day>=N` ／ `seen:对话id`；
    ///     多个用 `;` 分隔，全部满足才算通过；留空＝无条件。
    /// 两条都**只认这一套写法**；写错会在日志里报一行，不会静默当成没写。
    /// </summary>
    public static class StoryCond
    {
        /// <summary>条件串是否成立（空串＝成立）。</summary>
        public static bool Eval(DemoState st, string cond)
        {
            if (st == null) return false;
            if (string.IsNullOrWhiteSpace(cond)) return true;
            foreach (var raw in cond.Split(';'))
            {
                var tok = (raw ?? "").Trim();
                if (tok.Length == 0) continue;
                if (!EvalOne(st, tok)) return false;
            }
            return true;
        }

        static readonly HashSet<string> _warned = new HashSet<string>();

        static void WarnOnce(string msg)
        {
            if (_warned.Add(msg)) UnityEngine.Debug.LogWarning("[StoryCond] " + msg);
        }

        static bool EvalOne(DemoState st, string tok)
        {
            // 取反：!flag:xxx ／ !seen:xxx
            if (tok[0] == '!' && !tok.StartsWith("!="))
                return !EvalOne(st, tok.Substring(1).Trim());

            if (tok.StartsWith("flag:"))
                return st.Flags.Contains(tok.Substring(5).Trim());

            if (tok.StartsWith("seen:"))
            {
                int id;
                return int.TryParse(tok.Substring(5).Trim(), out id) && st.SeenDialogues.Contains(id);
            }

            if (tok.StartsWith("spare:"))
            {
                int id;
                return int.TryParse(tok.Substring(6).Trim(), out id) && st.SparedNpcs.Contains(id);
            }

            if (tok.StartsWith("report:"))
            {
                int id;
                return int.TryParse(tok.Substring(7).Trim(), out id) && st.ReportedNpcs.Contains(id);
            }

            // 事件 cond_flag 兼容：裸 flag 名（如 next:21005:2）
            if (st.Flags.Contains(tok)) return true;

            // 比较式：左边是 aff:人物id ／ fac:派系id ／ day
            int opAt = -1; string op = null;
            foreach (var o in new[] { ">=", "<=", "!=", "==", ">", "<", "=" })
                if ((opAt = tok.IndexOf(o, StringComparison.Ordinal)) >= 0) { op = o; break; }
            if (opAt < 0)
            {
                WarnOnce("不认识的条件写法（要有 flag:／!flag:／aff:／fac:／day／seen:）：" + tok);
                return false;
            }

            var left = tok.Substring(0, opAt).Trim();
            var rightText = tok.Substring(opAt + op.Length).Trim();
            float right;
            if (!float.TryParse(rightText, NumberStyles.Float, CultureInfo.InvariantCulture, out right))
            {
                WarnOnce("条件右边的数不是数字：" + tok);
                return false;
            }

            float val;
            if (left == "day") val = st.Day;
            else if (left.StartsWith("aff:") || left.StartsWith("fac:"))
            {
                int id;
                if (!int.TryParse(left.Substring(4).Trim(), out id))
                {
                    WarnOnce("条件里的 id 不是整数：" + tok);
                    return false;
                }
                val = left[0] == 'a' ? st.AffectionOf(id) : st.FactionOf(id);
            }
            else
            {
                WarnOnce("不认识的条件的左边：" + tok);
                return false;
            }

            switch (op)
            {
                case ">=": return val >= right;
                case "<=": return val <= right;
                case ">": return val > right;
                case "<": return val < right;
                case "!=": return val != right;
                default: return val == right;
            }
        }
    }

    /// <summary>效果串：把 `dialogue.effect` ／ `dialogue_option.effect` 里的指令逐条执行。</summary>
    public static class StoryEffects
    {
        /// <summary>12 篇《强制离开规则》：效果串里有没有 `leave` 指令（只写在 dialogue_option.effect）。</summary>
        public static bool HasLeave(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec)) return false;
            foreach (var raw in spec.Split(';'))
                if (((raw ?? "").Trim()) == "leave") return true;
            return false;
        }

        /// <summary>
        /// 执行效果串；返回**要接在对话后面播的台词**（现在只有「熟识度到档」的 `affection.text`）。
        /// 格式不对的指令写一行日志后跳过，不抛异常。
        /// </summary>
        public static List<string> Apply(DemoState st, string spec)
        {
            var lines = new List<string>();
            if (st == null || string.IsNullOrWhiteSpace(spec)) return lines;
            foreach (var raw in spec.Split(';'))
            {
                var tok = (raw ?? "").Trim();
                if (tok.Length == 0) continue;

                if (tok.StartsWith("flag+") || tok.StartsWith("flag-"))
                {
                    var name = tok.Substring(5).Trim();
                    if (name.Length == 0) { Warn("旗子名是空的：" + tok); continue; }
                    if (tok[4] == '+') st.Flags.Add(name);
                    else st.Flags.Remove(name);
                }
                else if (tok.StartsWith("aff:") || tok.StartsWith("fac:"))
                {
                    var isAff = tok[0] == 'a';
                    var body = tok.Substring(4).Trim();
                    int sign = body.IndexOfAny(new[] { '+', '-' });
                    if (sign <= 0) { Warn("效果要写成 aff:人物id+1 ／ fac:派系id-1：" + tok); continue; }
                    int id;
                    if (!int.TryParse(body.Substring(0, sign).Trim(), out id))
                    {
                        Warn("效果里的编号不是整数：" + tok);
                        continue;
                    }
                    if (isAff)
                    {
                        int delta;
                        if (!int.TryParse(body.Substring(sign).Trim(), out delta))
                        {
                            Warn("熟识度增减量不是整数：" + tok);
                            continue;
                        }
                        AddAffection(st, id, delta, lines);
                    }
                    else
                    {
                        if (!float.TryParse(body.Substring(sign).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var delta))
                        {
                            Warn("势力声望增减量不是数字：" + tok);
                            continue;
                        }
                        FactionEngine.AddFaction(st, id, delta);
                    }
                }
                else if (tok.StartsWith("spare:") || tok.StartsWith("report:"))
                {
                    var isSpare = tok.StartsWith("spare:");
                    var idText = tok.Substring(isSpare ? 6 : 7).Trim();
                    if (!int.TryParse(idText, out var id) || id <= 0)
                    {
                        Warn("放过／举报要写 spare:人物id ／ report:人物id：" + tok);
                        continue;
                    }
                    if (isSpare) st.SparedNpcs.Add(id);
                    else st.ReportedNpcs.Add(id);
                }
                else if (tok == "leave")
                {
                    // 12 篇：leave 由 DialogueRunner 在选项执行时识别，这里不产生额外状态
                }
                else
                {
                    Warn("不认识的效果写法：" + tok);
                }
            }
            return lines;
        }

        static readonly HashSet<string> _warned = new HashSet<string>();

        static void Warn(string msg)
        {
            if (_warned.Add(msg)) UnityEngine.Debug.LogWarning("[StoryEffects] " + msg);
        }

        /// <summary>熟识度增减（不低于 0）；达到某一档时把该档的 `text` 加进 extraLines。</summary>
        public static void AddAffection(DemoState st, int npcId, int delta, List<string> extraLines)
        {
            var oldVal = st.AffectionOf(npcId);
            var newVal = oldVal + delta;
            if (newVal < 0) newVal = 0;
            st.Affection[npcId] = newVal;
            if (newVal <= oldVal) return;
            // 只播**这次新跨过**的档（从 oldVal 到 newVal 之间）；按 need 升序，避免跳档漏句
            var rows = new List<Affection>(Tables.AffectionsOf(npcId));
            rows.Sort((a, b) => a.Need.CompareTo(b.Need));
            foreach (var a in rows)
            {
                if (a.Need <= oldVal || a.Need > newVal) continue;
                if (extraLines != null && !string.IsNullOrEmpty(a.Text)) extraLines.Add(a.Text);
            }
        }

        /// <summary>势力声望增减（夹在 −200..200；规则见 16 篇）。</summary>
        public static void AddFaction(DemoState st, int factionId, float delta)
            => FactionEngine.AddFaction(st, factionId, delta);
    }

    /// <summary>
    /// 对话运行器（12 篇「对话与选项」的最小可用版，给 11 篇先用）。
    /// 只管「播台词 → 遇选项停下 → 选完执行效果 → 跳下一段」这一条线；
    /// 界面在 `CounterScreen`：它读 <see cref="CurrentLine"/> 填气泡，读 <see cref="Options"/> 摆按钮。
    /// </summary>
    public class DialogueRunner
    {
        enum Phase { Lines, Options, Extra }

        readonly DemoState _st;
        Dialogue _cur;
        List<string> _lines = new List<string>();
        List<string> _speakers = new List<string>();
        int _idx;
        bool _effectDone;
        Phase _phase = Phase.Lines;
        int _extraNext;
        List<DialogueViewLine> _forcedLeaveExtras;

        public DialogueRunner(DemoState st) { _st = st; }

        /// <summary>把台词里的占位符（如 `{attract}`／`{items}`）换成中文；由界面层设置。</summary>
        public Func<string, string> Format;

        public bool Active { get; private set; }
        public string CurrentLine { get; private set; }
        /// <summary>当前行的说话人键（npc／player／narrator）；空＝无当前行。</summary>
        public string CurrentSpeakerKey { get; private set; }
        /// <summary>当前行在气泡上方显示的说话人标签（人物名／「你」／「旁白」）。</summary>
        public string CurrentSpeakerLabel
        {
            get
            {
                if (!Active || _cur == null || string.IsNullOrEmpty(CurrentLine)) return "";
                return DialogueSpeaker.Label(CurrentSpeakerKey, _cur.NpcId);
            }
        }
        /// <summary>12 篇《强制离开规则》：选项效果含 leave 时置真，直到界面层调用 OnLeaveClick。</summary>
        public bool PendingLeave { get; private set; }
        public List<DialogueOption> Options { get; private set; }
        public bool WaitingChoice { get { return Active && Options != null && Options.Count > 0; } }

        public void Reset()
        {
            Active = false;
            _cur = null;
            _lines.Clear();
            _speakers.Clear();
            _idx = 0;
            _effectDone = false;
            _phase = Phase.Lines;
            _extraNext = 0;
            Options = null;
            CurrentLine = "";
            CurrentSpeakerKey = "";
            PendingLeave = false;
            _forcedLeaveExtras = null;
        }

        void SetLines(List<string> lines, string speaker)
        {
            _lines = lines ?? new List<string>();
            _speakers = new List<string>();
            for (var i = 0; i < _lines.Count; i++) _speakers.Add(speaker);
            _idx = 0;
        }

        void ShowLine(int index)
        {
            _idx = index;
            CurrentLine = FormatLine(_lines[_idx]);
            CurrentSpeakerKey = _idx < _speakers.Count ? DialogueSpeaker.Normalize(_speakers[_idx]) : "npc";
        }

        /// <summary>开始一段对话（可带一句「专属入场」先导台词）。返回是否真的开播。</summary>
        public bool Start(int dialogueId, string prelude = null)
        {
            Reset();
            return Enter(dialogueId, prelude);
        }

        bool Enter(int dialogueId, string prelude = null)
        {
            var d = Tables.DialogueOf(dialogueId);
            var guard = 0;
            // 只说一次（once=1）且已经说过的：顺着 next 往后跳；next 也为 0 就什么都不播
            while (d != null && d.Once == 1 && _st.SeenDialogues.Contains(d.Id) && guard++ < 64)
                d = d.NextDialogueId > 0 ? Tables.DialogueOf(d.NextDialogueId) : null;
            if (d == null) { Active = false; return false; }

            _cur = d;
            // 11 篇（2026-12-22）：台词在 `dialogue_line` 表里，**一句一行**，按 order 排好
            _lines = new List<string>();
            _speakers = new List<string>();
            foreach (var ln in Tables.LinesOfDialogue(d.Id))
            {
                _lines.Add(ln.Text ?? "");
                _speakers.Add(DialogueSpeaker.Normalize(ln.Speaker));
            }
            _idx = 0;
            _effectDone = false;
            _phase = Phase.Lines;
            _extraNext = 0;
            Options = null;
            Active = true;
            if (!string.IsNullOrEmpty(prelude))
            {
                _lines.Insert(0, prelude);
                _speakers.Insert(0, "npc");   // 12 篇：npc.entrance 先导句按段头人物显示
            }
            if (_lines.Count == 0) { Exhausted(); return Active; }
            ShowLine(_idx);
            return true;
        }

        string FormatLine(string raw)
        {
            var s = raw ?? "";
            return Format != null ? (Format(s) ?? s) : s;
        }

        /// <summary>点一下：翻到下一句；翻完就执行效果、遇选项停下、或跳下一段。</summary>
        public void Advance()
        {
            if (!Active || _phase == Phase.Options) return;
            if (_idx + 1 < _lines.Count)
            {
                ShowLine(_idx + 1);
                return;
            }
            Exhausted();
        }

        /// <summary>台词翻完之后的去路：execute effect → extra lines → options → next → 结束。</summary>
        void Exhausted()
        {
            if (!_effectDone)
            {
                _effectDone = true;
                // 「播完」：这段台词（含效果）翻完了就记下 once=1；下一步是选项还是下一段都不影响
                if (_cur.Once == 1) _st.SeenDialogues.Add(_cur.Id);
                var extra = StoryEffects.Apply(_st, _cur.Effect);
                if (extra.Count > 0)
                {
                    SetLines(extra, "npc");
                    ShowLine(0);
                    return;
                }
            }

            if (_phase == Phase.Extra)
            {
                _phase = Phase.Lines;
                var next = _extraNext;
                _extraNext = 0;
                if (next > 0 && Enter(next)) return;
                Finish();
                return;
            }

            var opts = EligibleOptions();
            if (opts.Count > 0)
            {
                Options = opts;
                _phase = Phase.Options;
                return;
            }

            var nxt = _cur.NextDialogueId;
            if (nxt > 0 && Enter(nxt)) return;
            Finish();
        }

        void Finish()
        {
            // once=1 的对话在「播完」时记一次（中途离开重进还能接着看）
            if (_cur != null && _cur.Once == 1) _st.SeenDialogues.Add(_cur.Id);
            Active = false;
            Options = null;
            CurrentLine = "";
            CurrentSpeakerKey = "";
            _cur = null;
        }

        List<DialogueOption> EligibleOptions()
        {
            var list = new List<DialogueOption>();
            if (_cur == null) return list;
            foreach (var o in Tables.OptionsOfDialogue(_cur.Id))
            {
                if (o.Once == 1 && _st.SeenDialogues.Contains(o.Id)) continue;
                if (!FactionEngine.OptionAllowed(_st, o.Id)) continue;
                if (!StoryCond.Eval(_st, o.Cond)) continue;
                list.Add(o);
            }
            list.Sort((a, b) =>
            {
                var c = a.Order.CompareTo(b.Order);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            return list;
        }

        /// <summary>选第 index 个选项：记 once、执行选项效果、跳选项指定的下一段（0＝结束）。</summary>
        public void Choose(int index)
        {
            if (!Active || Options == null || index < 0 || index >= Options.Count) return;
            var opt = Options[index];
            Options = null;
            if (opt.Once == 1) _st.SeenDialogues.Add(opt.Id);
            var forcedLeave = StoryEffects.HasLeave(opt.Effect);
            var npcId = _cur != null ? _cur.NpcId : 0;
            var extra = StoryEffects.Apply(_st, opt.Effect);
            if (forcedLeave)
            {
                // 12 篇《强制离开规则》：整条效果串已执行；立即中止当前对话，
                // 效果串带出的到档台词交给界面层接在离场段台词之后。
                _forcedLeaveExtras = new List<DialogueViewLine>();
                foreach (var text in extra)
                    _forcedLeaveExtras.Add(new DialogueViewLine(FormatLine(text), DialogueSpeaker.Label("npc", npcId)));
                PendingLeave = true;
                Finish();
                return;
            }
            var next = opt.NextDialogueId;
            if (extra.Count > 0)
            {
                // 效果台词（如熟识度到档那一句）先播，播完再去选项指定的下一段
                SetLines(extra, "npc");
                _effectDone = true;
                _phase = Phase.Extra;
                _extraNext = next;
                ShowLine(0);
                return;
            }
            if (next > 0 && Enter(next)) return;
            if (_cur != null && _cur.Once == 1) _st.SeenDialogues.Add(_cur.Id);
            Finish();
        }

        /// <summary>取走强制离开时效果带出的到档台词（取一次后清空）。</summary>
        public List<DialogueViewLine> TakeForcedLeaveExtras()
        {
            var result = _forcedLeaveExtras ?? new List<DialogueViewLine>();
            _forcedLeaveExtras = null;
            return result;
        }

        /// <summary>
        /// 离开对话：**效果当场结算**（置旗、熟识度都不会因为少点一下而丢），台词返回给气泡慢慢翻。
        /// 离开对话不放选项（选项归到来／成交／闲聊）。
        /// </summary>
        public List<DialogueViewLine> PlayLeave(int dialogueId)
        {
            Reset();
            var d = Tables.DialogueOf(dialogueId);
            var lines = new List<DialogueViewLine>();
            if (d == null) return lines;
            var extra = StoryEffects.Apply(_st, d.Effect);
            if (d.Once == 1) _st.SeenDialogues.Add(d.Id);
            foreach (var ln in Tables.LinesOfDialogue(d.Id))
                lines.Add(new DialogueViewLine(FormatLine(ln.Text ?? ""), DialogueSpeaker.Label(ln.Speaker, d.NpcId)));
            // 12 篇：离场段效果带出的熟识度到档台词接在离场段台词之后，留在气泡里翻
            foreach (var text in extra)
                lines.Add(new DialogueViewLine(FormatLine(text), DialogueSpeaker.Label("npc", d.NpcId)));
            return lines;
        }

        /// <summary>点【窗口与立绘】时开口：取这位 NPC 满足条件、还没说过的闲聊里优先级最高的一段。</summary>
        public bool StartChat(int npcId)
        {
            Dialogue best = null;
            foreach (var d in Tables.Dialogues.Values)
            {
                if (d.NpcId != npcId || d.Kind != "chat") continue;
                if (d.Once == 1 && _st.SeenDialogues.Contains(d.Id)) continue;
                if (!FactionEngine.DialogueAllowed(_st, d.Id)) continue;
                if (!StoryCond.Eval(_st, d.TriggerCond)) continue;
                if (best == null || d.Priority > best.Priority
                    || (d.Priority == best.Priority && d.Id < best.Id)) best = d;
            }
            if (best == null) return false;
            return Start(best.Id);
        }
    }
}
