#!/usr/bin/env node
/**
 * 交互原型验收器（无依赖，Node 22+ 自带 fetch 与 WebSocket）
 *
 * 用法：
 *   node Tools/check-prototype.cjs                     # 验收 策划/功能文档/01-店铺-交互原型.html
 *   node Tools/check-prototype.cjs <相对路径.html>      # 按文件名自动选 profile（含 "02-" → 02 篇）
 *   node Tools/check-prototype.cjs --profile 02        # 显式指定 profile（01 / 02）
 *   node Tools/check-prototype.cjs <文件> --no-shot     # 只跑断言，不截图
 *   node Tools/check-prototype.cjs <文件> --out <png>   # 截图另存（文档里的示意图片就从这里生成）
 *   node Tools/check-prototype.cjs <文件> --after <png> # 交互跑完再截一张
 *   node Tools/check-prototype.cjs --stage buy|sell --out <png>       # 01 篇：面板两个状态
 *   node Tools/check-prototype.cjs --profile 02 --stage detail --out <png>   # 02 篇：物品详情卡
 *   node Tools/check-prototype.cjs --profile 02 --stage trash  --out <png>   # 02 篇：垃圾桶与红点
 *
 * 它做三件事（照《运营活动策划文档规范》§9.4 的四层验收里"几何 + 交互 + 像素"三层）：
 *   1. 几何：格子数、是否越界、是否互相重叠、容器窗口尺寸与位置
 *   2. 交互：缩放后落点、单击/双击分派、容器开合与位置记忆、附魔与容量、右键两种菜单、
 *            整理排序、丢弃与过夜清空、满仓三档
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
const NL = "String.fromCharCode(10)";        /* 断言脚本里换行不用转义，避免多层转义打架 */
const outIdx = process.argv.indexOf("--out");
const SHOT = outIdx > 0 && process.argv[outIdx + 1]
  ? path.resolve(ROOT, process.argv[outIdx + 1])
  : path.join(ROOT, "_linkcheck", "prototype-shot.png");
const targetArg = process.argv[2] && !process.argv[2].startsWith("--") ? process.argv[2] : null;
const stageIdx = process.argv.indexOf("--stage");
const STAGE = stageIdx > 0 ? process.argv[stageIdx + 1] : null;
const profileIdx = process.argv.indexOf("--profile");
const PROFILE_ARG = profileIdx > 0 ? process.argv[profileIdx + 1] : null;
/* 默认文件：给了 --profile 就用那个 profile 的原型文件 */
const DEFAULT_TARGET = (PROFILE_ARG && { "01":"策划/功能文档/01-店铺-交互原型.html",
                                          "02":"策划/功能文档/02-物品与背包-交互原型.html",
                                          "04":"策划/功能文档/04-日程结算与商会管理费-交互原型.html",
                                          "15":"策划/功能文档/15-夜晚行动-交互原型.html",
                                          "18":"策划/功能文档/18-存档系统-交互原型.html" }[PROFILE_ARG])
  || "策划/功能文档/01-店铺-交互原型.html";
const target = path.resolve(ROOT, targetArg || DEFAULT_TARGET);
const wantShot = !process.argv.includes("--no-shot");

/* 只摆货、不跑断言：用来出"面板两个状态"的文档图 */
const STAGE_HELP = `const $=s=>document.querySelector(s);const all=s=>[...document.querySelectorAll(s)];
  const fire=(el,t,x,y,o={})=>el.dispatchEvent(new MouseEvent(t,{bubbles:true,clientX:x,clientY:y,...o}));
  const altEl=el=>{const r=el.getBoundingClientRect();fire(el,"mousedown",r.left+3,r.top+3,{altKey:true});};
  const wait=ms=>new Promise(r=>setTimeout(r,ms));`;

