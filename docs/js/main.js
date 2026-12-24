// Hands the real browser to the app.
import { start } from "./app.js";

start({
  document,
  source: document.body.dataset.source,
  fetch: (...request) => fetch(...request),
  storage: localStorage,
  now: () => Date.now() / 1000,
  every: (seconds, action) => setInterval(action, seconds * 1000),
});
