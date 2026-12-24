// A small line chart. The heading doubles as the readout, so a finger never covers it.
import { clock } from "./format.js";

const [WIDTH, HEIGHT] = [360, 130];
const [LEFT, RIGHT, TOP, BOTTOM] = [36, 8, 8, 18];
// Readings come every 10 minutes; a longer silence means the Pi was off.
const LONGEST_GAP = 25 * 60;

/** Three round numbers that hold every value. */
export function scale(values) {
  const [low, high] = [Math.min(...values), Math.max(...values)];
  const rough = (high - low) / 2 || 1;
  const size = 10 ** Math.floor(Math.log10(rough));
  for (const step of [1, 2, 5, 10, 20, 50].map(n => n * size)) {
    const start = Math.max(0, Math.floor((low === high ? low - step : low) / step + 1e-9));
    if ((start + 2) * step >= high - 1e-9) return [0, 1, 2].map(n => Number(((start + n) * step).toPrecision(6)));
  }
}

/** Splits readings wherever the Pi was silent, so the line doesn't claim to know what happened. */
export function stretches(points) {
  const parts = [];
  points.forEach((point, i) => {
    if (i === 0 || point.at - points[i - 1].at > LONGEST_GAP) parts.push([]);
    parts.at(-1).push(point);
  });
  return parts;
}

/** Draws one measurement over time. `fromZero` keeps small changes looking small. */
export function chart(el, { title, unit, digits, points, from, now, fromZero = false }) {
  if (points.length === 0) return el("figure", { class: "card" }, el("figcaption", {}, title), el("p", { class: "range" }, "No readings yet"));

  const values = points.map(p => p.value);
  const marks = scale(fromZero ? [0, ...values] : values);
  const x = at => LEFT + ((at - from) / (now - from)) * (WIDTH - LEFT - RIGHT);
  const y = value => TOP + (1 - (value - marks[0]) / (marks[2] - marks[0])) * (HEIGHT - TOP - BOTTOM);
  const show = value => value.toFixed(digits);
  const latest = points.length - 1;
  let chosen = latest;

  const reading = el("strong", { class: "reading" });
  const crosshair = el("line", { class: "crosshair", y1: TOP, y2: HEIGHT - BOTTOM });
  const dot = el("circle", { class: "dot", r: 4 });
  const choose = index => {
    chosen = index;
    const point = points[index];
    reading.textContent = `${index === latest ? "" : `${clock(point.at, now)}  `}${show(point.value)}${unit}`;
    crosshair.setAttribute("x1", x(point.at));
    crosshair.setAttribute("x2", x(point.at));
    crosshair.setAttribute("opacity", index === latest ? 0 : 1);
    dot.setAttribute("cx", x(point.at));
    dot.setAttribute("cy", y(point.value));
  };
  const nearest = event => {
    const box = event.currentTarget.getBoundingClientRect();
    const position = ((event.clientX - box.left) / box.width) * WIDTH;
    const distances = points.map(p => Math.abs(x(p.at) - position));
    choose(distances.indexOf(Math.min(...distances)));
  };
  const step = event => {
    const move = { ArrowLeft: -1, ArrowRight: 1 }[event.key];
    if (move) choose(Math.min(latest, Math.max(0, chosen + move)));
  };
  choose(latest);

  const line = stretches(points).map(part => part.map((p, i) => `${i ? "L" : "M"}${x(p.at).toFixed(1)} ${y(p.value).toFixed(1)}`).join("") + (part.length === 1 ? "h0.1" : "")).join("");
  return el("figure", { class: "card" },
    el("figcaption", {}, title, reading),
    el("svg", {
      viewBox: `0 0 ${WIDTH} ${HEIGHT}`, tabindex: 0, role: "img", "aria-label": `${title} chart. Use the left and right arrow keys to read it.`,
      onpointermove: nearest, onpointerdown: nearest, onpointerleave: () => choose(latest), onkeydown: step,
    },
      marks.map(mark => [
        el("line", { class: "grid", x1: LEFT, x2: WIDTH - RIGHT, y1: y(mark), y2: y(mark) }),
        el("text", { x: LEFT - 6, y: y(mark) + 3.5, "text-anchor": "end" }, String(mark)),
      ]).flat(),
      el("text", { x: LEFT, y: HEIGHT - 4 }, clock(from, now)),
      el("text", { x: WIDTH - RIGHT, y: HEIGHT - 4, "text-anchor": "end" }, "now"),
      el("path", { class: "line", d: line }),
      crosshair, dot),
    el("p", { class: "range" }, `Low ${show(Math.min(...values))} · High ${show(Math.max(...values))}`));
}
