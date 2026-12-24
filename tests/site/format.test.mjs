import test from "node:test";
import assert from "node:assert/strict";
import { ago, clock, span } from "../../docs/js/format.js";

const at = text => Date.parse(text) / 1000;

test("Spans use the largest sensible unit", () => {
  assert.deepEqual([30, 60, 3599, 3600, 7200, 86400, 200000].map(span), ["1 min", "1 min", "60 min", "1 h", "2 h", "1 day", "2 days"]);
});

test("Very recent times are 'just now'", () => {
  assert.equal(ago(100, 159), "just now");
  assert.equal(ago(100, 400), "5 min ago");
});

test("Clock times name the day unless it's today, in UK time wherever the phone is", () => {
  const now = at("2026-12-24T15:00:00Z");
  assert.equal(clock(at("2026-12-24T06:55:00Z"), now), "06:55");
  assert.equal(clock(at("2026-12-25T06:55:00Z"), now), "tomorrow 06:55");
  assert.equal(clock(at("2026-12-23T06:55:00Z"), now), "yesterday 06:55");
  assert.equal(clock(at("2026-12-28T00:50:00Z"), now), "Mon 28 Dec 00:50");
  assert.equal(clock(at("2026-07-01T06:00:00Z"), at("2026-07-01T09:00:00Z")), "07:00");
});
