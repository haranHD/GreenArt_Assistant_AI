import { testCatalog, checkSubscription } from "./subscriptions.mjs";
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
  p.setDefaultTimeout(12000);
  const errors = [];
  p.on("response", (res) => {
    if (res.status() >= 400 && res.status() !== 401)
      console.error(res.status(), new URL(res.url()).pathname);
  });
  p.on("requestfailed", (req) =>
    console.error(new URL(req.url()).pathname, req.failure()?.errorText),
  );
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
  if (api && process.env.GREENART_BROWSER_KEY) {
    await p
      .getByLabel("Development credential")
      .fill(process.env.GREENART_BROWSER_KEY);
    await click("Continue");
    await see("Create your business workspace");
    const create = async (name) => {
      await p.getByLabel("Business name").fill(name);
      await click("Individual Agent");
      await click("Create Workspace");
      await see(name);
    };
    const catalog = testCatalog();
    const created = p.waitForResponse(
      (r) =>
        r.request().method() === "POST" && r.url().endsWith("/organizations"),
    );
    await create("Workspace A");
    const id = (await (await created).json()).id;
    await checkSubscription(catalog, id, p, click, see);
    let releaseCrm;
    if (catalog) {
      const holdCrm = new Promise((resolve) => {
        releaseCrm = resolve;
      });
      await p.route(
        "**/crm/customers?*",
        async (route) => {
          const response = await route.fetch();
          await holdCrm;
          await route.fulfill({ response }).catch(() => {});
        },
        { times: 1 },
      );
      const pending = p.waitForRequest((r) =>
        r.url().includes("/crm/customers?"),
      );
      await click("CRM");
      await pending;
    }
    await click("Settings");
    await click("Manage team");
    await see("Team management");
    await click("Back to workspace");
    await click("Settings");
    await click("Create another workspace");
    await create("Workspace B");
    if (releaseCrm) {
      await click("CRM");
      releaseCrm();
      await see("A subscription is required.");
      assert.equal(await p.getByText("Browser customer").count(), 0);
    }
    await see("● No subscription");
    await click("Subscription");
    let release;
    const hold = new Promise((done) => {
      release = done;
    });
    await p.route(
      "**/organizations/*/subscription",
      async (route) => {
        const response = await route.fetch();
        await hold;
        await route.fulfill({ response }).catch(() => {});
      },
      { times: 1 },
    );
    const waiting = p.waitForRequest((r) => r.url().endsWith("/subscription"));
    await click("Refresh access");
    await waiting;
    await click("Settings");
    await click("Switch organization");
    await click("Open Workspace A");
    await see("New leads today");
    await see("Workspace A");
    release();
    if (catalog) await see("● Expired");
    assert.equal(await p.getByText("Workspace B", { exact: true }).count(), 0);
    await click("Settings");
    await p.route(
      "**/api/v1/business/me",
      (route) => route.fulfill({ status: 401 }),
      { times: 1 },
    );
    await click("Switch organization");
    await see("Your session expired. Sign in again.");
    assert.equal(await p.getByText("Workspace A", { exact: true }).count(), 0);
    await p
      .getByLabel("Development credential")
      .fill(process.env.GREENART_BROWSER_KEY);
    await click("Continue");
    await click("Open Workspace B");
    await click("Settings");
    await click("Sign out");
  }
  if (api) await click("View offline workspace");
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
  if (api) await click("View offline workspace");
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
  if (api) await click("View offline workspace");
  await see("Business overview");
  assert.deepEqual(errors, []);
});
