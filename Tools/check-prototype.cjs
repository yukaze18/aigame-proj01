#!/usr/bin/env node
/**
 * 交互原型验收器（无依赖，Node 22+ 自带 fetch 与 WebSocket）
 *
 * 用法：
 *   node Tools/check-prototype.cjs                     # 验收 策划/功能文档/01-店铺-交互原型.html
 *   node Tools/check-prototype.cjs <相对路径.html>      # 验收别的原型
 *   node Tools/check-prototype.cjs <文件> --no-shot     # 只跑断言，不截图
 *   node Tools/check-prototype.cjs <文件> --out <png>   # 截图另存（文档里的示意图片就从这里生成）
 *   node Tools/check-prototype.cjs <文件> --after <png> # 交互跑完再截一张（看结算后的流水等状态）
 *
 * 它做三件事（照《运营活动策划文档规范》§9.4 的四层验收里"几何 + 交互 + 像素"三层）：
 *   1. 几何：三块网格的格子数、是否越界、是否互相重叠
 *   2. 交互：缩放后落点、Alt 快捷、框选整组、背包、结算
 *   3. 像素：截图落盘（默认 _linkcheck/prototype-shot.png），人眼再看一遍
 *
 * **截图取"刚打开"的状态**（干净首屏，含控制台），所以它可以直接当文档里的版式图用：
 *   node Tools/check-prototype.cjs --out 策划/功能文档/图/01-店铺-主界面.png
 *
 * 为什么要有它：**只跑 DOM 断言不够，只看图也不够。**
 * 这一轮原型返工 40 多次，全是"看着差不多"造成的压字与裁边；量过之后一次就对了。
 */
const fs = require("node:fs");
const os = require("node:os");
const path = require("node:path");
const { spawn } = require("node:child_process");
const { pathToFileURL } = require("node:url");

const ROOT = path.resolve(__dirname, "..");
const outIdx = process.argv.indexOf("--out");
const SHOT = outIdx > 0 && process.argv[outIdx + 1]
  ? path.resolve(ROOT, process.argv[outIdx + 1])
  : path.join(ROOT, "_linkcheck", "prototype-shot.png");
const target = path.resolve(ROOT, process.argv[2] && !process.argv[2].startsWith("--")
  ? process.argv[2] : "策划/功能文档/01-店铺-交互原型.html");
const wantShot = !process.argv.includes("--no-shot");
const afterIdx = process.argv.indexOf("--after");
const AFTER = afterIdx > 0 && process.argv[afterIdx + 1]
  ? path.resolve(ROOT, process.argv[afterIdx + 1]) : null;

const CHROME = [
  process.env.CHROME_PATH,
  "C:/Program Files/Google/Chrome/Application/chrome.exe",
  "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe",
].filter(Boolean).find(p => fs.existsSync(p));
if (!CHROME) { console.error("找不到 Chrome / Edge，可设 CHROME_PATH 环境变量"); process.exit(2); }

const profile = fs.mkdtempSync(path.join(os.tmpdir(), "proto-check-"));
const chrome = spawn(CHROME, [
  "--headless", "--disable-gpu", "--disable-extensions", "--no-first-run",
  "--remote-debugging-port=0", "--user-data-dir=" + profile,
  "--window-size=1600,950", "about:blank",
], { stdio: "ignore" });

const bail = setTimeout(() => { chrome.kill(); console.error("超时：浏览器没有起来"); process.exit(2); }, 25000);

