#!/usr/bin/env bash
# Run against sample 06 using its http launch profile.
set -euo pipefail
session="render-control-$$"
trap 'playwright-cli -s="$session" close' EXIT
playwright-cli -s="$session" open "${1:-http://localhost:5296}" --browser=chromium
result=$(playwright-cli -s="$session" run-code 'async page => {
  const field = name => page.locator(`[data-qa="${name}"]`);
  const click = name => page.getByRole("button", { name, exact: true }).click();
  const check = async (name, expected) => {
    const actual = await field(name).innerText();
    if (actual !== expected) throw new Error(`${name}: expected ${expected}, got ${actual}`);
  };
  await click("New wrapper, same text");
  await check("reference-filter-renders", "2");
  await check("text-filter-renders", "1");
  await click("Tick once");
  await check("every-change-beat", "1");
  await check("count-only-beat", "0");
  await click("Increment count");
  await check("count-only-count", "1");
  await check("count-only-beat", "1");
  return "render checks passed";
}')
printf '%s\n' "$result"
grep -q '^"render checks passed"$' <<< "$result"
