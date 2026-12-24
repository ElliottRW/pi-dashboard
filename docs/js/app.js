// Fetches the locked snapshot, asks for the password when it has to, and keeps the page fresh.
import { maker } from "./dom.js";
import { forget, keyFrom, recall, remember, unlock } from "./lock.js";
import { dashboard } from "./view.js";

const REFRESH_SECONDS = 120;

/** Runs the page. Everything it needs from the browser is passed in, so tests can stand in for it. */
export async function start({ document, source, fetch, storage, now, every }) {
  const root = document.getElementById("app");
  const el = maker(document);
  const open = new Set();
  let [key, box, snapshot, days, asking] = [await recall(storage), null, null, 1, false];

  const show = (...nodes) => {
    asking = false;
    root.replaceChildren(...nodes);
  };
  const warning = text => el("p", { class: "warning", role: "alert" }, text);

  function draw(problem) {
    const nodes = dashboard(el, snapshot, {
      now: now(), days, open,
      onRange: length => { days = length; draw(); },
      onLock: lockUp,
    });
    show(...(problem ? [warning(problem)] : []), ...nodes);
  }

  function ask(problem) {
    const password = el("input", { type: "password", id: "password", autocomplete: "current-password", required: true });
    const keep = el("input", { type: "checkbox", id: "keep" });
    const submit = async event => {
      event.preventDefault();
      try {
        key = await keyFrom(password.value, box);
        snapshot = await unlock(key, box);
      } catch {
        key = null;
        return ask("That password didn't open it. Try again.");
      }
      if (keep.checked) await remember(storage, key);
      draw();
    };
    show(el("form", { class: "card", onsubmit: submit },
      el("h1", {}, "homepi"),
      problem ? warning(problem) : null,
      el("label", { for: "password" }, "Password"), password,
      el("label", { class: "keep", for: "keep" }, keep, "Remember on this device"),
      el("button", {}, "Open")));
    asking = true;
  }

  function lockUp() {
    forget(storage);
    [key, snapshot] = [null, null];
    ask();
  }

  async function refresh() {
    try {
      const reply = await fetch(source, { cache: "no-store" });
      if (!reply.ok) throw new Error(`status ${reply.status}`);
      box = await reply.json();
    } catch {
      if (snapshot) return draw("Couldn't check for an update. This is the last reading.");
      return show(warning("Couldn't get the Pi's status. Trying again shortly."));
    }
    // Drawing the form again would wipe a half-typed password.
    if (!key) return asking || ask();
    try {
      snapshot = await unlock(key, box);
    } catch {
      return lockUp();
    }
    draw();
  }

  every(REFRESH_SECONDS, refresh);
  document.addEventListener("visibilitychange", () => (document.visibilityState === "visible" ? refresh() : null));
  await refresh();
}