(async () => {
  // 端口由浏览器写进 profile 里的 DevToolsActivePort
  let port = "";
  for (let i = 0; i < 80 && !port; i++) {
    try { port = fs.readFileSync(path.join(profile, "DevToolsActivePort"), "utf8").split("\n")[0].trim(); }
    catch { await new Promise(r => setTimeout(r, 100)); }
  }
  const [tab] = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
  const ws = new WebSocket(tab.webSocketDebuggerUrl);
  await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = no; });

  let id = 0;
  const send = (method, params = {}) => new Promise((ok, no) => {
    const mid = ++id;
    const onMsg = ev => {
      const m = JSON.parse(ev.data);
      if (m.id !== mid) return;
      ws.removeEventListener("message", onMsg);
      m.error ? no(new Error(method + ": " + JSON.stringify(m.error))) : ok(m.result);
    };
    ws.addEventListener("message", onMsg);
    ws.send(JSON.stringify({ id: mid, method, params }));
  });

  await send("Page.enable");
  const loaded = new Promise(ok => {
    const onMsg = ev => { if (JSON.parse(ev.data).method === "Page.loadEventFired") { ws.removeEventListener("message", onMsg); ok(); } };
    ws.addEventListener("message", onMsg);
  });
  await send("Page.navigate", { url: pathToFileURL(target).href });
  await loaded;
  await new Promise(r => setTimeout(r, 300));   // 等 init() 跑完

  const { exceptionDetails, result } = await send("Runtime.evaluate", {
    awaitPromise: true, returnByValue: true,
    expression: `(async () => {
      const $ = s => document.querySelector(s);
      const all = s => [...document.querySelectorAll(s)];
      const seen = [];
      const assert = (cond, label) => { if (!cond) throw new Error(label + " —— 不成立"); seen.push(label); };
      const stage = $("#stage").getBoundingClientRect();
      const rect = s => $(s).getBoundingClientRect();

      // ① 几何：格子数 / 不越界 / 互不重叠
      const grids = [["#g-npc", 72], ["#g-counter", 72], ["#g-floor", 240]];
      grids.forEach(([sel, cells], i) => {
        const r = rect(sel);
        assert(all(sel + " .cell").length === cells, sel + " 格子数 " + cells);
        assert(r.top >= stage.top - 1 && r.bottom <= stage.bottom + 1 &&
               r.left >= stage.left - 1 && r.right <= stage.right + 1, sel + " 完整落在画布内");
        if (i) assert(rect(grids[i - 1][0]).bottom < r.top, sel + " 与上一块不重叠");
      });

      // ② 交互：缩放后落点（"命中检测必须除以缩放比"那条规则）
      const scale = stage.width / 1920;
      const at = (sel, x, y) => { const r = rect(sel); return [r.left + x * scale, r.top + y * scale]; };
      const fire = (el, type, x, y, opts = {}) =>
        el.dispatchEvent(new MouseEvent(type, { bubbles: true, clientX: x, clientY: y, ...opts }));
      const alt = sel => { const r = rect(sel); fire($(sel), "mousedown", r.left + 3, r.top + 3, { altKey: true }); };

      alt("#g-npc .item");
      assert($("#g-counter .tag") && $("#g-counter .tag").textContent === "买", "Alt 上架：打「买」标");
      assert($("#ledger .line.out"), "流水：上架后立刻列出支出（红）");
      alt("#g-counter .item");
      assert(all("#g-npc .item").length === 4, "Alt 取消：退回 NPC 柜台");
      assert(all("#ledger .line").length === 0 && $("#ledger .empty"), "拿回后流水清空");

      const a = at("#g-floor", 5, 29), b = at("#g-floor", 141, 68);
      fire($("#g-floor"), "mousedown", ...a); fire(document, "mousemove", ...b); fire(document, "mouseup", ...b);
      assert(all("#g-floor .selected").length === 2, "框选：选中 2 件");
      const head = $("#g-floor .selected").getBoundingClientRect();
      fire($("#g-floor .selected"), "mousedown", head.left + 3, head.top + 3);
      await new Promise(r => setTimeout(r, 350));                 // 等长按 300ms
      const dst = at("#g-counter", 8, 8);
      fire(document, "mousemove", ...dst); fire(document, "mouseup", ...dst);
      assert(all("#g-counter .item").length === 2, "整组拖动：落下 2 件");
      assert($("#ledger .line.in").textContent.indexOf("+360 μ") >= 0, "流水：待结算里卖出记 +360 μ（绿）");
      assert($("#ledger .line.net"), "流水：有净额一条");

      $("#btn-settle").click();
      assert($("#v-budget").textContent === "40 μ", "结算：预算扣到 40 μ");
      assert(all("#ledger .line").length === 0 && $("#ledger .empty"), "结算后流水清空");

      const bag = all("#g-floor .item").find(i => i.textContent === "背包");
      fire(bag, "dblclick", 0, 0);
      assert(all("#bag-inner .cell").length === 9, "双击背包：打开 3×3 内格");
      const src = $("#g-floor .item").getBoundingClientRect();
      fire($("#g-floor .item"), "mousedown", src.left + 3, src.top + 3);
      await new Promise(r => setTimeout(r, 350));
      const into = at("#bag-inner", 5, 5);
      fire(document, "mousemove", ...into); fire(document, "mouseup", ...into);
      assert($("#bag-inner .item"), "物品能装进背包");

      // 最后再摆一批，停在"待结算"状态：预算只剩 40 μ，所以这一件必触发折算
      const sellable = all("#g-floor .item").find(el =>
        /^(匕首|银锭|兽皮)/.test(el.textContent) && el.textContent.indexOf("买走") < 0);
      assert(sellable, "主物品栏里找得到还可卖的货");
      const sr = sellable.getBoundingClientRect();
      fire(sellable, "mousedown", sr.left + 3, sr.top + 3, { altKey: true });
      assert($("#ledger .line.in"), "流水：再摆货立刻又出现（收入绿）");
      assert($("#ledger .line.fold"), "流水：超预算出现折算行（金）");

      return "PASS  " + seen.length + " 项：\\n  " + seen.join("\\n  ");
    })()`,
  });

  if (exceptionDetails) throw new Error(exceptionDetails.exception?.description || "断言抛出异常");
  console.log(result.value);

  // 交互跑完的状态图（比如结算后的流水）：必须在所有合成事件之后截，否则会改掉模拟视口
  if (AFTER) {
    fs.mkdirSync(path.dirname(AFTER), { recursive: true });
    const shot = await send("Page.captureScreenshot", { format: "png" });
    fs.writeFileSync(AFTER, Buffer.from(shot.data, "base64"));
    console.log("截图 " + path.relative(ROOT, AFTER) + "（交互跑完的状态）");
  }

  // 截图放最后：captureBeyondViewport 会临时改掉模拟视口，先截会把后面的坐标模拟带偏。
  // 所以先刷新回干净首屏（控制台默认打开，含初始化日志），再截。
  if (wantShot) {
    const reloaded = new Promise(ok => {
      const onMsg = ev => { if (JSON.parse(ev.data).method === "Page.loadEventFired") { ws.removeEventListener("message", onMsg); ok(); } };
      ws.addEventListener("message", onMsg);
    });
    await send("Page.reload");
    await reloaded;
    await new Promise(r => setTimeout(r, 400));   // 等 init() 与 fit() 跑完
    fs.mkdirSync(path.dirname(SHOT), { recursive: true });
    const shot = await send("Page.captureScreenshot", { format: "png", captureBeyondViewport: true });
    fs.writeFileSync(SHOT, Buffer.from(shot.data, "base64"));
    console.log("截图 " + path.relative(ROOT, SHOT) + "（干净首屏）");
  }
  ws.close();
})().catch(err => { console.error("FAIL  " + err.message); process.exitCode = 1; })
  .finally(() => {
    clearTimeout(bail);
    chrome.kill();
    // 浏览器刚被杀时 profile 目录还被占着，删不掉就算了（临时目录，系统会清）
    try { fs.rmSync(profile, { recursive: true, force: true }); } catch { /* Windows: EPERM，忽略 */ }
  });
