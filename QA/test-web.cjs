// Run after Offline.exe. The browser only opens generated local pages.
const { chromium } = require("playwright");
const fs = require("node:fs");
const path = require("node:path");
const { pathToFileURL } = require("node:url");
const assert = require("node:assert/strict");

async function verify(browser) {
  const root = path.join(process.argv[2], "User", "Practice");
  const pages = {};
  for (const folder of fs.readdirSync(root)) {
    const file = path.resolve(root, folder, "start.html");
    if (!fs.existsSync(file)) continue;
    const html = fs.readFileSync(file, "utf8");
    const name = html.includes("consoleTab") ? "orientation" : html.includes("fixtures") ? "profile" : "hello";
    pages[name] = pathToFileURL(file).href;
  }
  const p = await browser.newPage({ viewport: { width: 1010, height: 760 } });
  const errors = [];
  p.on("pageerror", e => errors.push(e.message));
  await p.route("**/*", route => route.request().url().startsWith("file:") ? route.continue() : route.abort());
  p.setDefaultTimeout(5000);
  async function stage(n) {
    assert((await p.title()).endsWith(" · " + n));
  }
  const ids = ["files", "search", "debug", "gutter", "breakpoints", "consoleTab"];
  for (const width of [1010, 390]) {
    await p.setViewportSize({ width, height: 810 });
    await p.goto(pages.orientation);
    await p.click("#zones");
    assert.equal(await p.innerText("#title"), "标题栏");
    await p.click(".rail");
    assert.equal(await p.innerText("#title"), "活动栏");
    for(let i=0;i<3;i++) await p.click("#reset");
    assert.equal(await p.innerText("#title"), "底部面板");
    await p.click("#reset");
    await stage(0);
    await p.hover("#git");
    await p.keyboard.press("F2");
    assert.match(await p.innerText("#note"), /源代码管理/);
    await p.click("#explore");
    await p.hover("#terminal");
    assert.match(await p.innerText("#note"), /命令/);
    await p.click("#files");
    await stage(0);
    assert.equal(await p.innerText("#title"), "自由探索");
    await p.click("#explore");
    await stage(0);
    await p.click("#git");
    assert.match(await p.innerText("#feedback"), /源代码管理/);
    await stage(0);
    for (const [i, id] of ids.entries()) {
      await stage(i);
      assert.equal(await p.locator(".target").count(), 1);
      assert.equal(await p.locator(".target").getAttribute("id"), id);
      assert(await p.locator(".target").isVisible());
      assert.equal(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
      if (width === 1010 && process.env.LEARNDESK_CAPTURE)
        await p.locator("main").screenshot({ path: path.join(process.env.LEARNDESK_CAPTURE, "step" + i + ".png") });
      await p.click("#" + id);
    }
    await stage(6);
    assert.equal(await p.locator(".target").count(), 0);
    assert.match(await p.innerText("#entry"), /main.py/);
    assert.match(await p.innerText("#console"), /调试控制台已打开/);
    await p.click("#back");
    await stage(5);
    await p.click("#reset");
    await stage(0);
    console.log("PASS orientation", width);
  }
  await p.goto(pages.profile);
  await p.click("#run");
  await stage(1);
  assert.match(await p.innerText("#feedback"), /TypeError/);
  for (const [expression, n] of [
    ["res.user.name", 1], ["res.data.user.name", 2],
    ["res.data.user?.name", 2], ["res.name", 1],
    ['res.data.user?.name ?? "访客"', 3]
  ]) {
    await p.fill("#expr", expression);
    await p.press("#expr", "Enter");
    await stage(n);
  }
  assert.equal(await p.locator(".good").count(), 4);
  await p.reload();
  await stage(0);
  await p.goto(pages.hello);
  await p.getByRole("button", { name: "查看第一行" }).click();
  await stage(1);
  assert.match(await p.innerText("#sample"), /小明/);
  assert.deepEqual(errors, []);
  console.log("PASS profile, greeting, no page errors");
}
(async () => {
  const browser = await chromium.launch({ channel: "chrome", headless: true });
  try { await verify(browser); } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });
