import { test } from "node:test";
import assert from "node:assert/strict";
import { createServer } from "node:http";
import { readFile } from "node:fs/promises";
import { createRequire } from "node:module";
import { resolve, sep } from "node:path";
const { chromium } = createRequire(import.meta.url)("playwright-core");
test("workspace navigation, preferences and disconnected states", async (t) => {
  const root = resolve("dist");
  const server = createServer(async (req, res) => {
    const path = resolve(root, "." + req.url.split("?")[0]);
    if (!path.startsWith(root + sep) && path !== root)
      return res.writeHead(403).end();
    try {
      const js = path.endsWith(".js"),
        css = path.endsWith(".css");
      res.setHeader(
        "Content-Type",
        js ? "text/javascript" : css ? "text/css" : "text/html; charset=utf-8",
      );
      res.end(await readFile(js || css ? path : resolve(root, "index.html")));
    } catch {
      res.writeHead(404).end();
    }
  });
  const api = process.env.TEST_API_URL;
  await new Promise((done) =>
    server.listen(api ? 18081 : 0, "127.0.0.1", done),
  );
  t.after(() => server.close());
  const browser = await chromium.launch({
    channel: process.env.BROWSER_CHANNEL || "msedge",
    headless: true,
  });
  t.after(() => browser.close());
  const p = await browser.newPage({ viewport: { width: 1440, height: 940 } });
  p.setDefaultTimeout(6000);
  const errors = [];
  p.on("pageerror", (e) => {
    errors.push(e.message);
    console.error(e.message);
  });
  const click = (name) =>
    p.getByRole("button", { name, exact: true }).first().click();
  const see = (text) => p.getByText(text, { exact: true }).first().waitFor();
  const ready = api ? p.waitForResponse(api + "/health/ready") : null;
  await p.goto("http://127.0.0.1:" + server.address().port);
  if (ready) {
    const response = await ready;
    assert.equal(response.status(), 200);
    assert.equal((await response.json()).status, "Ready");
    assert.equal(
      response.headers()["access-control-allow-origin"],
      "http://127.0.0.1:18081",
    );
  }
  await see("Business overview");
  await see("New leads today");
  assert.equal(await p.getByText("—", { exact: true }).count(), 4);
  for (const [name, slug] of Object.entries({
    Leads: "leads",
    "AI Assistant": "assistant",
    Automation: "automation",
    Reports: "reports",
    CRM: "crm",
    "Document OCR": "ocr",
    "Meta Ads": "meta-ads",
    Settings: "settings",
    Subscription: "subscription",
  })) {
    await click(name);
    await p.waitForURL("**/business/" + slug);
    await p.getByRole("heading", { name, exact: true }).first().waitFor();
  }
  await see("Subscription status unavailable.");
  await click("Settings");
  await see("No account connected");
  await click("தமிழ் · Partial translation");
  await p.reload();
  await see("முகப்பு");
  await click("English");
  await click("Home");
  for (const width of [1440, 1024, 768, 390, 320]) {
    await p.setViewportSize({ width, height: 800 });
    await see("New leads today");
    await p.waitForTimeout(350);
    if (width === 1440 || width === 390)
      await p.screenshot({ path: "dist/" + width + ".png" });
    assert.ok(
      await p.evaluate(
        () => document.documentElement.scrollWidth <= innerWidth,
      ),
    );
    await click("AI Assistant");
    await see("AI Assistant is not connected.");
    await click("Home");
  }
  await click("Exit workspace");
  await click("Exit");
  await click("Enter workspace");
  await see("Business overview");
  assert.deepEqual(errors, []);
});
