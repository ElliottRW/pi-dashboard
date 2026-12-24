import test from "node:test";
import assert from "node:assert/strict";
import { concerns, dashboard } from "../../docs/js/view.js";
import { maker } from "../../docs/js/dom.js";
import { fakeDocument } from "./fake-dom.mjs";
import { NOW, sample, service } from "./sample.mjs";

function show(snapshot, options = {}) {
  const document = fakeDocument();
  document.root.append(...dashboard(maker(document), snapshot, { now: NOW, days: 1, open: new Set(), onRange() {}, onLock() {}, ...options }));
  return document.root;
}

test("A healthy Pi raises no concerns", () => {
  assert.deepEqual(concerns(sample(), NOW), []);
  assert.match(show(sample()).byClass("verdict")[0].textContent, /Everything looks fine/);
});

test("Everything worth knowing about is raised, in plain words", () => {
  const worst = sample({
    generatedAt: NOW - 3600,
    temperature: 81,
    throttling: { now: ["Low voltage"], sinceStart: ["Low voltage"] },
    system: { ...sample().system, memoryPercent: 93, diskPercent: 95 },
    services: [service({ name: "booker-run", state: "failed" })],
  });
  assert.deepEqual(concerns(worst, NOW), [
    "No update for 1 h. The Pi, your home internet or GitHub may be down",
    "booker-run has failed",
    "Low voltage",
    "Running hot at 81 °C",
    "Memory is 93% full",
    "Storage is 95% full",
  ]);
  assert.match(show(worst).byClass("verdict")[0].textContent, /6 things need attention/);
  assert.match(show(sample({ temperature: 80 })).byClass("verdict")[0].textContent, /1 thing needs attention/);
});

test("The tiles show each reading, and a dash for any that's missing", () => {
  const tiles = node => Object.fromEntries(node.byClass("tile").map(t => [t.children[0].textContent, t.children[1].textContent]));
  assert.deepEqual(tiles(show(sample())), {
    Temperature: "47.2 °C", Power: "1.6 W", "Processor load": "0%", Memory: "12%", Storage: "12%", Fan: "1,824 rpm",
  });
  const blank = sample({
    temperature: null, power: { watts: null, supplyVolts: null },
    system: { uptimeSeconds: null, loadPercent: null, memoryPercent: null, fanRpm: null, diskPercent: 12, diskFreeGb: 52 },
  });
  assert.deepEqual(Object.values(tiles(show(blank))), ["–", "–", "–", "–", "12%", "–"]);
});

test("Each service says what it's doing", () => {
  const line = changes => show(sample({ services: [service(changes)] })).byClass("when")[0].textContent;
  assert.equal(line({}), "Running for 2 h");
  assert.equal(line({ restarts: 3 }), "Running for 2 h · restarted 3 times");
  assert.equal(line({ restarts: 1 }), "Running for 2 h · restarted once");
  assert.equal(line({ since: null }), "Running now");
  assert.equal(line({ state: "waiting", nextRun: NOW + 57300, lastRun: NOW - 1800 }), "Next tomorrow 06:55 · last ran 14:30");
  assert.equal(line({ state: "waiting", nextRun: null }), "No next run set · hasn't run since the Pi started");
  assert.equal(line({ state: "failed", lastRun: NOW - 1800, nextRun: NOW + 1800 }), "Failed 14:30 · next 15:30");
  assert.equal(line({ state: "failed", lastRun: null }), "Failed");
  assert.equal(line({ state: "stopped", lastRun: NOW - 1800 }), "Not running · last ran 14:30");
});

test("Failed services come first and their problems stand out in the log", () => {
  const node = show(sample({
    services: [
      service({ name: "fine" }),
      service({ name: "broken", state: "failed" }, [{ at: NOW - 60, priority: 6, message: "Trying" }, { at: NOW, priority: 3, message: "<b>Broke</b>" }, { at: NOW, priority: 4, message: "Careful" }]),
    ],
  }));
  assert.deepEqual(node.byClass("name").map(n => n.textContent), ["broken", "fine"]);
  assert.deepEqual(node.byClass("log")[0].children.map(l => [l.attributes.class, l.textContent]), [
    ["entry", "14:59Trying"], ["entry error", "15:00Error: <b>Broke</b>"], ["entry warning", "15:00Warning: Careful"],
  ]);
  assert.match(node.byTag("details")[1].textContent, /Nothing logged/);
});

test("Open logs stay open when the page updates", () => {
  const open = new Set(["energy"]);
  const details = show(sample(), { open }).byTag("details")[0];
  assert.equal(details.attributes.open, "");
  details.fire("toggle", { currentTarget: { open: false } });
  assert.deepEqual([...open], []);
  details.fire("toggle", { currentTarget: { open: true } });
  assert.deepEqual([...open], ["energy"]);
});

test("Problems are listed with how often they happened", () => {
  const problems = [
    { source: "kernel", isError: true, count: 1, lastAt: NOW - 3600, message: "Disk trouble" },
    { source: "avahi", isError: false, count: 1742, lastAt: NOW, message: "Dropped" },
  ];
  assert.deepEqual(show(sample({ problems })).byClass("problem").map(n => n.textContent), [
    "kernel1 error · latest 14:00Disk trouble", "avahi1,742 warnings · latest 15:00Dropped",
  ]);
  assert.match(show(sample()).textContent, /No errors in the past day or warnings in the past hour/);
});

test("The charts cover the chosen range and skip missing readings", () => {
  const ranges = days => show(sample(), { days }).byClass("range").map(n => n.textContent);
  assert.deepEqual(ranges(1), ["Low 47.2 · High 47.2", "No readings yet", "Low 0.2 · High 0.2", "Low 12.3 · High 12.3"]);
  assert.deepEqual(ranges(7), ["Low 44.0 · High 47.2", "Low 1.50 · High 1.50", "Low 0.2 · High 1.0", "Low 11.0 · High 12.3"]);
});

test("The buttons change the range and lock the page", () => {
  const calls = [];
  const buttons = show(sample(), { onRange: days => calls.push(days), onLock: () => calls.push("lock") }).byTag("button");
  assert.deepEqual(buttons.map(b => [b.textContent, b.attributes["aria-pressed"]]), [["Lock", undefined], ["24 hours", "true"], ["7 days", "false"]]);
  for (const button of buttons) button.fire("click");
  assert.deepEqual(calls, ["lock", 1, 7]);
});

test("Past throttling is mentioned without raising an alarm", () => {
  const cooled = sample({ throttling: { now: [], sinceStart: ["Running hot"] } });
  assert.deepEqual(concerns(cooled, NOW), []);
  assert.match(show(cooled).textContent, /Since it started: running hot/);
  const both = sample({ throttling: { now: ["Low voltage"], sinceStart: ["Low voltage"] } });
  assert.doesNotMatch(show(both).textContent, /Since it started/);
});

test("Only temperature is drawn close up; the rest start at zero", () => {
  const lowest = show(sample()).byTag("svg").map(svg => svg.byTag("text")[0].textContent);
  assert.deepEqual(lowest, ["46", "0", "0"]);
});