/* 01 篇：摆货态（照旧） */
const STAGE_01 = {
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

/* 02 篇：先算一次"容量 3/5"，再把鼠标停在附魔石上出详情卡 */
const STAGE_02 = {
  detail: `(async () => { ${STAGE_HELP}
    const el=it=>document.querySelector('.item[data-id="'+it.id+'"]');
    const stone=window.PROTO.api.byName("附魔石"), sword=window.PROTO.api.byName("长剑");
    let r=el(stone).getBoundingClientRect(); fire(el(stone),"click",r.left+4,r.top+4); await wait(30);
    r=el(sword).getBoundingClientRect(); fire(el(sword),"click",r.left+4,r.top+4); await wait(30);
    fire(el(sword),"click",r.left+4,r.top+4); await wait(60);
    const s=el(stone).getBoundingClientRect();
    fire(el(stone),"mousemove",s.left+s.width/2,s.top+s.height/2);
    await wait(520);
    return "容量 " + stone.charge + "/" + stone.chargeMax + " ｜ 详情卡：" + $("#card").textContent; })()`,
  trash: `(async () => { ${STAGE_HELP}
    const el=it=>document.querySelector('.item[data-id="'+it.id+'"]');
    const bottle=window.PROTO.api.byName("空瓶");
    let r=el(bottle).getBoundingClientRect();
    fire(el(bottle),"mousemove",r.left+r.width/2,r.top+r.height/2); await wait(30);
    document.dispatchEvent(new KeyboardEvent("keydown",{key:"Delete",bubbles:true}));
    await wait(60);
    const t=el(bottle).getBoundingClientRect();
    fire(el(bottle),"mousemove",t.left+t.width/2,t.top+t.height/2);
    await wait(520);
    return "桶里 " + window.PROTO.api.itemsIn("trash").length + " 件 ｜ 详情卡：" + $("#card").textContent; })()`,
};

/* ==========================================================================
   02 篇断言：要求 1–10 每条至少一条（几何 + 交互）
   ========================================================================== */
const ASSERT_02 = `(async () => {
  const $ = s => document.querySelector(s);
  const all = s => [...document.querySelectorAll(s)];
  const seen = [];
  const assert = (cond, label) => { if (!cond) throw new Error(label + " —— 不成立"); seen.push(label); };
  const near = (a, b, tol) => Math.abs(a - b) <= (tol === undefined ? 1 : tol);   /* 缩放后的像素允许 ±1 */
  const wait = ms => new Promise(r => setTimeout(r, ms));
  const nl = ${NL};
  const stage = $("#stage").getBoundingClientRect();
  const scale = stage.width / 1920;
  const rect = s => (typeof s === "string" ? $(s) : s).getBoundingClientRect();
  const sx = cx => (cx - stage.left) / scale, sy = cy => (cy - stage.top) / scale;
  const fire = (el, t, x, y, o = {}) =>
    el.dispatchEvent(new MouseEvent(t, { bubbles:true, cancelable:true, clientX:x, clientY:y, ...o }));
  const key = k => document.dispatchEvent(new KeyboardEvent("keydown", { key:k, bubbles:true, cancelable:true }));
  const P = window.PROTO, S = P.state;
  assert(P && P.version === "02", "原型暴露 PROTO（version=02）");
  const el = it => $('.item[data-id="' + it.id + '"]');
  const els = n => all('.item[data-name="' + n + '"]');
  const gridEl = k => $("#g-" + k);
  const cellPt = (k, c, r) => {
    const g = gridEl(k), b = g.getBoundingClientRect(), cs = +g.dataset.cell, gp = +g.dataset.gap;
    return [b.left + (c * (cs + gp) + cs / 2) * scale, b.top + (r * (cs + gp) + cs / 2) * scale];
  };
  const cellEl = (k, c, r) => gridEl(k).children[r * P.REGIONS[k].cols + c];
  const winPt = (win, c, r) => {
    const g = win.querySelector(".win-grid"), b = g.getBoundingClientRect(), cs = +g.dataset.cell, gp = +g.dataset.gap;
    return [b.left + (c * (cs + gp) + cs / 2) * scale, b.top + (r * (cs + gp) + cs / 2) * scale];
  };
  const grabOf = (it, cx, cy) => {
    const g = gridEl(it.region), b = g.getBoundingClientRect(), cs = +g.dataset.cell, gp = +g.dataset.gap;
    const fp = P.api.footprint(it);
    const c = Math.max(0, Math.min(fp.W - 1, Math.floor((cx - b.left) / scale / (cs + gp)) - it.col));
    const r = Math.max(0, Math.min(fp.H - 1, Math.floor((cy - b.top) / scale / (cs + gp)) - it.row));
    return { c:c, r:r };
  };
  const pressOf = it => { const r = rect(el(it)); return [r.left + r.width / 2, r.top + r.height / 2]; };
  const dragToPt = async (it, pt, opts = {}) => {
    const from = pressOf(it);
    fire(el(it), "mousedown", from[0], from[1], opts);
    fire(document, "mousemove", from[0] + 8, from[1] + 8, opts);
    await wait(8);
    fire(document, "mousemove", pt[0], pt[1], opts);
    if (opts.rotate) { key(opts.rotate); await wait(4); fire(document, "mousemove", pt[0] + 1, pt[1] + 1, opts); }
    fire(document, "mouseup", pt[0], pt[1], opts);
    await wait(8);
  };
  const labels = () => all("#menu .menu-item").map(e => e.textContent);
  const clickMenu = async act => { fire($('#menu .menu-item[data-act="' + act + '"]'), "click", 0, 0); await wait(8); };
  const ctx = async (targetEl, pt) => { fire(targetEl, "contextmenu", pt[0], pt[1]); await wait(8); };
  const toastText = () => { const t = all("#toasts .toast"); return t.length ? t[t.length - 1].textContent : ""; };
  const consoleText = () => $("#console").textContent;
  const demo = async k => { $('#demo [data-demo="' + k + '"]').click(); await wait(20); };
  const localCells = it => {
    const e = el(it);
    return e.dataset.cells.split(";").map(t => { const p = t.split(","); return [+p[0] - it.col, +p[1] - it.row]; })
      .sort((a, b) => a[0] - b[0] || a[1] - b[1]).map(p => p.join(",")).join(";");
  };
  const cellCorner = (k, c, r, which) => {
    const g = gridEl(k), b = g.getBoundingClientRect(), cs = +g.dataset.cell, gp = +g.dataset.gap;
    const x = c * (cs + gp) + (which === "br" ? cs + gp - 1 : 1), y = r * (cs + gp) + (which === "br" ? cs + gp - 1 : 1);
    return [b.left + x * scale, b.top + y * scale];
  };
  const marquee = async (k, c1, r1, c2, r2) => {
    const a = cellCorner(k, c1, r1, "tl"), b = cellCorner(k, c2, r2, "br");
    fire(cellEl(k, c1, r1), "mousedown", a[0], a[1]);
    fire(document, "mousemove", b[0], b[1]);
    fire(document, "mouseup", b[0], b[1]);
    await wait(10);
  };
  const closeAllWins = async () => { let n = all("#wins .win").length; while (n-- > 0) { key("Escape"); await wait(6); } };
  const hover = async (targetEl, pt, ms) => {
    fire(targetEl, "mousemove", pt[0], pt[1]);
    await wait(ms === undefined ? 460 : ms);
  };

  /* ---------- ⓪ 几何 ＋ 场景声明（要求 10） ---------- */
  assert(all("#g-floor .cell").length === 240, "店铺主物品栏 24 × 10 ＝ 240 格");
  assert(all("#g-counter .cell").length === 72, "交易柜台 18 × 4 ＝ 72 格");
  assert(all("#g-npc .cell").length === 72, "NPC 物品柜台 18 × 4 ＝ 72 格");
  assert(all("#g-display .cell").length === 60, "展示柜 10 × 6 ＝ 60 格");
  assert(all("#g-trash .cell").length === 12, "垃圾桶 6 × 2 ＝ 12 格");
  const zs = ["#g-floor", "#g-counter", "#g-npc", "#g-display", "#trash-zone"];
  zs.forEach(id => {
    const r = rect(id);
    assert(r.top >= stage.top - 1 && r.bottom <= stage.bottom + 1 && r.left >= stage.left - 1 && r.right <= stage.right + 1,
      id + " 完整落在画布内");
  });
  for (let i = 0; i < zs.length; i++) for (let j = i + 1; j < zs.length; j++) {
    const A = rect(zs[i]), B = rect(zs[j]);
    assert(A.right <= B.left + 1 || B.right <= A.left + 1 || A.bottom <= B.top + 1 || B.bottom <= A.top + 1,
      zs[i] + " 与 " + zs[j] + " 不重叠");
  }
  const tr = rect("#trash-zone");
  assert(near(sx(tr.left), 200), "垃圾桶 左 200［" + sx(tr.left).toFixed(1) + "］");
  assert(near(sy(stage.bottom) - sy(tr.bottom), 68), "垃圾桶 下 68［" + (sy(stage.bottom) - sy(tr.bottom)).toFixed(1) + "］");
  assert(Math.round(tr.width / scale) === 176 && Math.round(tr.height / scale) === 72, "垃圾桶桶身 176 × 72（6×2 格 26 ＋ 边距 10）");
  assert($("#scene-decl"), "界面上有「场景声明」区块：区域由场景声明、物品系统提供规则");
  ["floor", "counter", "npc_counter", "display", "trash", "signboard", "station"].forEach(k =>
    assert($('#scene-decl [data-region="' + k + '"]'), "场景声明里列出区域 key " + k));
  assert(all(".grid[data-scene='shop']").length === 5, "5 片格子都标了 data-scene=shop");
  assert(all(".grid[data-region]").map(e => e.dataset.region).join(",") === "display,npc_counter,counter,floor,trash",
    "格子带各自区域的 key，与 02 篇《区域与格子配置》一致");
  assert($("#scene-decl").textContent.indexOf("携带区") >= 0, "声明里写明外出场景的携带区由那个场景声明");
  assert($("#scene-decl").textContent.indexOf("inner_grid") >= 0, "声明里写明容器内网格由物品自己的 inner_grid 声明");

  /* ---------- ① 形状＝外接矩形挖掉 shape_holes（要求 1） ---------- */
  const fish = P.api.byName("鱼形护符");
  assert(fish.w === 3 && fish.h === 2 && fish.holes.length === 2, "鱼形护符：外接 3×2 ＋ shape_holes 2,2;3,2（掏掉 2 格）");
  const fishEl = el(fish);
  assert(fishEl.querySelectorAll(".cellblk").length === 4, "鱼形护符按挖空后占 4 格（6 − 2）");
  assert(localCells(fish) === "0,0;0,1;1,0;2,0", "掏空后的形状＝上排 3 格 ＋ 下排最左 1 格");
  const hasCell = cs => [...fishEl.querySelectorAll(".cellblk")].some(b => b.dataset.cell === cs);
  assert(!hasCell("1,1") && !hasCell("2,1"), "掏空的 (列,行)＝2,2 与 3,2 两格没有格子块");
  assert(hasCell("0,0") && hasCell("1,0") && hasCell("2,0") && hasCell("0,1"), "上排 3 格 ＋ 下排最左 1 格都在");
  assert(Math.round(rect(fishEl).width / scale) === 3 * 32 + 2 * 2, "外接矩形宽 ＝ 3 × 32 ＋ 2 × 2（格 32、间隙 2）");
  assert(Math.round(rect(fishEl).height / scale) === 2 * 32 + 1 * 2, "外接矩形高 ＝ 2 × 32 ＋ 1 × 2");
  /* 掏空的格子是空格：1×1 能落进去 */
  const bottleA = els("空瓶")[0];
  const bottleAId = +bottleA.dataset.id;
  await dragToPt(P.api.byId(bottleAId), cellPt("floor", fish.col + 1, fish.row + 1));
  const bottleIn = P.api.byId(bottleAId);
  assert(bottleIn.col === fish.col + 1 && bottleIn.row === fish.row + 1, "掏空的格子是空格：1×1 能落进鱼形护符的洞里");
  assert(P.api.itemsOverlap("floor") === 0, "落进洞里不算与他人的占格冲突（占格按挖空判）");
  /* 洞罩住别的东西：鱼形护符能套上去 */
  const bottleB = els("空瓶")[1];
  const bottleBId = +bottleB.dataset.id;
  await dragToPt(P.api.byId(bottleBId), cellPt("floor", 1, 8));
  const fish2 = P.api.byName("鱼形护符");
  const gFish = grabOf(fish2, pressOf(fish2)[0], pressOf(fish2)[1]);
  await dragToPt(fish2, cellPt("floor", 0 + gFish.c, 7 + gFish.r));
  assert(fish2.col === 0 && fish2.row === 7, "鱼形护符能移到位：它的洞正好罩住那件 1×1（按挖空判）");
  assert(P.api.byId(bottleBId).col === 1 && P.api.byId(bottleBId).row === 8, "被罩住的那件留在洞里，没被挤掉");
  assert(P.api.itemsOverlap("floor") === 0, "套上去之后仍然没有格子的真重叠");
  /* Q／E 旋转：形状跟着转（两次换向回到原形；一次换向得到 2×3 的竖条） */
  const fish3 = P.api.byName("鱼形护符");
  const from3 = pressOf(fish3);
  fire(el(fish3), "mousedown", from3[0], from3[1]);
  fire(document, "mousemove", from3[0] + 8, from3[1] + 8);
  await wait(8);
  let aim = cellPt("floor", 5, 7);
  fire(document, "mousemove", aim[0], aim[1]);
  key("e"); await wait(4);
  fire(document, "mousemove", aim[0] + 1, aim[1] + 1);
  const db1 = rect("#dropbox");
  assert(Math.round(db1.width / scale) === 2 * 32 + 1 * 2 && Math.round(db1.height / scale) === 3 * 32 + 2 * 2,
    "按 E 换向：落点框外接矩形转置成 2 × 3");
  assert(all("#dropbox .dropcell").length === 4, "换向后落点框仍是 4 格（掏空同步换算）");
  key("e"); await wait(4);
  fire(document, "mousemove", aim[0] + 2, aim[1] + 2);
  const db2 = rect("#dropbox");
  assert(Math.round(db2.width / scale) === 3 * 32 + 2 * 2 && Math.round(db2.height / scale) === 2 * 32 + 1 * 2,
    "再按 E：落点框回到 3 × 2");
  fire(document, "mouseup", aim[0] + 2, aim[1] + 2);
  await wait(8);
  const fish4 = P.api.byName("鱼形护符");
  assert(fish4.rot === 2 && localCells(fish4) === "0,1;1,1;2,0;2,1", "两次 E＝转 180°：外接矩形回到 3×2，掏空换成「下排 3 格 ＋ 上排最右 1 格」");
  assert(fish4.col === 4 && fish4.row === 7, "旋转落格：锚点 ＝ 目标格 − 抓取格");
  const from4 = pressOf(fish4);
  fire(el(fish4), "mousedown", from4[0], from4[1]);
  fire(document, "mousemove", from4[0] + 8, from4[1] + 8);
  await wait(8);
  aim = cellPt("floor", 8, 8);
  fire(document, "mousemove", aim[0], aim[1]);
  key("e"); await wait(6);
  fire(document, "mousemove", aim[0] + 1, aim[1] + 1);
  fire(document, "mouseup", aim[0] + 1, aim[1] + 1);
  await wait(8);
  const fish5 = P.api.byName("鱼形护符");
  assert(fish5.rot === 3 && localCells(fish5) === "0,0;0,1;0,2;1,2", "换向一次落格：外接矩形 2×3、掏空换算成左侧竖条");
  assert(fish5.col === 8 && fish5.row === 7, "旋转后按新朝向落格（外接矩形与掏空一起换算）");
  assert(P.api.itemsOverlap("floor") === 0, "旋转落格后仍然没有真重叠");

  /* ---------- ② 容器三种类型 ＋ 魔法物品（要求 2） ---------- */
  let bag, pouch, storage, sword, armor;
  const refs = () => {
    bag = P.api.byName("旅行背包"); pouch = P.api.byName("魔法口袋"); storage = P.api.byName("储藏区");
    sword = P.api.byName("长剑"); armor = P.api.byName("皮甲");
  };
  refs();
  assert(P.KIND_LABEL[bag.containerKind] === "背包" && P.KIND_LABEL[pouch.containerKind] === "魔法口袋"
    && P.KIND_LABEL[storage.containerKind] === "储藏区", "容器类型三种：backpack／storage／magic_pouch");
  assert(storage.slot.join(",") === "floor", "储藏区 slot_kinds=floor（进不了任何容器）");
  await demo("reset");
  refs();
  await closeAllWins();
  let bagWin;
  /* 普通物品 → 背包：可以 */
  bagWin = P.api.openContainer(bag); await wait(10);
  const b1 = els("空瓶")[0], b1Id = +b1.dataset.id;
  await dragToPt(P.api.byId(b1Id), winPt(bagWin, 0, 0));
  assert(P.api.byId(b1Id).region === "c" + bag.id, "普通物品能装进背包（主物品栏 ↔ 容器内网格）");
  assert(P.api.itemsIn("c" + bag.id).length === 1, "背包里 1 件");
  const crystal = P.api.byName("魔法水晶");
  await dragToPt(crystal, winPt(bagWin, 2, 0));
  assert(crystal.region === "floor", "魔法物品进背包／储藏区：弹回原处，放不进");
  assert(toastText() === "魔法物品只能放进魔法口袋", "魔法物品进背包：飘字「魔法物品只能放进魔法口袋」");
  await dragToPt(storage, winPt(bagWin, 4, 4));
  assert(storage.region === "floor", "储藏区进容器：弹回原处");
  assert(toastText() === "这个东西进不了容器", "slot_kinds 不含 container：飘字「这个东西进不了容器」");
  const hideAlt = P.api.byName("兽皮");
  fire(el(hideAlt), "mousedown", pressOf(hideAlt)[0], pressOf(hideAlt)[1], { altKey:true }); await wait(10);
  assert(hideAlt.region === "counter", "Alt＋左键＝快捷上架（固定去处：主物品栏 → 交易柜台）");
  await closeAllWins();
  /* 普通物品 → 魔法口袋：不行 */
  const pouchWin = P.api.openContainer(pouch); await wait(10);
  const b2 = els("空瓶")[0], b2Id = +b2.dataset.id;
  await dragToPt(P.api.byId(b2Id), winPt(pouchWin, 0, 0));
  assert(P.api.byId(b2Id).region === "floor", "普通物品进魔法口袋：弹回原处");
  assert(toastText() === "魔法口袋只装魔法物品", "普通物品进魔法口袋：飘字「魔法口袋只装魔法物品」");
  await dragToPt(crystal, winPt(pouchWin, 1, 0));
  assert(crystal.region === "c" + pouch.id, "魔法物品只能进魔法口袋：换魔法口袋就装得进");
  await closeAllWins();
  const storageWin = P.api.openContainer(storage); await wait(10);
  assert(storageWin.querySelectorAll(".win-grid .cell").length === 100, "储藏区内网格 10 × 10 ＝ 100 格");
  await closeAllWins();

  /* ---------- ③ 容器窗口：单击开、多开、拖动、位置记忆、✕／Esc（要求 3） ---------- */
  await demo("reset");
  refs();
  assert(all("#wins .win").length === 0, "初始没有容器窗口");
  fire(el(bag), "click", pressOf(bag)[0], pressOf(bag)[1]); await wait(10);
  assert(all("#wins .win").length === 1, "单击容器＝打开（窗口 1 个）");
  bagWin = $('#wins .win[data-item-id="' + bag.id + '"]');
  assert(!!bagWin, "打开的是旅行背包的窗口");
  assert(bagWin.querySelector(".win-title").textContent === "旅行背包（背包） 0/36", "标题＝容器名（容器类型） 占用/总格数");
  assert(Math.round(rect(bagWin).width / scale) === 6 * 32 + 24, "容器窗口宽 ＝ 列数 × 32 ＋ 24 ＝ 216");
  assert(Math.round(rect(bagWin).height / scale) === 36 + 6 * 32 + 24 + 40, "容器窗口高 ＝ 36 ＋ 行数 × 32 ＋ 24 ＋ 40 ＝ 292");
  assert(bagWin.querySelectorAll(".win-grid .cell").length === 36, "内网格 6 × 6 ＝ 36 格");
  assert(near(sx(rect(bagWin).left), (1920 - 216) / 2, 2), "首次打开：窗口居中");
  fire(el(bag), "click", pressOf(bag)[0], pressOf(bag)[1]); await wait(10);
  assert(all("#wins .win").length === 1, "再点同一件容器：窗口保持打开（单击＝打开，不关闭）");
  fire(el(pouch), "dblclick", pressOf(pouch)[0], pressOf(pouch)[1]); await wait(10);
  assert(all("#wins .win").length === 2, "双击容器＝打开界面（背包／魔法口袋／储藏区一样，双击与单击等价）");
  assert(pouch.equipped !== true && S.equippedId === null, "双击容器不当作装备：装备走右键菜单「装备／取消装备」");
  const pouchWin2 = $('#wins .win[data-item-id="' + pouch.id + '"]');
  assert(pouchWin2.querySelector(".win-title").textContent === "魔法口袋（魔法口袋） 0/16", "魔法口袋标题＝魔法口袋（魔法口袋） 0/16");
  assert(Math.round(rect(pouchWin2).height / scale) === 36 + 4 * 32 + 24 + 40, "魔法口袋窗口高 ＝ 36 ＋ 4×32 ＋ 24 ＋ 40 ＝ 228");
  assert(near(sx(rect(pouchWin2).left) - sx(rect(bagWin).left), 24, 2), "新开的窗口偏移 24px（不叠在正上方）");
  assert(pouchWin2.dataset.top === "1" && bagWin.dataset.top === "0", "最后打开的窗口在最上层");
  fire(bagWin, "mousedown", rect(bagWin).left + 40, rect(bagWin).top + 8); await wait(6);
  assert(bagWin.dataset.top === "1" && pouchWin2.dataset.top === "0", "点哪个哪个在最上层");
  const before1 = { left:sx(rect(bagWin).left), top:sy(rect(bagWin).top) };
  const title = bagWin.querySelector(".win-title");
  const tr1 = rect(title);
  fire(title, "mousedown", tr1.left + 40, tr1.top + 10);
  fire(document, "mousemove", tr1.left + 40 + 100 * scale, tr1.top + 10 + 60 * scale);
  fire(document, "mouseup", tr1.left + 40 + 100 * scale, tr1.top + 10 + 60 * scale);
  await wait(8);
  const after1 = { left:sx(rect(bagWin).left), top:sy(rect(bagWin).top) };
  assert(near(after1.left - before1.left, 100, 2) && near(after1.top - before1.top, 60, 2), "拖标题栏：窗口跟手移动（Δ " + Math.round(after1.left - before1.left) + " · " + Math.round(after1.top - before1.top) + "）");
  bagWin.querySelector(".win-x").dispatchEvent(new MouseEvent("mousedown", { bubbles:true, clientX:0, clientY:0 }));
  await wait(8);
  assert(all("#wins .win").length === 1, "标题栏 ✕ 关掉一个窗口");
  fire(el(bag), "click", pressOf(bag)[0], pressOf(bag)[1]); await wait(10);
  const bagWin2 = $('#wins .win[data-item-id="' + bag.id + '"]');
  assert(near(sx(rect(bagWin2).left), after1.left, 2) && near(sy(rect(bagWin2).top), after1.top, 2),
    "位置按容器分别记忆：关掉再打开回到上次的位置");
  key("Escape"); await wait(8);
  assert(all("#wins .win").length === 1, "Esc 只关掉最上面那一个（关掉刚打开的背包）");
  assert(!$('#wins .win[data-item-id="' + bag.id + '"]'), "被 Esc 关掉的正是最上面那个窗口");
  await closeAllWins();
  assert(all("#wins .win").length === 0, "Esc 逐个关掉所有叠加层");
  /* 容器窗口里右键：菜单弹在窗口之上、窗口不关 */
  bagWin = P.api.openContainer(bag); await wait(10);
  const b3 = els("空瓶")[0], b3Id = +b3.dataset.id;
  await dragToPt(P.api.byId(b3Id), winPt(bagWin, 0, 0));
  assert(P.api.itemsIn("c" + bag.id).length === 1 && bagWin.querySelector(".win-title").textContent === "旅行背包（背包） 1/36",
    "标题里的占用格数跟着涨（1/36）");
  await ctx(el(P.api.byId(b3Id)), pressOf(P.api.byId(b3Id)));
  assert($("#menu").dataset.kind === "item", "容器窗口里右键物品：弹物品菜单");
  assert(all("#wins .win").length === 1, "右键菜单与容器窗口同时开着，窗口不关");
  key("Escape"); await wait(8);
  assert($("#menu").classList.contains("hidden") && all("#wins .win").length === 1, "Esc 先关菜单、再关窗口");
  await closeAllWins();

  /* ---------- ④ 单击＝打开/选中；双击＝主交互（要求 4） ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  const potion = P.api.byName("醒神药水");
  const cash0 = S.cash;
  fire(el(potion), "click", pressOf(potion)[0], pressOf(potion)[1]); await wait(8);
  assert(S.selected.length === 1 && el(potion).classList.contains("sel"), "单击消耗品＝进入选中态（细框 2px）");
  assert(!!P.api.byId(potion.id), "单击不消耗：物品还在");
  fire(el(potion), "dblclick", pressOf(potion)[0], pressOf(potion)[1]); await wait(8);
  assert(!P.api.byId(potion.id), "双击消耗品＝用掉（数量归 0 → 物品消失）");
  assert(S.cash === cash0 + 30, "双击使用跑它的效果（grant_money value=30 → 钱 +30）");
  assert(consoleText().indexOf("双击使用") >= 0, "使用写进控制台日志");
  fire(el(bag), "dblclick", pressOf(bag)[0], pressOf(bag)[1]); await wait(10);
  assert(!!$('#wins .win[data-item-id="' + bag.id + '"]'), "双击容器＝打开界面（双击顺序 use → enchant → open → equip）");
  await ctx(el(bag), pressOf(bag));
  assert(labels().indexOf("装备") >= 0, "容器的装备入口在右键菜单里");
  await clickMenu("equip");
  assert(bag.equipped === true && S.equippedId === bag.id, "右键菜单点「装备」＝进入装备态（容器装备规则）");
  const badge = el(bag).querySelector(".badge");
  assert(badge && badge.textContent === "已装备", "装备态有角标「已装备」");
  assert(el(bag).classList.contains("equipped"), "装备态＝边框加粗高亮");
  await ctx(el(bag), pressOf(bag));
  assert(labels().indexOf("取消装备") >= 0 && labels().indexOf("装备") < 0, "装备态时菜单里那一行换成「取消装备」");
  await clickMenu("unequip");
  assert(bag.equipped === false && S.equippedId === null, "菜单「取消装备」＝卸下（来回切）");
  await closeAllWins();

  /* ---------- ⑤ 物品间交互：附魔石 → 长剑（要求 5） ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  const stone1 = P.api.byName("附魔石", 0), stone2 = P.api.byName("附魔石", 1);
  assert(stone1.chargeMax === 5 && stone1.charge === 5, "施加源有容量：附魔石 charge_max 5、剩余 5");
  assert(stone1.effects.filter(e => e.useKind === "enchant").length === 2, "附魔石两条 enchant 配置（武器 cost=2／护甲 cost=1）");
  fire(el(stone1), "click", pressOf(stone1)[0], pressOf(stone1)[1]); await wait(8);
  assert(S.selected.length === 1, "单击一件＝选中态（最多两件：一个施加源 ＋ 一个对象）");
  fire(el(sword), "click", pressOf(sword)[0], pressOf(sword)[1]); await wait(8);
  assert(S.selected.length === 2 && stone1.charge === 5, "再单击第二件＝配成「施加源＋对象」，还没执行");
  fire(el(sword), "click", pressOf(sword)[0], pressOf(sword)[1]); await wait(8);
  assert(stone1.charge === 3, "再点其中任一件＝执行施加：附长剑扣 2（effect_params.cost=2）→ 剩余 3");
  assert(sword.attrs.atk === 5, "长剑拿到 add_attr：attr=atk;value=5");
  assert(S.selected.length === 0, "执行完立刻解除这两件的选中态（只作用一次）");
  assert(toastText() === "附魔完成" && consoleText().indexOf("附魔完成") >= 0, "执行完飘字＋日志「附魔完成」");
  /* 右键「使用」：没选对象 → 置灰仍可点 ＋ 飘字 */
  await ctx(el(stone1), pressOf(stone1));
  assert($("#menu").dataset.kind === "item" && $("#menu").dataset.itemId === String(stone1.id), "右键点在物品上＝物品菜单");
  await clickMenu("use");
  assert(toastText() === "再点一件要作用的对象" && stone1.charge === 3, "菜单「使用」没有对象：飘字「再点一件要作用的对象」，容量不动");
  /* 双击＝装备态；之后连续单击逐件施加 */
  fire(el(stone1), "dblclick", pressOf(stone1)[0], pressOf(stone1)[1]); await wait(8);
  assert(S.equippedId === stone1.id && stone1.equipped, "双击施加源＝进入装备态（长期选中）");
  assert(el(stone1).classList.contains("equipped"), "装备态＝边框加粗高亮（3px）");
  fire(el(armor), "click", pressOf(armor)[0], pressOf(armor)[1]); await wait(8);
  assert(stone1.charge === 2 && armor.attrs.def === 3, "装备态后连续单击＝逐件施加（附皮甲扣 1 → 剩余 2）");
  /* 框选一批对象＝逐件施加 */
  await marquee("floor", 5, 0, 7, 5);
  assert(stone1.charge === 0, "框选一批对象＝对每个对象各施加一次（附长剑再扣 2 → 0）");
  assert(sword.attrs.atk === 10, "长剑第二次附魔：atk 累加到 10");
  assert(stone1.shell === true && !!P.api.byId(stone1.id), "容量扣到 0 留成「空壳」：物品不消失、留在原地");
  assert(el(stone1).classList.contains("shell"), "空壳在格子里有表现（置灰）");
  /* 空壳：详情卡写「空壳 · 0/5」 */
  await hover(el(stone1), pressOf(stone1));
  assert($("#card").style.display === "block" && $("#card").textContent.indexOf("空壳 · 0/5") >= 0,
    "空壳详情卡写「空壳 · 0/5」");
  fire(cellEl("floor", 23, 9), "mousemove", ...cellPt("floor", 23, 9));
  await wait(10);
  /* 空壳：菜单「使用」置灰 ＋ 飘字 */
  await ctx(el(stone1), pressOf(stone1));
  const useItem = $('#menu .menu-item[data-act="use"]');
  assert(useItem && useItem.classList.contains("dim"), "空壳的菜单「使用」置灰（仍可点）");
  await clickMenu("use");
  assert(toastText() === "这块附魔石不够了" && stone1.charge === 0, "点置灰的「使用」：飘字「这块附魔石不够了」，物品不消失");
  /* 右键「装备／取消装备」 */
  assert(S.equippedId === stone1.id, "空壳仍在装备态");
  await ctx(el(stone1), pressOf(stone1));
  assert(labels().indexOf("取消装备") >= 0 && labels().indexOf("装备") < 0, "装备态时菜单里「装备」那行换成「取消装备」");
  const keepUse = labels().indexOf("使用");
  assert(labels()[0] === "使用" && labels()[labels().length - 1] === "丢弃" && keepUse === 0, "物品菜单顺序写死：使用 → 装备／取消装备 → 丢弃");
  await clickMenu("unequip");
  assert(S.equippedId === null && !stone1.equipped, "菜单选「取消装备」＝右键取消装备态");
  /* 任一件不合法 → 整批不动 */
  await demo("reset");
  refs();
  await closeAllWins();
  const s2 = P.api.byName("附魔石", 1), armor2 = P.api.byName("皮甲");
  fire(el(s2), "click", pressOf(s2)[0], pressOf(s2)[1]); await wait(8);
  await marquee("floor", 7, 0, 10, 2);
  assert(s2.charge === 5, "框选里夹着一件不合法（空瓶）→ 整批不动：容量一点没扣");
  assert(!armor2.attrs.def, "整批不动：合法的皮甲也没被施加");
  assert(all(".item.bad").length >= 1, "不合法的那几件被标出来（" + all(".item.bad").length + " 件）");
  assert(toastText() !== "", "整批不动也飘字说明原因");
  /* 右键菜单里的「装备」＝进入装备态 */
  await ctx(el(s2), pressOf(s2));
  assert(labels().indexOf("装备") >= 0 && labels().indexOf("取消装备") < 0, "没在装备态时菜单里是「装备」");
  await clickMenu("equip");
  assert(S.equippedId === s2.id, "菜单「装备」＝进入装备态（与双击等价）");
  await ctx(el(s2), pressOf(s2));
  assert(labels().indexOf("取消装备") >= 0, "装备态时菜单里那一行换成「取消装备」");
  await clickMenu("unequip");
  assert(S.equippedId === null && !s2.equipped, "右键菜单「取消装备」＝解除装备态");

  /* ---------- ⑥ 右键两种菜单 ＋ 整理 ＋ 全选（要求 6） ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  await ctx(el(P.api.byName("醒神药水")), pressOf(P.api.byName("醒神药水")));
  assert($("#menu").dataset.kind === "item" && labels().join(",") === "使用,丢弃", "有 use 配置的物品：菜单＝使用 · 丢弃");
  await ctx(el(storage), pressOf(storage));
  assert(labels().join(",") === "丢弃", "只有 open 的容器（储藏区）：菜单只有「丢弃」（打开由单击／双击直接完成）");
  assert(Math.round(rect("#menu").width / scale) === 160, "右键菜单宽 160");
  assert(Math.round(rect("#menu").height / scale) === 1 * 32 + 8, "菜单高 ＝ 项数 × 32 ＋ 8（只有丢弃 → 40）");
  key("Escape"); await wait(6);
  assert($("#menu").classList.contains("hidden"), "Esc／点别处关掉菜单");
  await ctx(el(bag), pressOf(bag));
  assert(labels().join(",") === "装备,丢弃", "挂 equip 的容器：菜单多一行「装备」（容器装备规则）");
  key("Escape"); await wait(6);
  await ctx(el(P.api.byName("附魔石", 0)), pressOf(P.api.byName("附魔石", 0)));
  assert(labels().join(",") === "使用,装备,丢弃", "有 use＋enchant 配置的物品：菜单＝使用 · 装备 · 丢弃");
  assert($("#menu .menu-item.danger").textContent === "丢弃" && !!$("#menu .menu-sep"), "危险项「丢弃」固定在最后，与上一项之间留分隔线");
  assert(Math.round(rect("#menu").height / scale) === 3 * 32 + 8, "菜单高 ＝ 项数 × 32 ＋ 8");
  key("Escape"); await wait(6);
  const counterN = P.api.itemsIn("counter").length;
  assert(counterN === 5, "交易柜台初始 5 件（整理前）");
  await ctx(cellEl("counter", 1, 3), cellPt("counter", 1, 3));
  assert($("#menu").dataset.kind === "region" && labels().join(",") === "整理物品,全选", "右键区域空白处＝区域菜单（整理物品 · 全选）");
  assert(Math.round(rect("#menu").height / scale) === 2 * 32 + 8, "区域菜单两项 → 高 72");
  const potion2 = P.api.byName("醒神药水");
  fire(el(potion2), "click", pressOf(potion2)[0], pressOf(potion2)[1]); await wait(8);
  assert(S.selected.length === 1, "先选中一件，供下面验「右键空白不取消选中」");
  await ctx(cellEl("counter", 1, 3), cellPt("counter", 1, 3));
  assert(S.selected.length === 1, "右键空白处不取消已有选中（取消选中走单击空白）");
  await clickMenu("select-all");
  assert(S.selected.length === counterN && all("#g-counter .item.sel").length === counterN, "全选：该区域物品全部选中（边框高亮）");
  fire(cellEl("counter", 1, 3), "click", ...cellPt("counter", 1, 3)); await wait(8);
  assert(S.selected.length === 0, "单击空白处＝取消选中");
  const dispBefore = P.api.itemsIn("display").map(i => i.name + "@" + i.col + "," + i.row).join("|");
  await ctx(cellEl("counter", 1, 3), cellPt("counter", 1, 3));
  await clickMenu("tidy");
  const fishC = P.api.itemsIn("counter").find(i => i.name === "鱼形护符");
  const swordC = P.api.itemsIn("counter").find(i => i.name === "长剑");
  const daggerC = P.api.itemsIn("counter").find(i => i.name === "旧匕首");
  const hideC = P.api.itemsIn("counter").find(i => i.name === "兽皮");
  const potionC = P.api.itemsIn("counter").find(i => i.name === "醒神药水");
  assert(fishC.col === 0 && fishC.row === 0, "整理：面积最大的（鱼形护符 6）从左上角第 1 行第 1 列起落格［" + fishC.col + "," + fishC.row + "］");
  assert(swordC.col === 3 && swordC.row === 0, "整理：按外接矩形面积从大到小落位（长剑 4 → 第 4 列）［" + swordC.col + "," + swordC.row + "］");
  assert(daggerC.col === 4 && daggerC.row === 0, "整理：面积相同按 item.id 升序（旧匕首 30002 在 兽皮 30004 前面）［" + daggerC.col + "," + daggerC.row + " hide=" + hideC.col + "," + hideC.row + " 药水=" + potionC.col + "," + potionC.row + "］");
  assert(hideC.col === 5 && hideC.row === 0, "整理：兽皮接在旧匕首后面［" + hideC.col + "," + hideC.row + "］");
  assert(potionC.col === 7 && potionC.row === 0, "整理：面积最小的收尾（醒神药水 1）［" + potionC.col + "," + potionC.row + "］");
  assert(P.api.itemsOverlap("counter") === 0, "整理后交易柜台没有互相压格");
  assert(P.api.itemsIn("display").map(i => i.name + "@" + i.col + "," + i.row).join("|") === dispBefore, "整理只动右键的那一个区域，别的区域不动");
  assert(toastText() === "整理好了", "整理完飘字「整理好了」");
  /* 排不下的留在原处 */
  await demo("tidy-left");
  const swordD = P.api.itemsIn("display").find(i => i.name === "长剑");
  const keepCol = swordD.col, keepRow = swordD.row;
  await ctx(cellEl("display", 1, 1), cellPt("display", 1, 1));
  await clickMenu("tidy");
  const swordD2 = P.api.itemsIn("display").find(i => i.name === "长剑");
  assert(swordD2.col === keepCol && swordD2.row === keepRow, "整理：排不下的留在原处（1×4 长剑没被搬走）");
  const lamps = P.api.itemsIn("display").filter(i => i.name === "长明灯");
  assert(lamps.length === 13, "整理：排得下的 13 件不丢件");
  assert(lamps.some(l => l.col === 0 && l.row === 0), "整理：排得下的从左上角（第 1 行第 1 列）起落格");
  assert(P.api.itemsOverlap("display") === 0, "整理后展示柜也没有互相压格");

  /* ---------- ⑦ 物品详情卡（要求 7） ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  const stone3 = P.api.byName("附魔石", 0);
  await hover(el(stone3), pressOf(stone3), 200);
  assert($("#card").style.display !== "block", "悬停不足 0.4 秒：详情卡不弹（避免划过时反复弹）");
  await wait(320);
  assert($("#card").style.display === "block", "停在物品上满 0.4 秒：物品详情卡弹出");
  assert($("#card").offsetWidth === 300, "详情卡宽 300");
  const cardTxt = $("#card").textContent;
  assert(cardTxt.indexOf("附魔石") >= 0, "详情卡①名称行＝物品名");
  assert(cardTxt.indexOf("1×1") >= 0, "详情卡右上角＝外接矩形「1×1」");
  assert(cardTxt.indexOf("[材料]") >= 0 && cardTxt.indexOf("[魔法物品]") >= 0, "详情卡②方括号标签可重叠多类");
  assert(cardTxt.indexOf("基础价格 260") >= 0, "详情卡③基础价格（读 price_base）");
  assert(cardTxt.indexOf("使用配置") >= 0 && cardTxt.indexOf("enchant") >= 0 && cardTxt.indexOf("attr=atk;value=5;cost=2") >= 0,
    "详情卡④使用配置：使用类型／对象物品类型／效果参数，一行一条");
  assert(cardTxt.indexOf("剩余 5/5") >= 0, "详情卡⑤容量行「剩余 5/5」");
  assert(cardTxt.indexOf("形状") < 0, "详情卡不写形状行（形状由图标／轮廓表达）");
  const mouseP = pressOf(stone3);
  assert(near(sx(rect("#card").left) - sx(mouseP[0]), 16, 2), "详情卡跟着鼠标：右下 16px（Δ " + (sx(rect("#card").left) - sx(mouseP[0])).toFixed(1) + "）");
  const cardR = rect("#card");
  assert(cardR.left >= rect(el(stone3)).right - 1, "详情卡不遮挡光标下的物品");
  fire(cellEl("floor", 23, 9), "mousemove", ...cellPt("floor", 23, 9));
  await wait(10);
  assert($("#card").style.display !== "block", "鼠标移开：详情卡立刻关");
  const bagC = P.api.byName("旅行背包");
  await hover(el(bagC), pressOf(bagC));
  assert($("#card").textContent.indexOf("里面") >= 0 && $("#card").textContent.indexOf("背包") >= 0, "详情卡⑥容器行：容器类型 ＋ 里面 N 件");
  fire(el(bagC), "mousedown", pressOf(bagC)[0], pressOf(bagC)[1]);
  fire(document, "mousemove", pressOf(bagC)[0] + 8, pressOf(bagC)[1] + 8);
  await wait(8);
  assert($("#card").style.display !== "block", "开始拖动：详情卡立刻关");
  fire(document, "mouseup", ...cellPt("floor", 20, 9));
  await wait(8);
  /* 贴边翻到另一侧：把容器窗口拖到最右边，悬停窗口里的物品 */
  await closeAllWins();
  let bw = P.api.openContainer(bag);
  const bb = els("空瓶")[0], bbId = +bb.dataset.id;
  await dragToPt(P.api.byId(bbId), winPt(bw, 0, 0));
  const ttl = bw.querySelector(".win-title"), tt = rect(ttl);
  const dx = 1600 - sx(rect(bw).left);
  fire(ttl, "mousedown", tt.left + 30, tt.top + 10);
  fire(document, "mousemove", tt.left + 30 + dx * scale, tt.top + 10);
  fire(document, "mouseup", tt.left + 30 + dx * scale, tt.top + 10);
  await wait(8);
  assert(near(sx(rect(bw).left), 1600, 2), "把窗口拖到最右边（给贴边翻转用）");
  const bbEl = el(P.api.byId(bbId));
  const bbR = rect(bbEl);
  fire(bbEl, "mousemove", bbR.left + bbR.width / 2, bbR.top + bbR.height / 2);
  await wait(460);
  assert($("#card").style.display === "block", "窗口里的物品也能弹详情卡");
  assert(rect("#card").right <= bbR.left + bbR.width / 2 + 2, "贴近屏幕边缘：详情卡翻到光标另一侧（不越界、不挡光标）");
  fire(cellEl("floor", 23, 9), "mousemove", ...cellPt("floor", 23, 9));
  await wait(10);
  /* 详情卡不裁内容：7 行封顶 240，且逐件量过——没有任何一件被裁 */
  assert(getComputedStyle($("#card")).maxHeight === "240px", "详情卡高度口径写死：7 行封顶 240");
  const probes = P.api.items().map(i => ({ name:i.name, m:P.api.probeCard(i) }));
  const tallest = probes.reduce((a, b) => (b.m.h > a.m.h ? b : a));
  assert(probes.every(p => p.m.h <= 240), "每一件物品的详情卡都不超过 240（最高 " + tallest.name + " " + tallest.m.h + "px）");
  assert(probes.every(p => p.m.scroll <= p.m.client), "每一件物品的详情卡都没有被裁（scrollHeight ≤ clientHeight）");
  assert(probes.every(p => p.m.rows <= 7), "每一件物品的详情卡都不超过 7 行（最多 " + Math.max(...probes.map(p => p.m.rows)) + " 行）");
  assert(probes.every(p => p.m.overflow === "auto"), "万一超长也有兜底：详情卡可滚（overflow-y:auto）");
  assert($("#card").style.display !== "block", "量完之后卡片收回（不留在屏幕上）");
  await closeAllWins();

  /* ---------- ⑧ 丢弃 / 垃圾桶 / 过夜清空（要求 8） ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  assert(!$("#trash-zone").classList.contains("has-things") && all("#g-trash .item").length === 0, "初始：垃圾桶空、没有红点");
  const bp = els("空瓶")[0], bpId = +bp.dataset.id;
  fire(el(P.api.byId(bpId)), "mousemove", pressOf(P.api.byId(bpId))[0], pressOf(P.api.byId(bpId))[1]);
  await wait(20);
  key("Delete"); await wait(10);
  assert(P.api.byId(bpId).region === "trash", "鼠标指向物品按 Delete：物品移入垃圾桶（不弹确认）");
  assert(toastText() === "已丢进垃圾桶", "丢弃飘字「已丢进垃圾桶」");
  assert($("#trash-zone").classList.contains("has-things"), "桶里有东西：角上出现红点");
  await hover(el(P.api.byId(bpId)), pressOf(P.api.byId(bpId)));
  assert($("#card").textContent.indexOf("明天会被清空") >= 0, "桶里的物品：详情卡必显示「明天会被清空」");
  assert($("#card .card-line.warn"), "「明天会被清空」用红字");
  fire(cellEl("floor", 23, 9), "mousemove", ...cellPt("floor", 23, 9));
  await wait(10);
  const bp2 = els("空瓶")[1], bp2Id = +bp2.dataset.id;
  await dragToPt(P.api.byId(bp2Id), cellPt("trash", 1, 0));
  assert(P.api.byId(bp2Id).region === "trash", "拖进左下角垃圾桶＝丢弃");
  /* 桶满：丢不进去 */
  await demo("fill-trash");
  assert(P.api.itemsIn("trash").length === 12, "垃圾桶按形状占格：6 × 2 ＝ 12 格装满");
  const bp3 = els("空瓶")[0], bp3Id = +bp3.dataset.id;
  await dragToPt(P.api.byId(bp3Id), cellPt("trash", 0, 0));
  assert(P.api.byId(bp3Id).region === "floor", "桶里没有连片空格：丢不进去，东西留在原处");
  assert(toastText() === "垃圾桶满了", "桶满飘字「垃圾桶满了」");
  /* 清空前可拖回 */
  const inTrash = P.api.itemsIn("trash").find(i => i.name === "空瓶");
  await dragToPt(inTrash, cellPt("floor", 20, 8));
  assert(P.api.byId(inTrash.id).region === "floor", "过夜前能把东西从桶里拖回来（取回）");
  /* 过夜清空 */
  const beforeNight = P.api.itemsIn("trash").length;
  assert(beforeNight > 0, "过夜前桶里还有东西");
  $("#sleep").click(); await wait(20);
  assert(P.api.itemsIn("trash").length === 0 && all("#g-trash .item").length === 0, "过夜（新的一天）：桶内物品全部永久移除");
  assert(!$("#trash-zone").classList.contains("has-things"), "过夜清空后红点自动消失");
  assert(toastText() === "垃圾桶已清空" && consoleText().indexOf("新的一天") >= 0, "过夜写日志＋飘字「垃圾桶已清空」");
  await demo("clear-filler");

  /* ---------- ⑨ 容器窗口底部操作条：【整理】／【全部取出】 ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  const bagWinOp = P.api.openContainer(bag); await wait(10);
  const fishOp = P.api.byName("鱼形护符"), bottleOp = P.api.byId(+els("空瓶")[0].dataset.id);
  await dragToPt(fishOp, winPt(bagWinOp, 3, 3));
  await dragToPt(bottleOp, winPt(bagWinOp, 5, 5));
  assert(P.api.itemsIn("c" + bag.id).length === 2, "（前置）容器里放了两件、位置是乱的");
  fire(bagWinOp.querySelector('.op[data-op="tidy"]'), "mousedown", 1, 1); await wait(10);
  assert(fishOp.region === "c" + bag.id && fishOp.col === 0 && fishOp.row === 0, "容器操作条【整理】：面积最大的从左上角第 1 行第 1 列起落格");
  assert(bottleOp.col === 3 && bottleOp.row === 0, "容器操作条【整理】：小件接在后面（第 4 列）");
  assert(all("#wins .win[data-item-id='" + bag.id + "'] .item").length === 2, "容器操作条【整理】：只在容器内部重排，两件还在");
  fire(bagWinOp.querySelector('.op[data-op="take-all"]'), "mousedown", 1, 1); await wait(10);
  assert(P.api.itemsIn("c" + bag.id).length === 0, "容器操作条【全部取出】：容器里一件不剩");
  assert(fishOp.region === "floor" && bottleOp.region === "floor", "容器操作条【全部取出】：都回到店铺主物品栏（不丢件）");
  assert(consoleText().indexOf("全部取出：2 件") >= 0, "【全部取出】写清搬了几件");
  await closeAllWins();

  /* ---------- ⑩ Ctrl＋左键：店铺场景《快捷移动规则》分派表 7 行 ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  const ctrlClick = async it => { const p = pressOf(it); fire(el(it), "mousedown", p[0], p[1], { ctrlKey:true }); await wait(10); };
  assert(S.lastContainerId === null, "（前置）还没打开过任何容器");
  const hideC2 = P.api.byName("兽皮");
  await ctrlClick(hideC2);
  assert(hideC2.region === "counter", "Ctrl 分派⑤：主物品栏 → 一个容器都没有时去交易柜台");
  await ctrlClick(hideC2);
  assert(hideC2.region === "floor", "Ctrl 分派③：台面上玩家的货 → 店铺主物品栏");
  const lampNpc2 = P.api.itemsIn("npc").find(i => i.name === "长明灯");
  await ctrlClick(lampNpc2);
  assert(lampNpc2.region === "counter", "Ctrl 分派①：NPC 物品区 → 交易柜台（摆上台面）");
  await ctrlClick(lampNpc2);
  assert(lampNpc2.region === "npc", "Ctrl 分派②：台面上客人的货 → 回 NPC 物品区");
  const gemCase = P.api.itemsIn("display").find(i => i.name === "宝石");
  await ctrlClick(gemCase);
  assert(gemCase.region === "floor", "Ctrl 分派⑥：展示柜／招牌位／功能台 → 店铺主物品栏");
  const bagWinC = P.api.openContainer(bag); await wait(10);
  assert(S.lastContainerId === bag.id, "（前置）每单击打开一个容器就覆盖记录「最近一次打开的容器」");
  const bottleC = P.api.byId(+els("空瓶")[0].dataset.id);
  await dragToPt(bottleC, winPt(bagWinC, 0, 0));
  assert(bottleC.region === "c" + bag.id, "（前置）空瓶装进背包");
  await ctrlClick(bottleC);
  assert(bottleC.region === "floor", "Ctrl 分派④：任一容器的内网格 → 店铺主物品栏（从包里取出来）");
  await closeAllWins();
  await ctrlClick(hideC2);
  assert(hideC2.region === "c" + bag.id, "Ctrl 分派⑤：主物品栏 → 最近一次打开的容器（关掉窗口也留着记录）");
  const bottleT = P.api.byId(+els("空瓶")[2].dataset.id);
  fire(el(bottleT), "mousemove", pressOf(bottleT)[0], pressOf(bottleT)[1]); await wait(20);
  key("Delete"); await wait(10);
  assert(bottleT.region === "trash", "（前置）那件空瓶丢进垃圾桶");
  await ctrlClick(bottleT);
  assert(bottleT.region === "floor", "Ctrl 分派⑦：垃圾桶 → 店铺主物品栏（＝取回，等价于拖动取回）");
  assert(consoleText().indexOf("Ctrl＋左键：按它现在在哪分派") >= 0, "Ctrl 点击都报出「搬了什么、搬到哪」");

  /* ---------- ⑪ 满仓三档（要求 9） ---------- */
  await demo("reset");
  refs();
  await closeAllWins();
  await demo("fill-counter");
  assert(!P.api.firstFit("counter", { w:1, h:1, holes:[], rot:0, region:"x" }), "交易柜台被填满（没有 1×1 空位）");
  const hideF = P.api.byName("兽皮");
  await dragToPt(hideF, cellPt("counter", 0, 0));
  assert(hideF.region === "floor", "交易柜台满＝摆不上货：拖上去弹回原处");
  assert(toastText() === "交易柜台没有地方放这个", "交易柜台满：飘字「交易柜台没有地方放这个」");
  await demo("clear-filler");
  await demo("fill-floor");
  assert(!P.api.firstFit("floor", { w:1, h:1, holes:[], rot:0, region:"x" }), "店铺主物品栏被填满");
  assert($('#demo [data-demo="buy"]').classList.contains("dim"), "主物品栏满：买入主按钮置灰（仍可点）");
  const cashB = S.cash;
  const npcGoods = P.api.itemsIn("counter").filter(i => i.owner === "npc");
  await demo("buy");
  assert(toastText() === "主物品栏满了，货先留在台面", "主物品栏满：飘字「主物品栏满了，货先留在台面」");
  assert(P.api.itemsIn("counter").filter(i => i.owner === "player").length > 0, "主物品栏满：买入照常成交，货留在交易柜台");
  assert(S.cash === cashB - npcGoods.reduce((s, i) => s + i.priceBase, 0), "主物品栏满：钱照扣（成交不失败、不静默丢件）");
  assert(P.api.byName("旧匕首"), "那件货还在（没被丢掉）");
  await demo("clear-filler");
  await demo("fill-npc");
  assert(!P.api.firstFit("npc", { w:1, h:1, holes:[], rot:0, region:"x" }), "NPC 物品柜台被填满");
  assert($('#demo [data-demo="sell"]').classList.contains("dim"), "NPC 柜台满：卖出主按钮置灰（仍可点）");
  const cashS = S.cash;
  const playerGoods = P.api.itemsIn("counter").filter(i => i.owner !== "npc");
  await demo("sell");
  assert(toastText() === "他那边放不下了", "NPC 物品柜台满：飘字「他那边放不下了」");
  assert(S.cash === cashS, "NPC 柜台满：这一笔卖不成，钱不变");
  assert(P.api.itemsIn("counter").filter(i => i.owner !== "npc").length === playerGoods.length, "NPC 柜台满：货移不进他那边，原样留在台面");
  assert(consoleText().indexOf("这一笔卖不成") >= 0, "满仓判定在「这一刻」做，并写清原因");
  await demo("clear-filler");
  await demo("reset");
  refs();

  return "PASS  " + seen.length + " 项：" + nl + "  " + seen.join(nl + "  ");
})()`;

/* ==========================================================================
   01 篇断言：原 70 项，按"单击＝打开或选中／双击＝主交互"对齐后仍全过
   ========================================================================== */
const ASSERT_01 = `(async () => {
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

      // ⑥ 背包：单击就打开（双击同样打开）——02 篇《物品交互框架》的单双击分派
      assert($("#zone-floor .zone-sub").textContent.indexOf("单击打开") >= 0, "提示文案：主物品栏写「单击打开」（双击同样打开）");
      const bag = all("#g-floor .item").find(i => i.textContent === "背包");
      assert($("#bag-modal").style.display !== "block", "背包内网格默认不开");
      fire(bag, "click", 0, 0);
      assert(all("#bag-inner .cell").length === 9, "单击背包：打开 3×3 内格");
      assert($("#bag-modal").style.display === "block", "单击背包：窗口真的开着");
      assert($("#console").textContent.indexOf("单击打开背包") >= 0, "打开背包写进日志（文案与交互一致）");
      fire($("#bag-close"), "click", 0, 0);
      assert($("#bag-modal").style.display !== "block", "点 ✕：背包关上");
      fire(bag, "dblclick", 0, 0);
      assert($("#bag-modal").style.display === "block", "双击背包：同样打开（与单击等价）");
      const intoBag = all("#g-floor .item").find(el => el.textContent.indexOf("银锭") === 0);   // 指定一件，别把后面要用的药水吞了
      assert(intoBag, "主物品栏里有银锭（拿它试装包）");
      const src = intoBag.getBoundingClientRect();
      fire(intoBag, "mousedown", src.left + 3, src.top + 3);
      await new Promise(r => setTimeout(r, 350));
      const into = at("#bag-inner", 5, 5);
      fire(document, "mousemove", ...into); fire(document, "mouseup", ...into);
      assert($("#bag-inner .item"), "物品能装进背包");

      // ⑦ 最后再摆一批（1 件要的 + 1 件不要的），停在卖出态——文档的图就截这个状态
      altEl(all("#g-floor .item").find(el => el.textContent.indexOf("药水") === 0));
      altEl($("#g-display .item"));   // 展示柜里的货开盘后也能搬出来卖
      assert($("#v-case").textContent === "0", "从展示柜搬走：计数回到 0（当天锁定的加成不变）");
      assert($("#tp-mode").textContent === "购买" && $("#tp-list .tp-row.off"), "重摆后：卖出态回来，不要的仍标灰");
      assert($("#tp-list .tp-item.sel .tp-src"), "重摆后：选中件仍展开价格来源");

      return "PASS  " + seen.length + " 项：" + ${NL} + "  " + seen.join(${NL} + "  ");
    })()`;

/* ==========================================================================
   04 篇断言：日程弹窗（日历／夜间报告／状态三个页签）＋ 收费／欠费／本局结束
   ========================================================================== */
const STAGE_04 = {
  calendar: `(async () => { document.querySelector("#card-date").click();
    await new Promise(r => setTimeout(r, 80)); return document.querySelector("#cal-hint").textContent; })()`,
  night: `(async () => { document.querySelector("#card-date").click();
    await new Promise(r => setTimeout(r, 40));
    document.querySelector('.tab[data-tab="night"]').click(); await new Promise(r => setTimeout(r, 40));
    return document.querySelector("#night-today").textContent; })()`,
  status: `(async () => { document.querySelector("#card-date").click();
    await new Promise(r => setTimeout(r, 40));
    document.querySelector('.tab[data-tab="status"]').click(); await new Promise(r => setTimeout(r, 40));
    return document.querySelector("#st-assets").textContent; })()`,
};

const ASSERT_04 = `(async () => {
  const $ = s => document.querySelector(s);
  const all = s => [...document.querySelectorAll(s)];
  const seen = [];
  const assert = (cond, label) => { if (!cond) throw new Error(label + " —— 不成立"); seen.push(label); };
  const near = (a, b, tol) => Math.abs(a - b) <= (tol === undefined ? 1 : tol);   /* 缩放后允许 ±1 */
  const wait = ms => new Promise(r => setTimeout(r, ms));
  const stage = $("#stage").getBoundingClientRect();
  const scale = stage.width / 1920;
  const rect = s => (typeof s === "string" ? $(s) : s).getBoundingClientRect();
  const sx = cx => (cx - stage.left) / scale, sy = cy => (cy - stage.top) / scale;
  const fire = (el, t, x, y, o = {}) =>
    el.dispatchEvent(new MouseEvent(t, { bubbles:true, cancelable:true, clientX:x, clientY:y, ...o }));
  const key = k => document.dispatchEvent(new KeyboardEvent("keydown", { key:k, bubbles:true, cancelable:true }));
  const vis = s => { const e = $(s); return !!e && getComputedStyle(e).display !== "none"; };
  const txt = s => ($(s) ? $(s).textContent : "");
  const P = window.PROTO, A = P.api, S = A.state();
  assert(P && P.version === "04", "原型暴露 PROTO（version=04）");

  /* ---------- ⓪ 入口 ＋ 弹窗几何 ---------- */
  const cd = rect("#card-date");
  assert(near(sx(cd.left), 334) && near(sy(cd.top), 47) && near(cd.width / scale, 214),
    "日程入口＝状态卡右列的日期行（左 334 ＝ 卡左 228 ＋ 106 · 上 47 · 宽 214）［"
    + sx(cd.left).toFixed(1) + " · " + sy(cd.top).toFixed(1) + " · " + (cd.width / scale).toFixed(1) + "］");
  assert(!vis("#dlg"), "初始弹窗是关着的");
  fire($("#card-date"), "click", cd.left + 10, cd.top + 10); await wait(20);
  assert(vis("#dlg"), "单击左上角日程 → 弹窗打开");
  const dg = rect("#dlg");
  assert(near(sx(dg.left), 250) && near(sy(dg.top), 44),
    "弹窗 左 250 · 上 44［" + sx(dg.left).toFixed(1) + " · " + sy(dg.top).toFixed(1) + "］");
  assert(near(dg.width / scale, 1420) && near(dg.height / scale, 966), "弹窗 1420 × 966");
  assert(near(sx(dg.left) + dg.width / scale / 2, 960), "弹窗水平居中（中心线 960）");

  /* ---------- ① 三个页签 ---------- */
  const tabs = all(".tab");
  assert(tabs.length === 3, "弹窗顶部三个页签");
  assert(tabs.map(t => t.textContent).join("/") === "日历/夜间报告/状态", "页签文案＝日历／夜间报告／状态");
  const tr = tabs.map(rect);
  assert(near(sx(tr[0].left), 636) && near(sx(tr[1].left), 860) && near(sx(tr[2].left), 1084),
    "页签左 636 / 860 / 1084（间隔 24）");
  assert(tr.every(r => near(r.width / scale, 200)), "页签各 200 宽");
  assert(tabs[0].classList.contains("on") && vis("#pane-cal"), "打开时停在日历页（首次＝日历）");

  /* ---------- ② 日历：14 格 / 7 列 × 2 行 / 今天 / 缴费日 ---------- */
  const cells = all(".daycell");
  assert(cells.length === 14, "日历 14 天（7 列 × 2 行）");
  const heads = all(".dayhead").map(e => e.textContent);
  assert(heads.length === 14, "每天上端一个「第 N 天」标签");
  assert(heads[0] === "第" + S.day + "天", "本页第一天＝今天所在那一周的第 1 天（第 " + S.day + " 天）");
  let cont = true;
  for (let i = 1; i < 14; i++) if (+heads[i].slice(1, -1) !== +heads[0].slice(1, -1) + i) cont = false;
  assert(cont, "14 个日子连续（第 N 天 … 第 N+13 天）");
  const tops = [...new Set(cells.map(c => Math.round(sy(rect(c).top))))];
  assert(tops.length === 2, "两行（两行的顶端 y 不同）");
  const todayCells = cells.filter(c => c.dataset.today === "1");
  assert(todayCells.length === 1, "今天只有一格");
  assert(+todayCells[0].dataset.day === S.day, "今天那格就是当前天数");
  const c0 = rect(cells[0]);
  assert(near(c0.width / scale, 152) && near(c0.height / scale, 200), "日格 152 × 200");
  assert(near(sx(c0.left) + 156, sx(rect(cells[1]).left)), "列间隔 4（152 ＋ 4）");
  assert(near(sy(rect(cells[7]).top) - sy(c0.top), 242), "行距 242（列头 38 ＋ 格 200 ＋ 行间隔 4）");
  const rentTags = all(".rent-tag");
  assert(rentTags.length === 2, "这 14 天里有 2 个缴费日（第 14、21 天）");
  assert(rentTags.every(e => e.textContent === "缴费"), "缴费日那格挂红标签「缴费」");
  const gridBox = rect("#cal-grid");
  assert(near(gridBox.width / scale, 1088) && near(gridBox.height / scale, 480), "日历格区 1088 × 480（每周一行列头）");
  assert(near(sx(rect("#cal-hint").left), 416) && near(sy(rect("#cal-hint").top), 744), "底部提示条 左 416 · 上 744");
  assert(near(rect("#cal-hint").width / scale, 1088), "底部提示条 1088 宽");
  assert(sx(gridBox.left) >= 380 && sx(gridBox.left) + 1088 <= 380 + 1160, "日历格区在内容区里（不越界）");

  /* ---------- ③ 页签切换：三页只有一页可见 ---------- */
  fire($('.tab[data-tab="night"]'), "click", 0, 0); await wait(10);
  assert(vis("#pane-night") && !vis("#pane-cal") && !vis("#pane-status"), "切到夜间报告：只有它显示");
  assert(txt("#night-yesterday").indexOf("成交") >= 0 && txt("#night-yesterday").indexOf("接待了") >= 0,
    "夜间报告·昨天：成交笔数 ／ 进账 ／ 花出 ＋ 接待人数");
  assert(txt("#night-today").indexOf("预计来客") >= 0, "夜间报告·今天：预计来客几位");
  assert(txt("#night-today").indexOf("距缴费") >= 0 || txt("#night-today").indexOf("今天缴费") >= 0,
    "夜间报告·今天：距缴费（当天写今天缴费）");
  fire($('.tab[data-tab="status"]'), "click", 0, 0); await wait(10);
  assert(vis("#pane-status") && !vis("#pane-night"), "切到状态：只有它显示");
  assert(txt("#st-cash").indexOf(S.money + " μ") >= 0, "状态页·当前现金＝" + S.money + " μ");
  assert(A.assets() === 1430, "预估总资产＝现金 ＋ 全部物品卖出价（860 ＋ 180 ＋ 60 ＋ 240 ＋ 90 ＝ 1430）");
  assert(txt("#st-assets").indexOf("1430 μ") >= 0, "状态页·预估总资产＝1430 μ");
  assert(txt("#st-assets").indexOf("卖出价") >= 0, "状态页写清总资产的口径");

  /* ---------- ④ 关闭与页签记忆 ---------- */
  fire($("#dlg-close"), "click", 0, 0); await wait(10);
  assert(!vis("#dlg"), "点 ✕ 关闭弹窗");
  fire($("#card-date"), "click", cd.left + 10, cd.top + 10); await wait(10);
  assert(vis("#dlg") && vis("#pane-status"), "再打开：停在刚才看的页签（状态）");
  key("Escape"); await wait(10);
  assert(!vis("#dlg"), "Esc 同效关闭");

  /* ---------- ⑤ 账单算式与缴费日 ---------- */
  assert(A.feeAt(1) === 200 && A.feeAt(2) === 250 && A.feeAt(3) === 312,
    "管理费递推：⌊200 × 1.25^(n−1)⌋ ＝ 200 / 250 / 312");
  A.setMoney(1000); A.setDay(14); await wait(10);
  assert(A.daysUntilRent() === 0, "第 14 天＝缴费日（第 1 天＝周一，缴费日落在周日）");
  assert(A.bill() === 250, "第 2 期账单＝250 μ（本期金额，无欠费）");
  assert(txt("#card-rent").indexOf("今天缴费 · 250 μ") >= 0, "状态卡：今天缴费 · 250 μ");
  assert(txt("#cal-hint").indexOf("今天缴费") >= 0, "日历底部提示条：今天缴费");
  const todayCell = all(".daycell").find(c => c.dataset.today === "1");
  assert(!!todayCell.querySelector(".rent-tag"), "缴费日那格同时挂「缴费」");

  /* ---------- ⑥ 付清 ---------- */
  A.payRent(); await wait(10);
  assert(S.money === 750, "付清 250 μ → 余 750 μ");
  assert(S.owed === 0 && A.daysUntilRent() === 7, "清账，下一次收费在 7 天后");
  assert(txt("#card-rent").indexOf("距缴费还有 7 天") >= 0, "状态卡回到「距缴费还有 X 天」");
  assert(all(".owe-bar").length === 0, "没有欠费时不出现欠费条");

  /* ---------- ⑦ 第一次付不出：挂账、本局继续 ---------- */
  A.setDay(21); A.setMoney(100); await wait(10);
  assert(A.bill() === 312, "第 3 期账单＝312 μ");
  A.oweRent(); await wait(10);
  assert(S.owed === 312 && S.money === 100, "付不出 → 账单挂成欠费 312 μ，现金不动（不成交就不扣钱）");
  assert(!S.settled, "第一次欠费：本局继续（只有一次缓冲）");
  assert(txt("#card-rent").indexOf("欠 312 μ 未清") >= 0, "状态卡：欠 X μ 未清 · 距缴费还有 Y 天");
  /* 欠费条画在日历页上：先把弹窗开回来（上一步 Esc 关掉了） */
  A.open(); A.tab("calendar"); await wait(10);
  assert(vis("#pane-cal"), "打开日程回到日历页：欠费条画在日历上");
  const bars = all(".owe-bar");
  assert(bars.length >= 1, "日历上出现欠费条");
  assert(rect(bars[0]).width / scale > 152,
    "欠费条跨过不止一格（从挂账那天到下一次缴费日之前）［" + bars.length + " 条 ／ "
    + bars.map(b => (rect(b).width / scale).toFixed(0) + "@" + (sx(rect(b).left)).toFixed(0)).join(",") + "］");
  assert(txt("#cal-hint").indexOf("下一期必须付清") >= 0, "提示条：下一期必须付清");

  /* ---------- ⑧ 第二次付不出：本局结束 ---------- */
  A.setDay(28); A.setMoney(50); await wait(10);
  assert(A.bill() === 702, "第 4 期账单＝本期 390 ＋ 欠费 312 ＝ 702 μ");
  A.oweRent(); await wait(10);
  assert(S.settled, "已有欠费时再付不出 → 本局结束");
  assert(vis("#settle"), "出现结算画面");
  assert(txt("#settle-text").length > 0 && txt("#settle-verdict").indexOf("放过了") >= 0,
    "结算画面：正文 ＋ 定性行（放过／举报）");
  assert(txt("#settle-day").indexOf("第 28 天 · 本局结束") >= 0, "结算画面末行「第 N 天 · 本局结束」");
  assert(!vis("#dlg"), "本局结束：日程弹窗收起");
  fire($("#card-date"), "click", cd.left + 10, cd.top + 10); await wait(10);
  assert(!vis("#dlg"), "本局结束：日程弹窗不再打开");

  /* ---------- ⑨ 界面与环境 ---------- */
  assert($("#console") && txt("#console").indexOf("[init]") >= 0, "控制台默认打开，含初始化日志");
  const ns = document.querySelector("noscript");
  assert(ns && ns.textContent.indexOf("拦截") >= 0, "带 <noscript> 提示（脚本被拦截时能看到原因）");
  const card = rect("#card");
  assert(near(card.width / scale, 320) && near(card.height / scale, 145), "状态卡 320 × 145（沿用 01 篇）");

  A.reset(); await wait(10);
  return "PASS  " + seen.length + " 项：" + ${NL} + "  " + seen.join(${NL} + "  ");
})()`;

/* ==========================================================================
   18 存档系统：标题／继续游戏／10 槽位／存读档／快捷键／自动保存
   ========================================================================== */
const STAGE_18 = {
  slots: `(async () => { window.PROTO.api.openSlots("load", "title"); return document.querySelector("#slots-title").textContent; })()`,
  menu: `(async () => { const A = window.PROTO.api; A.loadSlot(6); A.openMenu(); return document.querySelector("#menu-slot").textContent; })()`,
};

/* 15 夜晚行动（第五版）：关键状态摆拍，用于出图与人工复核 */
const STAGE_15 = {
  night: `(async () => { window.PROTO.demo("end-business"); return document.querySelector("#na-sub").textContent; })()`,
  early: `(async () => { window.PROTO.demo("early6"); return document.querySelector("#na-status").textContent; })()`,
  late: `(async () => { window.PROTO.demo("late"); return document.querySelector("#na-status").textContent; })()`,
  squad: `(async () => { window.PROTO.demo("squad"); return document.querySelector("#sq-sub").textContent; })()`,
  cashpoor: `(async () => { window.PROTO.demo("cashpoor"); return document.querySelector("#sq-cash").textContent; })()`,
  no22: `(async () => { window.PROTO.demo("no22"); return window.PROTO.api.spot(72005).detail; })()`,
  explore: `(async () => { window.PROTO.demo("explore"); return document.querySelector("#ex-title").textContent; })()`,
  result: `(async () => { window.PROTO.demo("result"); return document.querySelector("#res-added").textContent + "/" + document.querySelector("#res-left").textContent; })()`,
  bag: `(async () => { window.PROTO.demo("bag"); return document.querySelector("#bag-sub").textContent; })()`,
  shrink: `(async () => { window.PROTO.demo("shrink"); return window.PROTO.api.overflowItems().length + " 件超出"; })()`,
};

const ASSERT_15 = `(async () => {
  const $ = s => document.querySelector(s);
  const all = s => [...document.querySelectorAll(s)];
  const seen = [];
  const assert = (c, l) => { if (!c) throw new Error(l + " —— 不成立"); seen.push(l); };
  const near = (a, b, tol) => Math.abs(a - b) <= (tol === undefined ? 2 : tol);
  const wait = ms => new Promise(r => setTimeout(r, ms));
  const nl = ${NL};
  const P = window.PROTO, A = P.api, S = P.state;
  const stRect = () => $("#stage").getBoundingClientRect();
  const scale = () => stRect().width / 1920 || 1;
  const srect = s => { const el = typeof s === "string" ? $(s) : s, r = el.getBoundingClientRect(), st = stRect(); return { left:(r.left - st.left)/scale(), top:(r.top - st.top)/scale(), width:r.width/scale(), height:r.height/scale() }; };
  const shown = el => { if(!el) return false; const cs = getComputedStyle(el); return cs.display !== "none" && cs.visibility !== "hidden"; };
  const onePage = id => { const on = all(".win.on"); if(on.length !== 1 || !$(id).classList.contains("on")) return false; const r = srect(id); return near(r.left,0) && near(r.top,0) && near(r.width,1920) && near(r.height,1080); };
  const fire = (el, t, x, y, o = {}) => el.dispatchEvent(new MouseEvent(t, Object.assign({ bubbles:true, cancelable:true, clientX:x, clientY:y }, o)));
  const key = k => document.dispatchEvent(new KeyboardEvent("keydown", { key:k, bubbles:true, cancelable:true }));
  const click = async s => { const el = typeof s === "string" ? $(s) : s; el.click(); await wait(12); };
  const itemEl = id => $('[data-item-id="' + id + '"]');
  const toastText = () => $("#toast").textContent;
  const cellPt = (sel, c, r) => { const g = $(sel), b = g.getBoundingClientRect(), cs = +g.dataset.cell, gp = +g.dataset.gap, s = scale(); return [b.left + (c * (cs + gp) + cs / 2) * s, b.top + (r * (cs + gp) + cs / 2) * s]; };
  const drag = async (el, pt, opts = {}) => {
    const r = el.getBoundingClientRect(), x = r.left + r.width / 2, y = r.top + r.height / 2;
    fire(el, "mousedown", x, y);
    fire(document, "mousemove", x + 8, y + 8);
    await wait(8);
    fire(document, "mousemove", pt[0], pt[1]);
    if(opts.rotate){ key(opts.rotate); await wait(4); fire(document, "mousemove", pt[0] + 1, pt[1] + 1); }
    fire(document, "mouseup", pt[0], pt[1]);
    await wait(18);
  };
  const candIds = () => all("#sq-cand .cand-card").map(e => +e.dataset.explorer).join(",");

  /* ---------- ① 全屏夜间界面、入口与几何 ---------- */
  await A.reset(); await wait(10);
  assert(P && P.version === "15", "原型暴露 PROTO（version=15）");
  assert(S.phase === "night" && S.win === "night" && S.day === 1 && S.cash === 1000, "初态为第 1 天夜晚、全屏《夜间行动》（营业界面已有，不在原型重画）");
  assert(onePage("#win-night"), "《夜间行动》占满 1920×1080 全屏页，不是叠在营业界面上的弹窗");
  assert(getComputedStyle($("#win-night")).borderTopWidth === "0px" && getComputedStyle($("#win-night")).position === "absolute", "全屏页无窗口边框、无浮动窗口位置");
  assert($("#stage").offsetWidth === 1920 && $("#stage").offsetHeight === 1080, "舞台 1920 × 1080（等比缩放）");
  assert(["#win-night","#win-squad","#win-explore","#win-result","#win-bag"].every(s => $(s)) && $("#win-home") && $("#win-production"), "5 个夜间页＋全屏夜晚入口页／④ 夜间生产页齐备");
  assert(!shown($("#btn-end-business")) && !shown($("#hud")), "旧营业 HUD 与顶部按钮在全屏夜间界面中隐藏");
  assert(all("script[src],link[rel=stylesheet]").length === 0, "单文件、无外部依赖");
  assert($("#console") && $("#console").offsetHeight > 0 && $("#console").textContent.includes("全屏夜间界面"), "控制台默认打开并写明全屏夜间界面");
  assert($("#help").textContent.includes("操作步骤") && $("#help").textContent.includes("全屏新界面"), "控制台写明操作步骤与全屏界面规则点");
  assert(document.querySelector("noscript") && document.querySelector("noscript").textContent.includes("拦截"), "带 <noscript> 提示");
  assert(P.data.EXPLORERS.length === 13 && P.data.EXPLORERS.filter(e => e.isPlayer).length === 1, "13 行探险者（1 玩家＋12 佣兵）");
  assert(P.data.SPOTS.length === 5 && P.data.SPOTS.map(s => s.name).join(",") === "林间小径,溪谷猎场,古矿坑道,雾沼深处,龙脊断崖", "5 个地点沿用 15 篇样例");
  assert(P.data.GLOBAL.squad_bag_cols === 6 && P.data.GLOBAL.squad_bag_base_rows === 2 && P.data.GLOBAL.squad_bag_rows_per_mercenary === 1 && P.data.GLOBAL.squad_bag_power_per_row === 100, "global 初值 6／2／1／100");
  const T0 = A.team();
  assert(T0.power === 45 && T0.atk === 15 && T0.def === 15 && T0.vit === 15 && T0.M === 0 && A.bag().rows === 2 && A.bag().cells === 12, "玩家单人：战力 45、三维 15／15／15、小队背包 6×2=12 格");
  assert(S.selected === 72001 && $("#na-status").textContent === "已选：林间小径 · 总战力要求 0", "默认选中 id 最小的可出发地点 72001，状态行写明已选");
  assert($("#na-main").textContent === "出发" && $("#na-summary").textContent.includes("6×2（12 格）") && $("#na-summary").textContent.includes("玩家＋0 名雇员"), "摘要显示战力／三维／次数／出战／小队背包，主按钮为【出发】");
  assert(all("#na-loc-list .loc-card").length === 1 && all(".win.on").length === 1, "累计 0 次时只列 72001，同一时刻只显示一个全屏页");
  assert(all("#win-bag #g-floor .cell").length === 50 && all("#win-bag #g-storage .cell").length === 16 && all("#win-bag #g-display .cell").length === 12, "店铺合法区域位于全屏《小队背包》内，主物品栏 50／储藏区 16／展示柜 12 格");
  A.toggleContainer(); await wait(4);
  assert(S.containerEquipped === true && $("#na-container").textContent.includes("已装备旅行背包") && S.selected === 72001 && A.bag().rows === 2, "切换店铺容器装备状态不影响选中、出发与小队背包容量");
  A.setContainer(false); await wait(4);
  await click("#win-night .win-x");
  assert(S.win === "home" && onePage("#win-home"), "关闭《夜间行动》后进入全屏夜晚入口页（不是营业界面）");
  assert(shown($("#win-home [data-act=open-night]")), "主界面保留【进入夜间行动】入口");
  await click("#win-home [data-act=open-night]");
  assert(S.win === "night" && S.selected === 72001 && onePage("#win-night"), "重新进入全屏《夜间行动》保留上次仍可出发的选中地点");
  await click("#win-night .win-x");

  /* ---------- ② 全屏《小队与雇佣》：候选、付款、自动出战、解雇 ---------- */
  await click("#win-home [data-act=open-night]");
  await click("#win-night .na-side-btns [data-act=open-squad]");
  assert(S.win === "squad" && onePage("#win-squad"), "从《夜间行动》【小队】进入全屏《小队与雇佣》");
  assert($("#sq-sub").textContent === "已雇 0 名 · 出战 0／4" && candIds() === "70011,70012,70013,70014", "标题显示已雇／出战；第 1 天候选固定 4 名并按 id 升序");
  assert($("#sq-cand .cand-card").textContent.includes("周雇佣价 160") && $("#sq-cand .cand-card").textContent.includes("个人战力 50") && $("#sq-cand .cand-card").textContent.includes("锻 15"), "候选卡显示三维、战力、4 项加成与周雇佣价");
  await click('#sq-cand [data-act="hire"][data-id="70011"]');
  assert(S.cash === 840 && S.hired.length === 1 && S.active.join(",") === "70011" && S.hired[0].expire_day === 8, "雇 70011：扣 160 μ、expire_day=当天+7、未满 4 自动出战");
  assert(A.team().power === 95 && A.bag().rows === 3 && A.bag().cells === 18 && candIds() === "70012,70013,70014", "雇 1 人后总战力 95、包重算 6×3=18，已雇从候选移除且不重抽");
  assert($('#sq-hired .merc-card[data-explorer="70011"]').textContent.includes("剩余 7 天") && $('#sq-hired .merc-card[data-explorer="70011"]').textContent.includes("出战"), "已雇卡显示剩余天数与出战标记");
  for(const id of [70012,70013,70014]){ await click('#sq-cand [data-act="hire"][data-id="' + id + '"]'); }
  assert(S.cash === 420 && S.hired.length === 4 && S.active.length === 4, "雇满 70011–70014：剩余现金 420，4 人全部出战");
  assert(A.team().power === 217 && A.team().atk === 65 && A.team().def === 79 && A.team().vit === 73 && A.bag().rows === 8 && A.bag().cells === 48, "70011–70014 样例队：217／三维 65／79／73／6×8=48 格");
  assert($("#sq-cand").textContent.includes("今日暂无可雇候选") && all("#sq-cand [data-act=hire]").length === 0, "候选全部雇完后显示今日暂无可雇候选，无【雇佣】按钮");
  await click('#sq-hired [data-act="ask-fire"][data-id="70014"]');
  assert(S.confirm && S.confirm.type === "fire" && $("#confirm-text").textContent === "解雇草药师·米娅？已付的雇佣费不退还。" && $("#confirm-ok").textContent === "解雇", "解雇先弹确认窗，文案与确认／取消按钮正确");
  await click("#confirm-cancel");
  assert(!S.confirm && S.hired.length === 4 && S.cash === 420, "取消解雇：名单、现金与选中状态不变");
  await click('#sq-hired [data-act="ask-fire"][data-id="70014"]');
  await click("#confirm-ok");
  assert(S.hired.length === 3 && S.active.length === 3 && !S.active.includes(70014) && S.cash === 420, "确认解雇：移除已雇／出战，已付费用不退，不自动补人");
  assert(A.bag().rows === 6 && A.bag().cells === 36 && A.team().power === 181, "解雇后小队背包按新编队重算 6×6=36 格");
  await click("#sq-back");
  assert(S.win === "night" && S.selected === 72001, "关闭全屏《小队与雇佣》回到全屏《夜间行动》，选中仍可出发");
  await click("#win-night .win-x");

  /* ---------- ③ 地点门槛、自动选中／失效与 72005 ---------- */
  P.demo("early6"); await wait(14);
  assert(S.win === "night" && onePage("#win-night") && S.selected === 72002 && A.listedSpots().join(",") === "72001,72002", "early6 全屏《夜间行动》默认选中 72002；72003 尚未解锁而不列出");
  await click("#win-night .win-x"); await click("#win-home [data-act=open-night]");
  assert(S.win === "night" && S.selected === 72002, "关闭后重开保留仍可出发的上次选中 72002");
  await click("#win-night .na-side-btns [data-act=open-squad]");
  for(const id of [70011,70012,70013,70014]){ await click('#sq-hired .merc-card[data-explorer="' + id + '"]'); }
  assert(S.active.length === 0 && A.team().power === 45 && A.bag().rows === 2, "切换 4 名佣兵为待命后 M=0、总战力 45、包回到 6×2");
  assert(S.selected === null && S.invalidReason === "战力不足，去不了这里", "选中失效（战力）：清除选中并记录原因");
  await click("#sq-back");
  assert(S.win === "night" && S.selected === null && $("#na-status").textContent === "战力不足，去不了这里", "回到全屏《夜间行动》状态行提示战力不足原因");
  const c72002 = $('#na-loc-list .loc-card[data-spot="72002"]');
  assert(c72002.classList.contains("unavailable") && c72002.textContent.includes("战力不足：需要总战力 80（当前 45）"), "72002 卡片置灰并列出未达项（需要总战力 80／当前 45）");
  assert($("#na-main").classList.contains("dim") && !$("#na-main").hasAttribute("disabled"), "未选到可出发地点时【出发】置灰仍可点（不设 disabled）");
  await click('#na-loc-list .loc-card[data-spot="72001"]');
  await click('#na-loc-list .loc-card[data-spot="72002"]');
  assert(S.selected === 72001 && toastText() === "战力不足，去不了这里", "单击不可出发地点不改变选中，并飘字战力不足");
  P.demo("early7"); await wait(14);
  assert(S.selected === 72003 && A.spot(72003).status === "available", "early7：72003 已解锁，217≥140 且三维达标 → 可出发");
  await click("#win-night .na-side-btns [data-act=open-squad]");
  await click('#sq-hired .merc-card[data-explorer="70013"]');
  assert(S.active.length === 3 && A.team().power === 171 && A.team().atk === 47, "关掉 70013：战力 171≥140，但攻击合计 47＜50");
  assert(S.selected === null && S.invalidReason === "属性不足，去不了这里", "选中失效（属性）：清除选中并记录属性不足");
  await click("#sq-back");
  assert($("#na-status").textContent === "属性不足，去不了这里" && !$('#na-loc-list .loc-card[data-spot="72003"]').classList.contains("selected"), "回到全屏《夜间行动》提示属性不足并取消选中");
  await click('#na-loc-list .loc-card[data-spot="72003"]');
  assert(toastText() === "属性不足，去不了这里" && S.selected === null, "单击属性不足地点飘字且不选中");
  P.demo("no22"); await wait(14);
  assert(S.hired.length === 5 && S.active.length === 4 && S.active.indexOf(70022) < 0 && S.hired.some(h => h.explorer_id === 70022), "no22：5 名已雇，70022 在已雇列表但待命，出战 4 人不含 70022");
  assert(A.spot(72005).status === "attr" && A.spot(72005).detail === "属性不足：需要攻击 105（当前 99）", "不含 70022 时 72005 为属性不足，未达项只列攻击");
  const c72005 = $('#na-loc-list .loc-card[data-spot="72005"]');
  assert(c72005.classList.contains("unavailable") && c72005.textContent.includes("属性不足：需要攻击 105（当前 99）"), "72005 卡片置灰并列出属性未达项");
  await click('#na-loc-list .loc-card[data-spot="72005"]');
  assert(toastText() === "属性不足，去不了这里" && S.selected === 72001, "单击 72005 飘字属性不足且选中不变");
  const combos = A.check72005();
  assert(combos.total === 4 && combos.with70022 === 4 && combos.without70022 === 0, "穷举 12 名佣兵任选 4：72005 合格 4 组，全部含 70022；不含 0 组");
  await click("#win-night .na-side-btns [data-act=open-squad]");
  await click('#sq-hired .merc-card[data-explorer="70022"]');
  assert(toastText() === "最多选 4 名雇员" && S.active.length === 4 && !S.active.includes(70022), "出战已满 4 时点待命成员：不选中并飘字最多选 4 名雇员");
  await click('#sq-hired .merc-card[data-explorer="70016"]');
  await click('#sq-hired .merc-card[data-explorer="70022"]');
  assert(S.active.includes(70022) && S.active.length === 4 && A.team().power === 317 && A.spot(72005).status === "available", "换上 70022：总战力 317、三维达标，72005 变为可出发");
  await click("#sq-back");
  assert(S.win === "night" && !$('#na-loc-list .loc-card[data-spot="72005"]').classList.contains("unavailable"), "回到全屏《夜间行动》72005 卡片亮起可出发");
  P.demo("cashpoor"); await wait(14);
  assert(S.win === "squad" && S.cash === 50 && all("#sq-cand .cand-card").length === 4, "cashpoor：第 1 天现金 50，候选 4 名");
  await click('#sq-cand [data-act="hire"][data-id="70011"]');
  assert(toastText() === "钱不够，雇不了这个人" && S.cash === 50 && S.hired.length === 0 && all("#sq-cand .cand-card").length === 4, "现金不足：点【雇佣】飘字，不扣钱、不加人、候选不变");

  /* ---------- ④ 出发校验 1→4 与完整探险流程 ---------- */
  P.demo("early6"); await wait(14);
  A.clearSelection(); await wait(4);
  await click("#na-main");
  assert(toastText() === "先选一个探险地点" && S.explored_tonight === 0 && S.expedition_count === 6 && S.win === "night", "出发校验 2：未选地点 → 先选一个探险地点，不结算不加次数");
  A.setActive([]); await wait(4); S.selected = 72002;
  await click("#na-main");
  assert(toastText() === "战力不足，去不了这里" && S.explored_tonight === 0 && S.expedition_count === 6, "出发校验 3：总战力不足 → 战力不足，不结算不加次数");
  P.demo("no22"); await wait(14);
  S.selected = 72005;
  await click("#na-main");
  assert(toastText() === "属性不足，去不了这里" && S.explored_tonight === 0 && S.expedition_count === 18, "出发校验 4：三维不足 → 属性不足，不结算不加次数");
  S.explored_tonight = 1; S.selected = null; await wait(4);
  assert(A.depart() === false && toastText() === "今晚已探险", "出发校验 1：explored_tonight=1 时先报今晚已探险");
  S.explored_tonight = 0;
  P.demo("early6"); await wait(14);
  A.setContainer(true); await wait(4);
  await click("#na-main");
  assert(S.win === "explore" && S.explored_tonight === 1 && S.expedition_count === 7 && S.selected === null, "出发通过：explored_tonight=1、累计次数 6→7、进入全屏《探险进行中》");
  assert(onePage("#win-explore") && S.run && S.run.index === 1 && S.run.eventsTotal === 3 && S.run.beforeCount === 6 && S.run.afterCount === 7, "《探险进行中》全屏页，第 1 个事件已生成（事件 1／3）");
  assert(S.run.unlocked.join(",") === "古矿坑道" && A.tempItems().length > 0, "本次出发使累计次数 7，记录新解锁 72003，临时区有产出");
  assert(all("#ex-bag-grid .cell").length === 48 && all("#ex-bag-grid .item").length === 0, "探险内嵌小队背包 6×8=48 格，初始为空（不按成员分片）");
  key("Escape"); await wait(6); assert(S.win === "explore", "探险进行中 Esc 不响应");
  key("F5"); await wait(6); assert(!S.saved, "探险进行中 F5 不保存");
  assert(!$("#sys-menu").classList.contains("on"), "探险进行中不能打开系统菜单");
  let temps = A.tempItems().slice();
  let chosen = temps.find(it => it.rot === 0 && (it.key === "herb" || it.key === "dragon_grass" || it.key === "secret_flower" || it.key === "silver_ore"));
  if(!chosen){ const made = A.spawn("herb", "temp"); await wait(6); chosen = A.item(made); }
  const chosenId = chosen.id, beforeTemp = A.tempItems().length, beforeAdded = S.run.added;
  await drag(itemEl(chosenId), cellPt("#ex-bag-grid", 0, 0), { rotate:"e" });
  const moved = A.item(chosenId);
  assert(moved.region === "squad_bag" && moved.rot === 1 && moved.col === 0 && moved.row === 0, "临时区物品拖入内嵌小队背包，拖动中按 E 顺时针旋转 90° 并随形落格");
  assert(A.tempItems().length === beforeTemp - 1 && S.run.added === beforeAdded + 1, "成功放入：临时区 -1 件，本次新放入 +1 件");
  const rejId = A.spawn("storage_crate", "temp"); await wait(6);
  const bagCountBeforeReject = A.bagItems().length;
  await drag(itemEl(rejId), cellPt("#ex-bag-grid", 2, 0));
  assert(A.item(rejId).region === "temp" && toastText() === "「储藏区」不能放进小队背包" && A.bagItems().length === bagCountBeforeReject, "拒收 storage：弹回临时区，飘字「储藏区」不能放进小队背包");
  const tempNow = A.tempItems().length;
  await click("#ex-main");
  assert(S.confirm && S.confirm.type === "explore" && $("#confirm-text").textContent === "临时区还有 " + tempNow + " 件未分配，继续将留在野外。" && $("#confirm-ok").textContent === "继续", "临时区有剩余点【继续】：弹确认窗，文案与确认键正确");
  await click("#confirm-cancel");
  assert(!S.confirm && S.win === "explore" && A.tempItems().length === tempNow, "取消确认：回到分配，临时区不变");
  let expectedLeft = 0, guard = 0;
  while(S.win === "explore" && guard++ < 10){
    await click("#ex-main");
    if(S.confirm){
      assert($("#confirm-text").textContent === "临时区还有 " + A.tempItems().length + " 件未分配，继续将留在野外。", "每次继续／返回前按当前临时区件数重新提示");
      expectedLeft += A.tempItems().length;
      assert($("#confirm-ok").textContent === (S.run.index >= S.run.eventsTotal ? "返回" : "继续"), "确认键：非最后事件【继续】，最后事件【返回】");
      await click("#confirm-ok");
    }
  }
  assert(S.win === "result" && onePage("#win-result"), "最后一个事件确认后进入全屏《探险结果》");
  const LR = S.lastResult;
  assert(LR.eventsTotal === 3 && LR.added === 1 && LR.left === expectedLeft && expectedLeft > 0, "结果统计：完成 3 个事件、本次新放入 1 件、留在野外合计与确认件数一致");
  assert($("#res-added").textContent === "1" && $("#res-left").textContent === String(expectedLeft) && $("#res-events").textContent === "3", "结果页显示完成事件数／新放入／留野外三格");
  assert(LR.unlocked.join(",") === "古矿坑道" && $("#res-unlock").textContent.includes("新地点解锁：古矿坑道"), "结果页追加新地点解锁：古矿坑道（首达 unlock_expeditions=7）");
  assert(!$("#win-result").textContent.includes("铁卫·加恩") && !$("#win-result").textContent.includes("林语·艾莉"), "结果页不按成员分行");
  key("F5"); await wait(8);
  assert(!!S.saved && S.win === "result" && S.lastSaveInfo.includes("累计探险 7 次") && S.lastSaveInfo.includes("当晚已探险"), "结果页 F5 可保存当前状态（累计 7 次、explored_tonight=1），页面保持");
  await click("#result-menu");
  assert(S.sysMenu === true && $("#sys-menu").classList.contains("on") && $("#sys-menu").textContent.includes("保存当前状态"), "结果页右上角【菜单】可打开系统菜单并保存当前状态");
  await click('#sys-menu [data-act="menu-save"]');
  assert(!!S.saved && S.sysMenu === true && S.win === "result" && S.lastSaveInfo.includes("当晚已探险"), "系统菜单【保存当前状态】写入当前状态，结果页不关闭");
  await click('#sys-menu [data-act="menu-close"]');
  assert(!S.sysMenu && S.win === "result", "关闭系统菜单回到全屏《探险结果》");
  key("Escape"); await wait(10);
  assert(S.win === "production" && S.phase === "night_production" && S.explored_tonight === 1 && onePage("#win-production"), "结果页 Esc 与【继续】等效：进入全屏 ④ 夜间生产");
  assert(A.bagItems().length === 1, "进入 ④ 后保留小队背包物品");
  await click("#win-production .page-menu");
  assert(S.sysMenu === true, "④ 全屏页【菜单】可用");
  await click('#sys-menu [data-act="menu-load"]');
  assert(S.win === "night" && S.phase === "night" && S.explored_tonight === 1 && onePage("#win-night"), "读档回到 ③ 全屏《夜间行动》，explored_tonight=1，结果页不恢复");
  assert($("#na-main").textContent === "进入夜间生产" && $("#na-status").textContent === "今晚已探险" && !shown($("#win-result")), "读档后主按钮显示【进入夜间生产】，不卡在结果页");
  assert(A.bagItems().length === 1, "读档保留小队背包物品");
  await click("#na-main");
  assert(S.win === "production" && onePage("#win-production"), "点【进入夜间生产】进入全屏 ④ 夜间生产");
  await click('#win-production [data-act="open-bag"]');
  assert(S.win === "bag" && onePage("#win-bag") && shown($("#win-bag #shop-dock")), "从 ④ 进入全屏《小队背包》，店铺合法区域在同一全屏页右侧");
  assert(all("#bag-grid .cell").length === 48 && A.bagItems().length === 1, "样例队 6×8=48 格；读档后包内 1 件仍在");
  const outItem = A.bagItems()[0], outId = outItem.id, beforeFloor = A.floorItems().length;
  await drag(itemEl(outId), cellPt("#g-floor", 0, 3));
  assert(A.item(outId).region === "floor" && A.bagItems().length === 0 && A.floorItems().length === beforeFloor + 1, "全屏《小队背包》里拖到主物品栏：成功取出");
  const bottle = A.floorItems().find(it => it.key === "empty_bottle");
  await drag(itemEl(bottle.id), cellPt("#bag-grid", 5, 7));
  assert(A.item(bottle.id).region === "squad_bag", "把店铺物品拖入小队背包：全收普通物品");
  const crate = A.floorItems().find(it => it.key === "storage_crate");
  await drag(itemEl(crate.id), cellPt("#bag-grid", 2, 2));
  assert(A.item(crate.id).region === "floor" && toastText() === "「储藏区」不能放进小队背包", "店铺里的 storage 容器也拖不进小队背包：拒收并弹回");
  await click("#bag-back");
  assert(S.win === "production" && !S.bagOpen && onePage("#win-production"), "关闭全屏《小队背包》回到 ④ 夜间生产");
  await click('#win-production [data-act="open-night"]');
  assert(S.win === "night" && $("#na-main").textContent === "进入夜间生产" && shown($("#na-loc-banner")) && onePage("#win-night"), "④ 可进入全屏《夜间行动》；已探险状态显示地点区提示与【进入夜间生产】");
  await click("#win-night .na-side-btns [data-act=open-squad]");
  assert(S.win === "squad" && $("#win-squad").classList.contains("explored") && onePage("#win-squad"), "出发后打开全屏《小队与雇佣》");
  assert($("#sq-banner").classList.contains("on") && $("#sq-banner").textContent === "今晚已出发 · 明晚可再雇佣", "顶部显示今晚已出发 · 明晚可再雇佣");
  assert(all("#win-squad [data-act=hire]").length === 0 && all("#sq-cand .cand-card").length === 0 && !shown($("#sq-cand-wrap")) && !shown($("#sq-cash")), "出发后候选区整块隐藏：无候选卡、无【雇佣】按钮、无现金条");
  const activeBefore = S.active.length;
  await click('#sq-hired .merc-card[data-explorer="70011"]');
  assert(S.active.length === activeBefore - 1, "出发后仍可切换出战／待命（70011 → 待命）");
  await click('#sq-hired .merc-card[data-explorer="70011"]');
  assert(S.active.length === activeBefore, "再点切回出战");
  const hiredBefore = S.hired.length, bagBeforeFire = A.bagItems().length;
  await click('#sq-hired [data-act="ask-fire"][data-id="70014"]');
  assert($("#confirm-text").textContent === "解雇草药师·米娅？已付的雇佣费不退还。", "出发后解雇确认窗仍可用");
  await click("#confirm-ok");
  assert(S.hired.length === hiredBefore - 1 && S.active.indexOf(70014) < 0 && A.bagItems().length === bagBeforeFire, "出发后解雇仍可用，且不清理、不移动小队背包物品");
  await click("#sq-back");
  assert(S.win === "night" && S.explored_tonight === 1, "关闭全屏《小队与雇佣》回到已探险状态的《夜间行动》");
  A.setExpire(70011, S.day + 1); await wait(4);
  const bagRetained = A.bagItems().length;
  const nextOk = A.nextDay(); await wait(12);
  assert(nextOk && S.day === 7 && S.phase === "night" && S.explored_tonight === 0 && S.win === "night", "下一天：explored_tonight 复位 0，重新进入全屏《夜间行动》");
  assert(!S.hired.some(h => h.explorer_id === 70011) && A.bagItems().length === bagRetained, "到期成员从已雇／出战移除，小队背包跨天保留且不因到期清理");
  assert(S.windowIds.length === 4 && S.windowIds.slice().sort((a,b) => a - b).join(",") === S.windowIds.join(","), "新一天候选刷新为 4 名并按 id 升序");

  /* ---------- ⑤ 满背包、拒收、缩容不丢与全屏切换 ---------- */
  await A.reset(); await wait(8);
  for(let r = 0; r < 2; r++) for(let c = 0; c < 6; c++){ A.spawn("mushroom", "squad_bag", c, r, 0); }
  await wait(12);
  assert(A.bagItems().length === 12 && A.bag().cells === 12 && S.win === "night", "玩家单人小队背包填满 6×2=12 格");
  await click("#win-night .na-side-btns [data-act=open-bag]");
  assert(S.win === "bag" && onePage("#win-bag"), "《夜间行动》【小队背包】按钮进入全屏《小队背包》页（非弹窗）");
  const bottle2 = A.floorItems().find(it => it.key === "empty_bottle");
  await drag(itemEl(bottle2.id), cellPt("#bag-grid", 0, 0));
  assert(A.item(bottle2.id).region === "floor" && toastText() === "这里没有连片的地方放它" && A.bagItems().length === 12, "小队背包满：拖入弹回原处，飘字这里没有连片的地方放它");
  await click("#bag-back");
  assert(S.win === "night" && onePage("#win-night"), "关闭全屏《小队背包》回到《夜间行动》");
  P.demo("shrink"); await wait(16);
  assert(S.win === "bag" && S.bagOpen && onePage("#win-bag") && A.bagRows() === 7 && A.bag().cells === 42, "缩容演示在全屏《小队背包》中：M=3、总战力 241、6×7=42 格");
  assert(A.bagItems().length === 4 && A.overflowItems().length === 3, "缩容后 4 件物品全部保留，其中 3 件超出当前容量");
  assert($("#bag-warn").classList.contains("on") && $("#bag-warn").textContent.includes("已有 3 件物品超出当前 6×7"), "窗口提示容量缩小，已有物品不丢失、不自动移动，只能取出");
  assert(all("#bag-overflow .overflow-card").length === 3, "超出容量的物品单独保留展示，仍在原位");
  const scaleItem = A.bagItems().find(it => it.key === "dragon_scale");
  const scaleBefore = { col:scaleItem.col, row:scaleItem.row, rot:scaleItem.rot };
  const putBack = A.move(scaleItem.id, "squad_bag", 5, 0, 0);
  assert(putBack.ok === false && putBack.msg === "小队背包容量不足", "容量不足期间尝试放入：失败并提示小队背包容量不足");
  assert(A.item(scaleItem.id).col === scaleBefore.col && A.item(scaleItem.id).row === scaleBefore.row && A.item(scaleItem.id).rot === scaleBefore.rot, "缩容后已有物品不自动移动／落位");
  await drag(itemEl(scaleItem.id), cellPt("#g-floor", 0, 3));
  assert(A.item(scaleItem.id).region === "floor" && A.item(scaleItem.id).col === 0 && A.item(scaleItem.id).row === 3, "容量不足期间仍可把超出容量的物品取出到主物品栏");
  assert(A.bagItems().length === 3 && A.overflowItems().length === 2, "取出 1 件后包内剩 3 件，超出容量 2 件");
  const wood = A.bagItems().find(it => it.key === "dragon_wood"), herbLeft = A.bagItems().find(it => it.key === "herb");
  assert(wood && wood.col === 2 && wood.row === 6 && wood.rot === 1 && herbLeft && herbLeft.col === 4 && herbLeft.row === 8 && herbLeft.rot === 1, "其余物品保持原位与原朝向");
  await click("#bag-back");
  assert(S.win === "squad" && !S.bagOpen && onePage("#win-squad"), "关闭全屏《小队背包》回到全屏《小队与雇佣》");
  await click('#sq-hired .merc-card[data-explorer="70022"]');
  assert(S.active.includes(70022) && A.bagRows() === 9 && A.overflowItems().length === 0 && A.bagItems().length === 3, "70022 切回出战：容量恢复 6×9，剩余物品重新可放入");
  await click("#sq-back");
  assert(S.win === "night" && onePage("#win-night"), "关闭全屏《小队与雇佣》回到《夜间行动》");
  await click("#win-night .na-side-btns [data-act=open-bag]");
  await wait(8);
  assert(S.win === "bag" && onePage("#win-bag") && !$("#bag-warn").classList.contains("on"), "容量恢复后警告消失，可继续放入");
  await click("#bag-back");

  /* ---------- ⑥ 收尾 ---------- */
  assert(P.data.EXPLORERS.find(e => e.id === 70022).atk === 26 && P.data.EXPLORERS.find(e => e.id === 70022).def === 24 && P.data.EXPLORERS.find(e => e.id === 70022).vit === 26, "70022 卡恩三维 26／24／26（样例数值）");
  assert(P.data.SPOTS.find(s => s.id === 72005).power === 280 && P.data.SPOTS.find(s => s.id === 72005).need.atk === 105 && P.data.SPOTS.find(s => s.id === 72005).need.def === 95 && P.data.SPOTS.find(s => s.id === 72005).need.vit === 100, "72005 门槛 280／105／95／100（样例数值）");
  A.reset(); await wait(8);
  return "PASS  " + seen.length + " 项：" + nl + "  " + seen.join(nl + "  ");
})()`;
const ASSERT_18 = `(async () => {
  const $ = s => document.querySelector(s);
  const all = s => [...document.querySelectorAll(s)];
  const seen = [];
  const assert = (c, l) => { if (!c) throw new Error(l + " —— 不成立"); seen.push(l); };
  const wait = ms => new Promise(r => setTimeout(r, ms));
  const nl = ${NL};
  const txt = el => (typeof el === "string" ? $(el) : el).textContent.trim();
  const click = async s => { $(s).click(); await wait(8); };
  const isStamp = s => new RegExp("^[0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}:[0-9]{2}$").test(s);
  const P = window.PROTO, A = P && P.api;
  assert(P && P.version === "18", "原型暴露 PROTO（version=18）");
  assert($("#screen-title").classList.contains("on"), "启动停在标题画面");
  assert(all("#screen-title .btn").map(e => e.textContent.trim()).join("|") === "继续游戏|新游戏|载入游戏|退出游戏", "标题画面四个按钮：继续游戏在第一位");
  assert(!$("#btn-continue").classList.contains("disabled"), "存在可读存档时【继续游戏】可用");
  assert(!$("#btn-hotkey") && !$("#menu-hotkey") && !$("#hotkey"), "不提供快捷键修改入口（保存快捷键固定 F5）");
  assert($("#console") && txt("#console").indexOf("[init]") >= 0, "控制台默认打开，含初始化日志");
  const ns = document.querySelector("noscript");
  assert(ns && ns.textContent.indexOf("拦截") >= 0, "带 <noscript> 提示（脚本被拦截时能看到原因）");
  const stageR = $("#stage").getBoundingClientRect();
  const scale = stageR.width / 1920;
  const box = sel => { const r = $(sel).getBoundingClientRect(); return { x:(r.left-stageR.left)/scale, y:(r.top-stageR.top)/scale, w:r.width/scale, h:r.height/scale }; };
  const tb = all("#screen-title .btn").map(e => { const r = e.getBoundingClientRect(); return { t:(r.top-stageR.top)/scale, b:(r.bottom-stageR.top)/scale, l:(r.left-stageR.left)/scale, x:(r.right-stageR.left)/scale }; });
  let titleOK = true;
  tb.forEach((b, i) => { if (b.t < 0 || b.b > 1080 || b.l < 0 || b.x > 1920) titleOK = false; if (i && b.t < tb[i-1].b - 0.5) titleOK = false; });
  assert(titleOK, "标题五个按钮在舞台内且互不重叠");

  $("#btn-load").click(); await wait(8);
  assert($("#slots").classList.contains("on"), "点击【载入游戏】打开存档槽列表");
  const rows = all("#slots .slot-row");
  assert(rows.length === 10, "存档槽列表列出 10 个槽位");
  const sl = box("#slots-panel");
  let rowsOK = true;
  const rowPos = rows.map(r => { const x = r.getBoundingClientRect(); return { t:(x.top-stageR.top)/scale, b:(x.bottom-stageR.top)/scale, l:(x.left-stageR.left)/scale, r:(x.right-stageR.left)/scale }; });
  rowPos.forEach(p => { if (p.t < sl.y || p.b > sl.y + sl.h || p.l < sl.x || p.r > sl.x + sl.w) rowsOK = false; });
  for (let c = 0; c < 2; c++) for (let i = 1; i < 5; i++) { const a = rowPos[c*5+i-1], b = rowPos[c*5+i]; if (b.t < a.b - 0.5) rowsOK = false; }
  assert(rowsOK, "10 个槽位格都在面板内，两列各自 5 行互不重叠");
  assert(Math.abs(rowPos[0].l - rowPos[4].l) < 1 && Math.abs(rowPos[5].l - rowPos[9].l) < 1 && rowPos[5].l > rowPos[0].l + 400, "槽位分两列：左列槽位 1–5、右列槽位 6–10");
  assert(Math.abs(rowPos[0].t - rowPos[5].t) < 1 && rowPos[4].t > rowPos[0].t + 500, "每列 5 行：左右同排对齐");
  const shotR = rows[0].querySelector(".slot-shot").getBoundingClientRect();
  assert(Math.abs(shotR.width/scale - 256) < 1 && Math.abs(shotR.height/scale - 144) < 1, "槽位截图缩略图放大为 256 × 144");
  assert(rows[0].dataset.state === "ok" && txt(rows[0].querySelector(".slot-day")) === "第 12 天", "可读槽位显示当前天数");
  assert(isStamp(txt(rows[0].querySelector(".slot-time"))), "槽位显示到秒的现实保存时间");
  assert(txt(rows[0].querySelector(".slot-cash")).indexOf("1480") >= 0, "槽位显示现金");
  assert(txt(rows[0].querySelector(".slot-shot .shot-day")) === "第 12 天" && txt(rows[0].querySelector(".slot-shot .shot-cash")).indexOf("1480") >= 0, "槽位缩略图显示保存时的主界面（第 12 天 · 1480 μ）");
  assert(!rows[1].querySelector(".slot-shot .shot") && !rows[7].querySelector(".slot-shot .shot"), "空槽位与异常槽位没有截图缩略图");
  assert(rows[1].dataset.state === "empty" && rows[1].classList.contains("disabled"), "空槽位在载入模式下置灰");
  assert(rows[7].dataset.state === "corrupt" && txt(rows[7].querySelector(".slot-day")) === "存档损坏", "损坏槽位显示「存档损坏」");
  assert(rows[9].dataset.state === "incompatible" && txt(rows[9].querySelector(".slot-day")) === "版本不兼容", "旧版本槽位显示「版本不兼容」");
  rows[1].click(); await wait(8);
  assert($("#slots").classList.contains("on"), "载入模式下空槽位不可单击");
  rows[7].click(); await wait(8);
  assert(txt("#toast").indexOf("存档损坏，无法载入") >= 0, "单击损坏槽位飘字「存档损坏，无法载入」");
  rows[9].click(); await wait(8);
  assert(txt("#toast").indexOf("存档版本不兼容，无法载入") >= 0, "单击不兼容槽位飘字「存档版本不兼容，无法载入」");
  await click("#slots-close");
  assert(!$("#slots").classList.contains("on"), "✕ 关闭存档槽列表");

  $("#btn-continue").click(); await wait(10);
  assert($("#screen-game").classList.contains("on"), "【继续游戏】进入柜台画面");
  assert(txt("#hud-day") === "第 28 天", "继续游戏载入保存时间最晚的可读槽位（第 28 天）");
  assert(txt("#hud-cash").indexOf("3120") >= 0, "继续游戏恢复该槽位现金");
  assert(txt("#hud-slot") === "当前槽位：6", "继续游戏把该槽位设为当前槽位");

  A.addCash(100); await wait(8);
  await click("#btn-menu");
  assert($("#sys-menu").classList.contains("on") && txt("#menu-slot") === "当前槽位：6", "【菜单】打开系统菜单并显示当前槽位");
  assert(all("#sys-menu .menu-btn").length === 5 && !$("#menu-hotkey"), "系统菜单五个按钮，无快捷键设置入口");
  await click("#menu-save");
  assert($("#slots").classList.contains("on") && txt("#slots-title") === "选择要保存的槽位", "保存游戏打开槽位列表（保存模式）");
  const cur = $('#slots .slot-row[data-slot="6"]');
  assert(txt(cur.querySelector(".slot-current")) === "当前", "当前槽位行加「当前」标记");
  assert(txt(cur.querySelector(".slot-day")) === "第 28 天" && txt(cur.querySelector(".slot-cash")).indexOf("3120") >= 0, "列表摘要读已写入文件，不显示未保存的 3220");
  $('#slots .slot-row[data-slot="2"]').click(); await wait(10);
  assert(!$("#slots").classList.contains("on") && !$("#sys-menu").classList.contains("on"), "保存到空槽位后关闭列表与系统菜单");
  assert(txt("#toast") === "已保存到槽位 2", "保存成功飘字带槽位号");
  assert(A.slot(2).state === "ok" && A.slot(2).day === 28 && A.slot(2).cash === 3220 && isStamp(A.slot(2).savedAtText), "槽位 2 写入当前状态且保存时间到秒");
  assert(A.state().currentSlot === 2 && txt("#hud-slot") === "当前槽位：2", "保存到其他槽位后当前槽位改为槽位 2");
  await click("#btn-menu"); await click("#menu-save");
  const r2 = $('#slots .slot-row[data-slot="2"]');
  assert(txt(r2.querySelector(".slot-shot .shot-day")) === "第 28 天" && txt(r2.querySelector(".slot-shot .shot-cash")).indexOf("3220") >= 0, "新保存的槽位缩略图反映保存时主界面（第 28 天 · 3220 μ）");
  await click("#slots-close"); await click("#menu-close");

  await click("#btn-menu"); await click("#menu-save");
  $('#slots .slot-row[data-slot="1"]').click(); await wait(8);
  assert($("#confirm").classList.contains("on") && txt("#confirm-text").indexOf("覆盖槽位 1 的存档") >= 0, "保存到其他已有存档的槽位先弹覆盖确认");
  await click("#confirm-cancel");
  assert(!$("#confirm").classList.contains("on") && $("#slots").classList.contains("on") && A.slot(1).day === 12, "取消覆盖：槽位 1 不变并回到槽位列表");
  $('#slots .slot-row[data-slot="1"]').click(); await wait(8);
  await click("#confirm-ok"); await wait(10);
  assert(A.slot(1).day === 28 && A.state().currentSlot === 1 && !$("#slots").classList.contains("on") && !$("#sys-menu").classList.contains("on"), "确认覆盖写入槽位 1 并改绑当前槽位");

  await click("#btn-menu"); await click("#menu-load");
  assert($("#slots").classList.contains("on") && txt("#slots-title") === "选择要载入的存档", "系统菜单【载入游戏】打开槽位列表（载入模式）");
  $('#slots .slot-row[data-slot="3"]').click(); await wait(8);
  assert($("#confirm").classList.contains("on") && txt("#confirm-text").indexOf("载入槽位 3") >= 0, "游戏内载入先弹确认");
  await click("#confirm-cancel");
  assert($("#slots").classList.contains("on"), "取消载入回到槽位列表");
  $('#slots .slot-row[data-slot="3"]').click(); await wait(8);
  await click("#confirm-ok"); await wait(10);
  assert(txt("#hud-day") === "第 5 天" && A.state().currentSlot === 3 && !$("#slots").classList.contains("on") && !$("#sys-menu").classList.contains("on") && !$("#confirm").classList.contains("on"), "确认载入槽位 3（第 5 天）并关闭所有浮层");

  A.nextDay(); await wait(8);
  assert(txt("#hud-day") === "第 6 天" && A.slot(3).day === 6 && isStamp(A.slot(3).savedAtText), "过夜 → 下一天并把自动保存静默写入当前槽位");
  A.addCash(50); await wait(8);
  const before = A.slot(3).cash;
  document.dispatchEvent(new KeyboardEvent("keydown", { key:"F5", bubbles:true, cancelable:true })); await wait(10);
  assert(A.slot(3).cash === before + 50, "保存快捷键 F5 直接写入当前槽位");
  assert(txt("#toast") === "已保存到槽位 3", "快捷键保存飘字带槽位号");

  await click("#btn-menu");
  await click("#menu-back-title");
  assert($("#confirm").classList.contains("on") && txt("#confirm-text").indexOf("返回标题") >= 0, "返回标题先弹确认");
  await click("#confirm-cancel");
  assert($("#sys-menu").classList.contains("on"), "取消返回标题留在系统菜单");
  await click("#menu-back-title"); await click("#confirm-ok"); await wait(10);
  assert($("#screen-title").classList.contains("on") && A.state().currentSlot === 0, "确认返回标题，当前槽位清空");

  $("#btn-load").click(); await wait(8);
  assert(txt($('#slots .slot-row[data-slot="1"] .slot-current')) === "", "标题画面的槽位列表没有「当前」标记");
  const noConfirmBefore = !$("#confirm").classList.contains("on");
  $('#slots .slot-row[data-slot="1"]').click(); await wait(10);
  assert($("#screen-game").classList.contains("on") && !$("#confirm").classList.contains("on") && noConfirmBefore, "标题画面选可读槽位直接载入（不弹确认）");

  A.returnToTitle(); await wait(8);
  $("#btn-new").click(); await wait(8);
  assert($("#slots").classList.contains("on") && txt("#slots-title") === "选择新游戏的存档槽", "【新游戏】打开槽位列表（新游戏模式）");
  $('#slots .slot-row[data-slot="1"]').click(); await wait(8);
  assert($("#confirm").classList.contains("on") && txt("#confirm-text").indexOf("开始新游戏会覆盖它") >= 0, "新游戏选已有存档文件的槽位先弹覆盖确认");
  await click("#confirm-cancel");
  assert($("#slots").classList.contains("on") && A.slot(1).day === 28, "取消新游戏覆盖，回槽位列表且原存档不变");
  $('#slots .slot-row[data-slot="4"]').click(); await wait(10);
  assert($("#screen-game").classList.contains("on") && txt("#hud-day") === "第 1 天" && txt("#hud-cash").indexOf("1000") >= 0 && A.state().currentSlot === 4, "新游戏选空槽 4：写入第 1 天初始存档并进入");
  assert(A.slot(4).state === "ok" && A.slot(4).day === 1, "槽位 4 已写入第 1 天初始状态");

  A.endRun(); await wait(8);
  assert($("#settle").classList.contains("on") && A.slot(4).day === 1, "本局结束显示结算画面且不写存档");
  await click("#settle-load");
  assert($("#slots").classList.contains("on") && txt($('#slots .slot-row[data-slot="4"] .slot-current')) === "当前", "本局结束【读档】打开槽位列表并标出当前槽位");
  $('#slots .slot-row[data-slot="8"]').click(); await wait(8);
  assert(txt("#toast").indexOf("存档损坏，无法载入") >= 0, "读档列表点损坏槽位只提示，不载入");
  $('#slots .slot-row[data-slot="6"]').click(); await wait(10);
  assert($("#screen-game").classList.contains("on") && txt("#hud-day") === "第 28 天" && !$("#confirm").classList.contains("on") && !$("#settle").classList.contains("on"), "本局结束选可读槽位直接载入（不弹确认），结算画面解除");

  A.clearAll(); await wait(8);
  assert($("#screen-title").classList.contains("on") && $("#btn-continue").classList.contains("disabled") && $("#btn-load").classList.contains("disabled"), "没有可读存档时【继续游戏】置灰；没有存档文件时【载入游戏】置灰");
  $("#btn-continue").click(); await wait(8);
  assert($("#screen-title").classList.contains("on"), "置灰的【继续游戏】单击无效");
  $("#btn-new").click(); await wait(8);
  $('#slots .slot-row[data-slot="5"]').click(); await wait(10);
  assert($("#screen-game").classList.contains("on") && A.slot(5).day === 1 && txt("#hud-slot") === "当前槽位：5", "没有存档时仍可【新游戏】选空槽 5 开局");
  A.reset(); await wait(8);
  return "PASS  " + seen.length + " 项：" + nl + "  " + seen.join(nl + "  ");
})()`;

const PROFILES = {
  "01": {
    id: "01",
    title: "01 店铺",
    file: "策划/功能文档/01-店铺-交互原型.html",
    stages: STAGE_01,
    stageHelp: "--stage 只认 buy / sell",
    assert: ASSERT_01,
  },
  "02": {
    id: "02",
    title: "02 物品与背包",
    file: "策划/功能文档/02-物品与背包-交互原型.html",
    stages: STAGE_02,
    stageHelp: "--stage 只认 detail / trash",
    assert: ASSERT_02,
  },
  "04": {
    id: "04",
    title: "04 日程与管理费",
    file: "策划/功能文档/04-日程结算与商会管理费-交互原型.html",
    stages: STAGE_04,
    stageHelp: "--stage 只认 calendar / night / status",
    assert: ASSERT_04,
  },
  "18": {
    id: "18",
    title: "18 存档系统",
    file: "策划/功能文档/18-存档系统-交互原型.html",
    stages: STAGE_18,
    stageHelp: "--stage 只认 slots / menu",
    assert: ASSERT_18,
  },
  "15": {
    id: "15",
    title: "15 夜晚行动",
    file: "策划/功能文档/15-夜晚行动-交互原型.html",
    stages: STAGE_15,
    stageHelp: "--stage 只认 night / early / late / squad / cashpoor / no22 / explore / result / bag / shrink",
    assert: ASSERT_15,
  },
};

const PROFILE = PROFILES[PROFILE_ARG] ||
  (/18-/.test(path.basename(target)) ? PROFILES["18"]
    : /15-/.test(path.basename(target)) ? PROFILES["15"]
    : /04-/.test(path.basename(target)) ? PROFILES["04"]
      : /02-/.test(path.basename(target)) ? PROFILES["02"] : PROFILES["01"]);
if (PROFILE_ARG && !PROFILES[PROFILE_ARG]) {
  console.error("--profile 只认 01 / 02 / 04 / 15 / 18");
  process.exit(2);
}
const profileLabel = "【" + PROFILE.title + "】" + path.relative(ROOT, target);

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
    if (!PROFILE.stages[STAGE]) throw new Error(PROFILE.stageHelp);
    const staged = await send("Runtime.evaluate", {
      awaitPromise: true, returnByValue: true, expression: PROFILE.stages[STAGE],
    });
    if (staged.exceptionDetails) throw new Error("摆货失败：" + (staged.exceptionDetails.exception?.description || ""));
    console.log(profileLabel + " 已摆出「" + STAGE + "」态 —— " + JSON.stringify(staged.result.value));
    if (wantShot) {
      fs.mkdirSync(path.dirname(SHOT), { recursive: true });
      const pic = await send("Page.captureScreenshot", { format: "png", captureBeyondViewport: true });
      fs.writeFileSync(SHOT, Buffer.from(pic.data, "base64"));
      console.log("截图 " + path.relative(ROOT, SHOT));
    }
    ws.close();
    return;
  }

  console.log(profileLabel);
  const { exceptionDetails, result } = await send("Runtime.evaluate", {
    awaitPromise: true, returnByValue: true, expression: PROFILE.assert,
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
