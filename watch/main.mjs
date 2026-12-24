// Hands the real GitHub job to the check.
import { run } from "./watch.mjs";

await run({ env: process.env, fetch, now: () => Date.now() / 1000, log: line => console.log(line) });
