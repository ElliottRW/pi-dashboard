import test from "node:test";
import assert from "node:assert/strict";
import { start } from "../../docs/js/app.js";
import { fakeDocument } from "./fake-dom.mjs";
import { lock } from "./locker.mjs";
import { NOW, sample } from "./sample.mjs";

const PASSWORD = "four random words here";

/** Opens the page with a pretend network, clock and storage. */
async function open({ storage = new Map(), box } = {}) {
  const page = {
    document: fakeDocument(), storage, box: box ?? await lock(PASSWORD, sample()), online: true, time: NOW,
    async fetch(url, options) {
      assert.deepEqual([url, options], ["https://example.test/status.json", { cache: "no-store" }]);
      if (!this.online) throw new TypeError("offline");
      return { ok: this.box !== null, status: 404, json: async () => this.box };
    },
    text() { return this.document.root.textContent; },
    async enter(password, keep = false) {
      const inputs = this.document.root.byTag("input");
      inputs[0].value = password;
      inputs[1].checked = keep;
      await this.document.root.byTag("form")[0].fire("submit");
    },
  };
  await start({
    document: page.document, source: "https://example.test/status.json", fetch: (...a) => page.fetch(...a), now: () => page.time,
    storage: { getItem: k => storage.get(k) ?? null, setItem: (k, v) => storage.set(k, v), removeItem: k => storage.delete(k) },
    every: (seconds, action) => { page.seconds = seconds; page.tick = action; },
  });
  return page;
}

test("Nothing about the Pi shows until the password is right", async () => {
  const page = await open();
  assert.doesNotMatch(page.text(), /energy|47/);
  await page.enter("wrong");
  assert.match(page.text(), /That password didn't open it/);
  await page.enter(PASSWORD);
  assert.match(page.text(), /47\.2 °C/);
  assert.equal(page.storage.size, 0);
});

test("A remembered device goes straight in", async () => {
  const { storage, box } = await (async () => { const page = await open(); await page.enter(PASSWORD, true); return page; })();
  assert.match((await open({ storage, box })).text(), /47\.2 °C/);
});

test("A remembered key that no longer fits is dropped, as after a password change", async () => {
  const page = await open();
  await page.enter(PASSWORD, true);
  page.box = await lock("a brand new password", sample());
  await page.tick();
  assert.match(page.text(), /Password/);
  assert.doesNotMatch(page.text(), /47/);
  assert.equal(page.storage.size, 0);
});

test("An update doesn't wipe a half-typed password", async () => {
  const page = await open();
  const input = page.document.root.byTag("input")[0];
  await page.tick();
  assert.equal(page.document.root.byTag("input")[0], input);
});

test("It keeps itself up to date, and again when you come back to it", async () => {
  const page = await open();
  await page.enter(PASSWORD);
  page.time = NOW + 60;
  await page.tick();
  assert.match(page.text(), /Updated 6 min ago/);
  page.time = NOW + 120;
  await page.document.listeners.visibilitychange();
  assert.match(page.text(), /Updated 7 min ago/);
  page.document.visibilityState = "hidden";
  page.time = NOW + 180;
  await page.document.listeners.visibilitychange();
  assert.match(page.text(), /Updated 7 min ago/);
});

test("Losing the connection keeps the last reading and says so", async () => {
  const page = await open();
  await page.enter(PASSWORD);
  page.online = false;
  await page.tick();
  assert.match(page.text(), /Couldn't check for an update/);
  assert.match(page.text(), /47\.2 °C/);
});

test("With nothing published yet it explains instead of asking for a password", async () => {
  const page = await open();
  page.box = null;
  await page.tick();
  assert.match(page.text(), /Couldn't get the Pi's status/);
});

test("The range buttons redraw the charts", async () => {
  const page = await open();
  await page.enter(PASSWORD);
  page.document.root.byTag("button").find(b => b.textContent === "7 days").fire("click");
  assert.match(page.text(), /Low 44\.0/);
});

test("Lock hides everything and asks for the password again", async () => {
  const page = await open();
  await page.enter(PASSWORD, true);
  assert.equal(page.storage.size, 1);
  page.document.root.byTag("button").find(b => b.textContent === "Lock").fire("click");
  assert.equal(page.storage.size, 0);
  assert.doesNotMatch(page.text(), /47/);
  assert.match(page.text(), /Password/);
});
