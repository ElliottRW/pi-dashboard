import test from "node:test";
import assert from "node:assert/strict";
import { run } from "../../watch/watch.mjs";

const NOW = Date.parse("2026-12-24T15:00:00Z") / 1000;

/** A pretend GitHub, and a pretend ntfy that remembers what it was sent. */
function world({ lastUpdate = NOW - 300, messages = [], broken = "" } = {}) {
  const sent = [];
  const log = [];
  const reply = (body, ok = true) => ({ ok, status: ok ? 200 : 503, json: async () => body, text: async () => body });
  const fetch = async (url, options = {}) => {
    if (broken && url.includes(broken)) return reply("", false);
    if (url === "https://api.github.com/repos/me/pi/commits/data") {
      assert.equal(options.headers.Authorization, "Bearer token");
      return reply({ commit: { committer: { date: new Date(lastUpdate * 1000).toISOString() } } });
    }
    if (url === "https://ntfy.sh/secret-topic/json?poll=1&since=12h") return reply([...messages, ...sent].map(m => JSON.stringify(m)).join("\n"));
    assert.deepEqual([url, options.method], ["https://ntfy.sh", "POST"]);
    sent.push(JSON.parse(options.body));
    return reply("");
  };
  const env = { GITHUB_REPOSITORY: "me/pi", GITHUB_TOKEN: "token", NTFY_TOPIC: "secret-topic" };
  return { sent, log, env, go: (changes = {}) => run({ env: { ...env, ...changes }, fetch, now: () => NOW, log: line => log.push(line) }) };
}

test("A Pi that's reporting sends nothing", async () => {
  const w = world();
  await w.go();
  assert.deepEqual([w.sent, w.log], [[], ["Last update 5 min ago. Nothing to send."]]);
});

test("A quiet Pi is reported once, not on every check", async () => {
  const w = world({ lastUpdate: NOW - 3600 });
  await w.go();
  await w.go();
  assert.equal(w.sent.length, 1);
  assert.equal(w.sent[0].topic, "secret-topic");
  assert.equal(w.sent[0].title, "homepi has gone quiet");
  assert.match(w.sent[0].message, /No update since 14:00\. The Pi, its power or your home internet may be down/);
});

test("It says when the Pi is back, once", async () => {
  const w = world({ messages: [{ title: "homepi has gone quiet" }] });
  await w.go();
  await w.go();
  assert.deepEqual(w.sent.map(m => m.title), ["homepi is back"]);
});

test("Other messages on the topic don't confuse it", async () => {
  const w = world({ lastUpdate: NOW - 3600, messages: [{ title: "homepi has gone quiet" }, { title: "Something else" }, { event: "open" }] });
  await w.go();
  assert.deepEqual(w.sent, []);
});

test("Until a topic is set it does nothing, without failing", async () => {
  const w = world({ lastUpdate: NOW - 3600 });
  await w.go({ NTFY_TOPIC: "" });
  assert.deepEqual([w.sent, w.log], [[], ["NTFY_TOPIC isn't set yet, so there is nowhere to send alerts."]]);
});

test("A failed request is an error that doesn't give the topic away, as the log is public", async () => {
  await assert.rejects(world({ broken: "github" }).go(), { message: "GitHub answered 503" });
  await assert.rejects(world({ broken: "ntfy" }).go(), { message: "ntfy answered 503" });
  assert.doesNotMatch(world().log.join(), /secret-topic/);
});
