import test from "node:test";
import assert from "node:assert/strict";
import { chart, scale, stretches } from "../../docs/js/chart.js";
import { maker } from "../../docs/js/dom.js";
import { fakeDocument } from "./fake-dom.mjs";

const NOW = Date.parse("2026-12-24T15:00:00Z") / 1000;
const points = [[NOW - 1200, 46], [NOW - 600, 50], [NOW, 48]].map(([at, value]) => ({ at, value }));
const draw = (options = {}) => chart(maker(fakeDocument()), { title: "Temperature", unit: " °C", digits: 1, points, from: NOW - 1200, now: NOW, ...options });

test("The scale has round marks that hold every value", () => {
  assert.deepEqual(scale([46, 50, 48]), [46, 48, 50]);
  assert.deepEqual(scale([1.52, 1.64]), [1.5, 1.6, 1.7]);
  assert.deepEqual(scale([5, 5]), [4, 5, 6]);
  assert.deepEqual(scale([0, 0]), [0, 1, 2]);
});

test("The line breaks where the Pi was off", () => {
  const all = [0, 600, 1200, 9000, 9600].map(at => ({ at }));
  assert.deepEqual(stretches(all).map(s => s.length), [3, 2]);
});

test("The heading shows the latest value, and the range underneath", () => {
  const node = draw();
  assert.equal(node.byClass("reading")[0].textContent, "48.0 °C");
  assert.equal(node.byClass("range")[0].textContent, "Low 46.0 · High 50.0");
  assert.equal(node.byTag("path").length, 1);
});

test("Touching the chart shows the nearest reading, and letting go returns to the latest", () => {
  const node = draw();
  const svg = node.byTag("svg")[0];
  svg.fire("pointermove", { clientX: 195 });
  assert.equal(node.byClass("reading")[0].textContent, "14:50  50.0 °C");
  svg.fire("pointerleave");
  assert.equal(node.byClass("reading")[0].textContent, "48.0 °C");
});

test("Arrow keys step through the readings and stop at the ends", () => {
  const node = draw();
  const svg = node.byTag("svg")[0];
  const read = key => { svg.fire("keydown", { key }); return node.byClass("reading")[0].textContent; };
  assert.equal(read("ArrowLeft"), "14:50  50.0 °C");
  assert.equal(read("ArrowLeft"), "14:40  46.0 °C");
  assert.equal(read("ArrowLeft"), "14:40  46.0 °C");
  assert.equal(read("ArrowRight"), "14:50  50.0 °C");
  assert.equal(read("Tab"), "14:50  50.0 °C");
});

test("Units are written the way they usually are", () => {
  assert.equal(draw({ unit: "%" }).byClass("reading")[0].textContent, "48.0%");
});

test("A chart that starts at zero doesn't blow small wobbles up", () => {
  const marks = node => node.byTag("text").slice(0, 3).map(n => n.textContent);
  assert.deepEqual(marks(draw({ fromZero: true })), ["0", "50", "100"]);
  assert.deepEqual(marks(draw()), ["46", "48", "50"]);
});

test("With no readings it says so", () => {
  assert.match(draw({ points: [] }).textContent, /No readings yet/);
});
