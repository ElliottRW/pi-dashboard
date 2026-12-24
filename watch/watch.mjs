// Runs on GitHub, away from the Pi, because a Pi with no power can't say so itself.
import { ago, clock } from "../docs/js/format.js";

// Three missed updates in a row, the same as the web page's own warning.
const QUIET_SECONDS = 30 * 60;
const QUIET = "homepi has gone quiet";
const BACK = "homepi is back";

/** Checks once, and sends a message only if the Pi has gone quiet or come back since the last one. */
export async function run({ env, fetch, now, log }) {
  const { GITHUB_REPOSITORY: repository, GITHUB_TOKEN: token, NTFY_TOPIC: topic, NTFY_SERVER: server = "https://ntfy.sh" } = env;
  if (!topic) return log("NTFY_TOPIC isn't set yet, so there is nowhere to send alerts.");

  const ask = async (name, url, options) => {
    const reply = await fetch(url, options);
    // The address holds the topic, which is as good as a password, and this log is public.
    if (!reply.ok) throw new Error(`${name} answered ${reply.status}`);
    return reply;
  };
  const latest = await (await ask("GitHub", `https://api.github.com/repos/${repository}/commits/data`, { headers: { Authorization: `Bearer ${token}` } })).json();
  const updated = Date.parse(latest.commit.committer.date) / 1000;
  const isQuiet = now() - updated > QUIET_SECONDS;

  // ntfy keeps messages for 12 hours, so it remembers what was said last. A longer silence is reported again.
  const history = await (await ask("ntfy", `${server}/${topic}/json?poll=1&since=12h`)).text();
  const said = history.split("\n").filter(Boolean).map(line => JSON.parse(line).title).filter(title => title === QUIET || title === BACK);
  const wasQuiet = said.at(-1) === QUIET;

  const summary = `Last update ${ago(updated, now())}.`;
  if (isQuiet === wasQuiet) return log(`${summary} Nothing to send.`);
  const [title, message, tag] = isQuiet
    ? [QUIET, `No update since ${clock(updated, now())}. The Pi, its power or your home internet may be down.`, "warning"]
    : [BACK, "It's sending updates again.", "white_check_mark"];
  await ask("ntfy", server, { method: "POST", body: JSON.stringify({ topic, title, message, tags: [tag], priority: isQuiet ? 4 : 3 }) });
  log(`${summary} Sent "${title}".`);
}
