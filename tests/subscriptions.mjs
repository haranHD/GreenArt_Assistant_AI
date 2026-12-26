import { checkCrm, checkExpired } from "./crm.mjs";
import { execFileSync } from "node:child_process";
import { createHash, randomBytes, randomUUID } from "node:crypto";
import { mkdtempSync, writeFileSync, unlinkSync, rmdirSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import assert from "node:assert/strict";

// Available only to the isolated browser runner. The API has no HTTP grant route.
export function testCatalog() {
  const dll = process.env.GREENART_TEST_API_DLL;
  if (!dll) return null;
  if (
    !/^Host=127\.0\.0\.1;Port=55433;Database=greenart_business_ai_tests;Username=greenart_test;Password=[A-Za-z0-9+/=]+;Timeout=3$/.test(
      process.env.ConnectionStrings__Business,
    )
  )
    throw Error("Wrong test target");
  const key = randomBytes(32).toString("hex");
  const env = {
    ...process.env,
    SubscriptionAdmin__Enabled: "true",
    GREENART_SUBSCRIPTION_ADMIN: key,
    SubscriptionAdmin__Digest: createHash("sha256")
      .update(key)
      .digest("hex")
      .toUpperCase(),
  };
  function run(...args) {
    return execFileSync("dotnet", [dll, "subscriptions", ...args], {
      env,
      encoding: "utf8",
      windowsHide: true,
    });
  }
  const dir = mkdtempSync(join(tmpdir(), "greenart-fixture-"));
  const file = join(dir, "terms.json");
  const code = randomUUID();
  try {
    writeFileSync(
      file,
      JSON.stringify({
        code,
        packageKey: code,
        version: 1,
        name: "Browser fixture",
        priceMinorUnits: 100,
        currency: "INR",
        maxTeamMembers: 2,
        features: [
          { featureKey: "CRM", isEnabled: true },
          {
            featureKey: "AI_ASSISTANT",
            isEnabled: true,
            usageLimit: 0,
            usagePeriod: "CalendarMonth",
          },
        ],
      }),
    );
    const plan = run("plan-create", file).match(/Draft ([a-f0-9-]{36})/)[1];
    run("plan-publish", plan);
    return { plan, run };
  } finally {
    unlinkSync(file);
    rmdirSync(dir);
  }
}

export async function checkSubscription(catalog, id, p, click, see) {
  await click("Subscription");
  await see(
    "Your workspace is ready. A subscription is required for premium features and additional seats.",
  );
  await see("Available packages");
  if (!catalog) return;
  const { run, plan } = catalog;
  const sub = run("grant", id, plan).match(
    /Development grant ([a-f0-9-]{36})/,
  )[1];
  await click("Refresh access");
  await see("Local development grant · No payment");
  await see("1 of 2 seats available");
  await checkCrm(p, click, see);
  await click("AI Assistant");
  await see("The usage limit has been reached.");
  await click("Review subscription");
  run("suspend", id, sub);
  await click("Refresh access");
  await see("Subscription access is suspended.");
  run("resume", id, sub);
  run("expire", id, sub);
  await click("Refresh access");
  await see(
    "Your subscription has expired. Your organization data is retained.",
  );
  await checkExpired(p, click, see);
  await click("Settings");
  assert.equal(await p.getByText("No account connected").count(), 0);
  run("plan-retire", plan);
}
