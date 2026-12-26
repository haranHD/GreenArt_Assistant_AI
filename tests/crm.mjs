import assert from "node:assert/strict";
export async function checkCrm(p, click, see) {
  await click("CRM");
  await see("Total customers");
  await click("Add customer");
  const fill = (name, value) => p.getByLabel(name, { exact: true }).fill(value);
  await fill("Full name *", "Browser customer");
  await fill("Phone number *", "9876543210");
  await click("Add requirement");
  await fill("Location *", "Chennai");
  await fill("Maximum budget (₹)", "2500000");
  await click("Save customer");
  await see("Browser customer");
  await see("Chennai");
  await click("Record interaction");
  await fill("Interaction note", "Discussed budget");
  await click("Save");
  await see("Discussed budget");
  await click("Schedule follow-up");
  await fill("Title *", "Arrange visit");
  await fill(
    "Date and time (IST) *",
    new Date().getFullYear() + 1 + "-08-12 11:30",
  );
  await click("Save");
  await see("Arrange visit");
  await click("Complete");
  await click("Confirm");
  await see("Completed");
  await click("Back");
  await fill("Search", "Browser customer");
  await click("Apply filters");
  await see("Browser customer");
  await p.setViewportSize({ width: 390, height: 840 });
  await p.waitForTimeout(250);
  assert.ok(
    await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth),
  );
  await p.setViewportSize({ width: 1440, height: 940 });
}
export async function checkExpired(p, click, see) {
  await click("CRM");
  await see("Browser customer");
  await see("Subscription expired · View only");
  assert.equal(
    await p.getByRole("button", { name: "Add customer", exact: true }).count(),
    0,
  );
}
