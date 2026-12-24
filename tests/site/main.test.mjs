import test from "node:test";
import assert from "node:assert/strict";
import { fakeDocument } from "./fake-dom.mjs";
import { lock } from "./locker.mjs";
import { sample } from "./sample.mjs";

test("The page starts with the real browser's address, storage, clock and timer", async t => {
  const document = Object.assign(fakeDocument(), { body: { dataset: { source: "https://example.test/status.json" } } });
  const fresh = sample({ generatedAt: Date.now() / 1000 - 300 });
  const box = await lock("four random words here", fresh);
  const seen = { urls: [], timers: [] };
  const stand = (name, value) => Object.defineProperty(globalThis, name, { value, configurable: true, writable: true });
  stand("document", document);
  stand("localStorage", { getItem: () => null, setItem() {}, removeItem() {} });
  stand("fetch", async url => { seen.urls.push(url); return { ok: true, json: async () => box }; });
  stand("setInterval", (action, milliseconds) => seen.timers.push(milliseconds));

  await import("../../docs/js/main.js");
  await t.waitFor(() => assert.match(document.root.textContent, /Password/));
  document.root.byTag("input")[0].value = "four random words here";
  await document.root.byTag("form")[0].fire("submit");

  assert.match(document.root.textContent, /Updated 5 min ago/);
  assert.deepEqual(seen, { urls: ["https://example.test/status.json"], timers: [120_000] });
});
