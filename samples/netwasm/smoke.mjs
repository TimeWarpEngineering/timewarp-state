// #region Purpose
// Verify dispatch outcomes, binding invalidation and component disposal in Chromium.
// #endregion

async page => {
  await page.reload();
  const panels = page.locator("strong");
  const click = name => page.getByRole("button", {name, exact: true}).click();
  async function check(name, status, left, right) {
    await click(name);
    await page.getByText(status, {exact: true}).waitFor({timeout: 3000});
    const reads = left + right + 1;
    const expected = [left, right, left, right].map((value, index) =>
      `${value} · reads ${index < 2 ? reads : value + 1}`);
    const actual = await panels.allTextContents();
    if (actual.join() !== expected.join()) throw Error(`${name} expected ${expected}, got ${actual}`);
  }
  await check("Increment", "Clone committed", 1, 0);
  await check("Save async", "Clone committed", 1, 1);
  await check("Reject save", "Rollback verified", 1, 1);
  await check("Cancel save", "Cancellation verified", 1, 1);
  await check("Concurrent", "Concurrent commit preserved", 2, 1);
  const probe = page.getByText("Mounted probe · 2 increments");
  await probe.waitFor();
  await click("Unmount probe");
  await probe.waitFor({state: "detached"});
  await check("Increment", "Clone committed · Probe disposed", 3, 1);
  await click("Reset");
  await page.getByText("Store reset · Probe disposed", {exact: true}).waitFor({timeout: 3000});
  const reset = await panels.allTextContents();
  if (reset.join() !== "0 · reads 6,0 · reads 6,0 · reads 5,0 · reads 3")
    throw Error(`Reset failed: ${reset}`);
  if (await page.getByRole("button", {name: "Test binding failure"}).count()) {
    await Promise.all([
      page.waitForEvent("console", {
        predicate: message => message.type() === "error" && message.text().includes("Diagnostic binding failure"),
        timeout: 3000
      }),
      click("Test binding failure")
    ]);
    await page.getByText("Rollback verified · Binding failed · Probe disposed", {exact: true}).waitFor({timeout: 3000});
  }
  return "All dispatch, selector and disposal checks passed";
}
