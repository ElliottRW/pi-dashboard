// Just enough of a web page to test ours without a browser or any packages.
class FakeNode {
  constructor(tag) { this.tag = tag; this.attributes = {}; this.children = []; this.listeners = {}; }
  setAttribute(name, value) { this.attributes[name] = String(value); }
  append(...items) { this.children.push(...items); }
  replaceChildren(...items) { this.children = items; }
  addEventListener(type, listener) { this.listeners[type] = listener; }
  getBoundingClientRect() { return { left: 0, width: 360 }; }
  /** What a reader would see. */
  get textContent() { return this.children.map(c => (typeof c === "string" ? c : c.textContent)).join(""); }
  set textContent(text) { this.children = [text]; }
  fire(type, event = {}) { return this.listeners[type]({ preventDefault() {}, currentTarget: this, ...event }); }
  all(test) { return this.children.filter(c => c instanceof FakeNode).flatMap(c => [...(test(c) ? [c] : []), ...c.all(test)]); }
  byTag(tag) { return this.all(n => n.tag === tag); }
  byClass(name) { return this.all(n => (n.attributes.class ?? "").split(" ").includes(name)); }
}

export function fakeDocument() {
  const root = new FakeNode("main");
  return {
    root, listeners: {}, visibilityState: "visible",
    getElementById: () => root,
    createElement: tag => new FakeNode(tag),
    createElementNS: (_, tag) => new FakeNode(tag),
    addEventListener(type, listener) { this.listeners[type] = listener; },
  };
}
