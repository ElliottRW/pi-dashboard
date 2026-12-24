// Turns a snapshot into the page.
import { chart } from "./chart.js";
import { ago, clock, span } from "./format.js";

const DAY_SECONDS = 86400;
// Three missed updates in a row.
const STALE_SECONDS = 30 * 60;
// The Pi 5 starts slowing itself down at about this temperature.
const HOT = 80;
const NEARLY_FULL = 90;

const count = (number, one, many = `${one}s`) => `${number.toLocaleString("en-GB")} ${number === 1 ? one : many}`;
const reading = (value, digits, unit) => (value == null ? "–" : `${value.toLocaleString("en-GB", { minimumFractionDigits: digits, maximumFractionDigits: digits })}${unit}`);

/** Everything about a snapshot that needs a person to look at it, most important first. */
export function concerns({ generatedAt, services, throttling, temperature, system }, now) {
  return [
    now - generatedAt > STALE_SECONDS && `No update for ${span(now - generatedAt)}. The Pi, your home internet or GitHub may be down`,
    ...services.filter(s => s.service.state === "failed").map(s => `${s.service.name} has failed`),
    ...throttling.now,
    temperature >= HOT && `Running hot at ${Math.round(temperature)} °C`,
    system.memoryPercent >= NEARLY_FULL && `Memory is ${Math.round(system.memoryPercent)}% full`,
    system.diskPercent >= NEARLY_FULL && `Storage is ${Math.round(system.diskPercent)}% full`,
  ].filter(Boolean);
}

/** What a service is doing, in a few words. */
function when({ state, since, lastRun, nextRun, restarts }, now) {
  const next = nextRun && clock(nextRun, now);
  const last = lastRun && clock(lastRun, now);
  switch (state) {
    case "running": return `Running ${since ? `for ${span(now - since)}` : "now"}${restarts ? ` · restarted ${restarts === 1 ? "once" : `${restarts} times`}` : ""}`;
    case "waiting": return `${next ? `Next ${next}` : "No next run set"} · ${last ? `last ran ${last}` : "hasn't run since the Pi started"}`;
    case "failed": return `Failed${last ? ` ${last}` : ""}${next ? ` · next ${next}` : ""}`;
    default: return `Not running${last ? ` · last ran ${last}` : ""}`;
  }
}

function logEntry(el, { at, priority, message }, now) {
  const [kind, label] = priority <= 3 ? [" error", "Error: "] : priority === 4 ? [" warning", "Warning: "] : ["", ""];
  return el("li", { class: `entry${kind}` }, el("time", {}, clock(at, now)), el("span", {}, `${label}${message}`));
}

function serviceRow(el, { service, logs }, { now, open }) {
  return el("details", {
    class: "service", open: open.has(service.name),
    ontoggle: event => (event.currentTarget.open ? open.add(service.name) : open.delete(service.name)),
  },
    el("summary", {},
      el("span", { class: `state ${service.state}`, "aria-hidden": "true" }),
      el("span", { class: "name" }, service.name),
      el("span", { class: "when" }, when(service, now))),
    el("p", { class: "note" }, service.description),
    logs.length ? el("ol", { class: "log" }, logs.map(line => logEntry(el, line, now))) : el("p", { class: "note" }, "Nothing logged"));
}

function problemRow(el, { source, isError, count: number, lastAt, message }, now) {
  return el("li", { class: "problem" },
    el("strong", {}, source),
    el("span", { class: "when" }, `${count(number, isError ? "error" : "warning")} · latest ${clock(lastAt, now)}`),
    el("p", { class: "message" }, message));
}

/** The whole page for one snapshot. `open` holds the names of the services whose logs are showing. */
export function dashboard(el, snapshot, { now, days, open, onRange, onLock }) {
  const { temperature, power, system, throttling, services, problems, history, generatedAt } = snapshot;
  const worries = concerns(snapshot, now);
  const earlier = throttling.sinceStart.filter(reason => !throttling.now.includes(reason));
  const tile = (label, value, note) => el("div", { class: "tile" }, el("span", { class: "label" }, label), el("strong", {}, value), el("span", { class: "note" }, note));
  const from = now - days * DAY_SECONDS;
  const graph = (title, name, unit, digits) => chart(el, {
    title, unit, digits, from, now, fromZero: name !== "temperature", points: history.filter(s => s.at >= from && s[name] != null).map(s => ({ at: s.at, value: s[name] })),
  });
  const range = (length, label) => el("button", { type: "button", "aria-pressed": String(days === length), onclick: () => onRange(length) }, label);
  // Sorting is stable, so the rest keep the Pi's own order.
  const failedFirst = [...services].sort((a, b) => (b.service.state === "failed") - (a.service.state === "failed"));

  return [
    el("header", {},
      el("div", {}, el("h1", {}, "homepi"), el("p", { class: "note" }, `Updated ${ago(generatedAt, now)}${system.uptimeSeconds ? ` · up ${span(system.uptimeSeconds)}` : ""}`)),
      el("button", { type: "button", onclick: onLock }, "Lock")),
    el("section", { class: `verdict ${worries.length ? "bad" : "good"}`, role: "status" },
      el("strong", {}, worries.length ? `${count(worries.length, "thing needs", "things need")} attention` : "Everything looks fine"),
      worries.length ? el("ul", {}, worries.map(w => el("li", {}, w))) : null,
      earlier.length ? el("p", { class: "note" }, `Since it started: ${earlier.join(", ").toLowerCase()}`) : null),
    el("section", { class: "tiles" },
      tile("Temperature", reading(temperature, 1, " °C"), `Slows down at ${HOT} °C`),
      tile("Power", reading(power.watts, 1, " W"), `Board only · ${reading(power.supplyVolts, 2, " V")} in`),
      tile("Processor load", reading(system.loadPercent, 0, "%"), "5-minute average"),
      tile("Memory", reading(system.memoryPercent, 0, "%"), "in use"),
      tile("Storage", reading(system.diskPercent, 0, "%"), `${reading(system.diskFreeGb, 0, " GB")} free`),
      tile("Fan", reading(system.fanRpm, 0, " rpm"), "0 means resting")),
    el("section", {},
      el("div", { class: "heading" }, el("h2", {}, "History"), el("div", { class: "ranges" }, range(1, "24 hours"), range(7, "7 days"))),
      el("div", { class: "charts" },
        graph("Temperature", "temperature", " °C", 1), graph("Power", "watts", " W", 2),
        graph("Processor load", "loadPercent", "%", 1), graph("Memory", "memoryPercent", "%", 1))),
    el("section", {}, el("h2", {}, "Services"), failedFirst.map(s => serviceRow(el, s, { now, open }))),
    el("section", {},
      el("h2", {}, "Errors and warnings"),
      el("p", { class: "note" }, problems.length ? "Errors from the past day and warnings from the past hour, by program" : "No errors in the past day or warnings in the past hour"),
      el("ul", { class: "problems" }, problems.map(p => problemRow(el, p, now)))),
    el("footer", { class: "note" }, "Times are UK time. Power leaves out USB devices and the plug's own losses, so the wall figure is higher."),
  ];
}
