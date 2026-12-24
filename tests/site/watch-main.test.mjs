import test from "node:test";
import assert from "node:assert/strict";

test("The scheduled job runs the check with the job's own settings", async t => {
  const lines = [];
  t.mock.method(console, "log", line => lines.push(line));
  delete process.env.NTFY_TOPIC;
  await import("../../watch/main.mjs");
  assert.match(lines.join(), /NTFY_TOPIC isn't set/);
});
