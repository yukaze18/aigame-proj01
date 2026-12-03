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
 *   node Tools/check-prototype.cjs --stage buy|sell --out <png>  # 只摆货、截图（出文档用的面板状态图）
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
const stageIdx = process.argv.indexOf("--stage");
const STAGE = stageIdx > 0 ? process.argv[stageIdx + 1] : null;

/* 只摆货、不跑断言：用来出"面板两个状态"的文档图（对应参考图 交易/01、02） */
const STAGE_HELP = `const $=s=>document.querySelector(s);const all=s=>[...document.querySelectorAll(s)];
  const fire=(el,t,x,y,o={})=>el.dispatchEvent(new MouseEvent(t,{bubbles:true,clientX:x,clientY:y,...o}));
  const altEl=el=>{const r=el.getBoundingClientRect();fire(el,"mousedown",r.left+3,r.top+3,{altKey:true});};
  const wait=ms=>new Promise(r=>setTimeout(r,ms));`;
const STAGE_SCRIPTS = {
  // 买入态：先开业，再把客人货架上的两件货摆上台面（分区条会写"出售"）
  buy: `(async () => { ${STAGE_HELP}
    $("#shop-btn").click(); await wait(120);
    altEl($("#g-npc .item")); await wait(60);
    altEl($("#g-npc .item")); await wait(120);
    return $("#tp-mode").textContent; })()`,
  // 卖出态：开业，再摆一件客人要的（药水）+ 一件客人不要的（匕首），看灰行与需求标签
  sell: `(async () => { ${STAGE_HELP}
    $("#shop-btn").click(); await wait(120);
    altEl(all("#g-floor .item").find(el=>el.textContent.indexOf("药水")===0)); await wait(60);
    altEl(all("#g-floor .item").find(el=>el.textContent.indexOf("匕首")===0)); await wait(120);
    return $("#tp-mode").textContent; })()`,
};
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

  // 只摆货、截图（出文档图用）：跑完就退出，不做断言
  if (STAGE) {
    if (!STAGE_SCRIPTS[STAGE]) throw new Error("--stage 只认 buy / sell");
    const staged = await send("Runtime.evaluate", {
      awaitPromise: true, returnByValue: true, expression: STAGE_SCRIPTS[STAGE],
    });
    if (staged.exceptionDetails) throw new Error("摆货失败：" + (staged.exceptionDetails.exception?.description || ""));
    console.log("已摆出「" + STAGE + "」态，面板分区条＝" + staged.result.value);
    if (wantShot) {
      fs.mkdirSync(path.dirname(SHOT), { recursive: true });
      const pic = await send("Page.captureScreenshot", { format: "png", captureBeyondViewport: true });
      fs.writeFileSync(SHOT, Buffer.from(pic.data, "base64"));
      console.log("截图 " + path.relative(ROOT, SHOT));
    }
    ws.close();
    return;
  }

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

      const altEl = el => { const r = el.getBoundingClientRect(); fire(el, "mousedown", r.left + 3, r.top + 3, { altKey: true }); };

      // ⓪ 展示柜＝物品栏：开业前把货拖进去（10×6＝60 格）
      assert(all("#g-display .cell").length === 60, "展示柜 10 × 6 ＝ 60 格");
      assert($("#trade-panel").classList.contains("hidden"), "台面空：面板自动收起（留着【交易详情】入口）");
      const hide = all("#g-floor .item").find(el => el.textContent.indexOf("兽皮") === 0);
      const hr = hide.getBoundingClientRect();
      fire(hide, "mousedown", hr.left + 3, hr.top + 3);
      await new Promise(r => setTimeout(r, 350));
      const caseSpot = at("#g-display", 5, 5);
      fire(document, "mousemove", ...caseSpot); fire(document, "mouseup", ...caseSpot);
      assert($("#g-display .item"), "展示柜能拖入物品（营业前备货）");
      assert($("#v-case").textContent === "1", "展示柜计数＝1 件");

      // ① 开业：白天必须手动点【开业】，第一位客人才上场（照参考图右上）
      assert($("#tp-mode").textContent === "未开业", "开门前：面板「未开业」");
      assert($("#v-left").textContent === "1", "开门前：剩余客人显示 1");
      assert($("#shop-btn").textContent === "开业", "开门前：按钮是【开业】");
      $("#shop-btn").click();
      assert($("#shop-btn").textContent === "结束营业", "开业后：按钮变【结束营业】");
      assert($("#tp-mode").textContent === "无可交易", "开业后：面板进入可交易判断（台面空）");
      assert($("#console").textContent.indexOf("展示柜锁定 1 件") >= 0, "开业时锁定展示柜（写进日志）");
      $("#shop-btn").click();
      assert($("#tp-mode").textContent === "无可交易", "还有客人没走：结束营业被拦住（仍在营业中）");

      // ② 空台面：面板无可交易
      assert($("#tp-name").textContent === "药剂商 · 米拉", "面板显示客人名字");
      assert($("#tp-mode").textContent === "无可交易", "空台面：面板无可交易");
      assert($("#tp-list .tp-empty"), "空台面：列表显示提示");

      // ③ 买入优先：台面上有客人的货 → 面板进买入态（分区条写客人的动作）
      alt("#g-npc .item");
      assert($("#tp-mode").textContent === "出售", "买入态：分区条写「出售」（客人在卖）");
      assert(!$("#trade-panel").classList.contains("hidden"), "台面从空变有货：面板自动展开");
      assert($("#tp-total-label").textContent === "你的资金", "买入态：合计口径＝你的资金");
      assert($("#tp-btn").textContent === "购买 1 物品", "买入态：主按钮＝购买 1 物品");
      assert($("#tp-needs").textContent === "", "买入态不显示客人需求");
      assert(all("#tp-list .tp-row").length === 1, "买入态列表列出 1 件客货");
      // 买入态：修正行全是默认 → 不列来源块
      fire($("#tp-list .tp-row"), "click", 0, 0);
      assert(all("#tp-list .tp-detail").length === 0, "买入态：没有非默认来源 → 不列来源块");
      const rowH = $("#tp-list .tp-row").getBoundingClientRect().height;
      assert(rowH * 8 <= $("#tp-list").clientHeight + 1, "列表高度能同时列 8 个物品（" + Math.round($("#tp-list").clientHeight / rowH) + " 行）");
      alt("#g-counter .item");
      assert($("#tp-mode").textContent === "无可交易", "拿回后：面板回到无可交易");
      assert($("#trade-panel").classList.contains("hidden"), "台面从有货变空：面板自动收起");

      // ③ 卖出态：框选两件客人要的货，整组拖上台面
      const a = at("#g-floor", 5, 29), b = at("#g-floor", 141, 68);
      fire($("#g-floor"), "mousedown", ...a); fire(document, "mousemove", ...b); fire(document, "mouseup", ...b);
      assert(all("#g-floor .selected").length === 2, "框选：选中 2 件");
      const head = $("#g-floor .selected").getBoundingClientRect();
      fire($("#g-floor .selected"), "mousedown", head.left + 3, head.top + 3);
      await new Promise(r => setTimeout(r, 350));                 // 等长按 300ms
      const dst = at("#g-counter", 8, 8);
      fire(document, "mousemove", ...dst); fire(document, "mouseup", ...dst);
      assert(all("#g-counter .item").length === 2, "整组拖动：落下 2 件");
      assert($("#tp-mode").textContent === "购买", "卖出态：分区条写「购买」（客人在买）");
      assert($("#tp-total-label").textContent === "顾客预算", "卖出态：合计口径＝顾客预算");
      assert($("#tp-needs .chip"), "卖出态：显示客人需要的类型");
      assert($("#tp-list .tp-item.sel .tp-src").textContent === "市场与商人", "卖出态默认选中第一件，来源条＝市场与商人");
      assert(all("#tp-list .tp-detail").length === all("#tp-list .tp-item").length, "卖出态：每一件都列出自己的来源块（2 / 2）");
      const modsText = all("#tp-list .tp-mod").map(el => el.textContent).join("｜");
      assert(modsText.indexOf("商店默认加价") >= 0, "来源块里有「商店默认加价」");
      assert(modsText.indexOf("客人需求") < 0 && modsText.indexOf("环境事件") < 0, "默认值不显示（客人需求 / 环境事件）");
      assert(!document.getElementById("ledger"), "面板里没有流水区（照参考图去掉）");
      assert($("#v-total").textContent === "414 μ", "卖出态：总计 414 μ（2×207，已含商店默认加价）");
      assert($("#v-excess").textContent.indexOf("超出") === 0, "两件一起卖：超出预算会写出来");

      // 面板内部三段不许互相压（这里踩过：合计区被主按钮盖住一截）
      const tpTot = document.querySelector(".tp-totals").getBoundingClientRect();
      const tpBtn = $("#tp-btn").getBoundingClientRect();
      const tpList = $("#tp-list").getBoundingClientRect();
      assert(tpList.bottom <= tpTot.top + 1, "面板：清单不压合计区（" + Math.round(tpList.bottom) + " ≤ " + Math.round(tpTot.top) + "）");
      assert(tpTot.bottom <= tpBtn.top + 1, "面板：合计区不压主按钮（" + Math.round(tpTot.bottom) + " ≤ " + Math.round(tpBtn.top) + "）");

      // ④ 顾客不要的货：可以摆上台面，但灰掉、不给价、不计入总计、不进结算
      const dagger = all("#g-floor .item").find(el => el.textContent.indexOf("匕首") === 0);
      assert(dagger, "主物品栏里找得到客人不要的货（匕首）");
      altEl(dagger);
      assert($("#tp-list .tp-row.off"), "不要的货：列表里标灰");
      assert($("#tp-list .tp-row.off .pr").textContent === "—", "不要的货：不给价");
      assert($("#v-total").textContent === "414 μ", "不要的货：不计入总计（仍是 414 μ）");
      assert($("#tp-btn").textContent === "出售 2 物品", "不要的货：不进结算件数");
      assert(!$("#tp-list .tp-item .tp-row.off + .tp-detail"), "不要的货：不展开价格来源");

      // ⑤ 单次只结一批：拿回一件 → 这一批只剩 1 件要的 + 1 件不要的
      const potionOnCounter = all("#g-counter .item").find(el => el.textContent.indexOf("药水") === 0);
      assert(potionOnCounter, "台面上找到一件客人要的货（药水）");
      altEl(potionOnCounter);
      assert($("#v-total").textContent === "207 μ", "拿回一件后：总计降到 207 μ");
      assert($("#tp-btn").textContent === "出售 1 物品", "拿回一件后：主按钮＝出售 1 物品");

      $("#tp-btn").click();
      assert($("#v-total-money").textContent === "193 μ", "结算：预算扣到 193 μ");
      assert(all("#g-counter .item").length === 1, "结算后：不要的那件仍留在台面");
      assert($("#tp-mode").textContent === "不可交易", "剩的货客人都不收：面板「不可交易」");
      assert(all("#tp-list .tp-row.off").length === 1, "不可交易时：货仍然列在面板里（标灰）");
      assert($("#tp-btn").textContent === "不可交易", "不可交易时：主按钮写「不可交易」");

      // 面板可以收起；收起后柜台右侧留【交易详情】；重开时状态与收起前一致
      fire($("#tp-close"), "click", 0, 0);
      assert($("#trade-panel").classList.contains("hidden"), "点 ✕：面板收起");
      assert($("#tp-open").style.display === "flex", "面板收起后：柜台右侧出现【交易详情】");
      fire($("#tp-open"), "click", 0, 0);
      assert(!$("#trade-panel").classList.contains("hidden"), "点【交易详情】：面板重新展开");
      assert($("#tp-mode").textContent === "不可交易", "重开后面板状态与收起前一致");

      const bag = all("#g-floor .item").find(i => i.textContent === "背包");
      fire(bag, "dblclick", 0, 0);
      assert(all("#bag-inner .cell").length === 9, "双击背包：打开 3×3 内格");
      const intoBag = all("#g-floor .item").find(el => el.textContent.indexOf("银锭") === 0);   // 指定一件，别把后面要用的药水吞了
      assert(intoBag, "主物品栏里有银锭（拿它试装包）");
      const src = intoBag.getBoundingClientRect();
      fire(intoBag, "mousedown", src.left + 3, src.top + 3);
      await new Promise(r => setTimeout(r, 350));
      const into = at("#bag-inner", 5, 5);
      fire(document, "mousemove", ...into); fire(document, "mouseup", ...into);
      assert($("#bag-inner .item"), "物品能装进背包");

      // ⑥ 最后再摆一批（1 件要的 + 1 件不要的），停在卖出态——文档的图就截这个状态
      altEl(all("#g-floor .item").find(el => el.textContent.indexOf("药水") === 0));
      altEl($("#g-display .item"));   // 展示柜里的货开盘后也能搬出来卖
      assert($("#v-case").textContent === "0", "从展示柜搬走：计数回到 0（当天锁定的加成不变）");
      assert($("#tp-mode").textContent === "购买" && $("#tp-list .tp-row.off"), "重摆后：卖出态回来，不要的仍标灰");
      assert($("#tp-list .tp-item.sel .tp-src"), "重摆后：选中件仍展开价格来源");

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
