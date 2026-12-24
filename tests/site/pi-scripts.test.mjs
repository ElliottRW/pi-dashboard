// Runs the Pi's setup scripts with stand-ins for ssh, rsync, dotnet and gh that only write down what they were asked.
import test from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { chmodSync, mkdtempSync, readFileSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";

const pi = fileURLToPath(new URL("../../pi/", import.meta.url));

function run(script, input = "", { away = false } = {}) {
  const folder = mkdtempSync(join(tmpdir(), "pi-status-"));
  for (const tool of ["ssh", "rsync", "dotnet", "gh"]) {
    writeFileSync(join(folder, tool), `#!/bin/bash\necho "${tool} $*" >> "${folder}/calls"\n[[ "${tool}" = ssh || "${tool}" = gh ]] && cat >> "${folder}/sent"\nexit ${away && tool === "ssh" ? 255 : 0}\n`);
    chmodSync(join(folder, tool), 0o755);
  }
  writeFileSync(join(folder, "calls"), "");
  writeFileSync(join(folder, "sent"), "");
  const { status, stdout, stderr } = spawnSync("/bin/bash", [join(pi, script)], { input, encoding: "utf8", env: { PATH: `${folder}:/usr/bin:/bin`, HOME: folder } });
  return { status, output: stdout + stderr, calls: readFileSync(join(folder, "calls"), "utf8"), sent: readFileSync(join(folder, "sent"), "utf8") };
}

test("Deploying builds for the Pi, sends the app and its timer, but doesn't switch it on", () => {
  const { status, calls } = run("deploy.sh");
  assert.equal(status, 0);
  assert.match(calls, /^dotnet publish src\/PiStatus .*linux-arm64/);
  assert.match(calls, /rsync .*pi-status homepi:pi-status\/bin\//);
  assert.match(calls, /rsync .*pi-status\.service pi\/pi-status\.timer homepi:\.config\/systemd\/user\//);
  assert.match(calls, /daemon-reload/);
  assert.doesNotMatch(calls, /enable/);
});

test("Setting the password sends it out of sight, never on a command line", () => {
  const { status, calls, sent, output } = run("set-password.sh", "four random words here\nfour random words here\n");
  assert.equal(status, 0);
  assert.equal(sent, "four random words here\n");
  assert.doesNotMatch(calls + output, /four random/);
  assert.match(calls, /umask 077/);
});

test("A short or mistyped password isn't sent", () => {
  for (const [input, message] of [["short\nshort\n", /at least 16/], ["four random words here\nfour random words hear\n", /didn't match/]]) {
    const { status, output, calls } = run("set-password.sh", input);
    assert.equal(status, 1);
    assert.match(output, message);
    assert.equal(calls, "");
  }
});

test("Setting the alert topic gives it to GitHub and the Pi without showing it", () => {
  const { status, calls, sent, output } = run("set-topic.sh", "homepi-a1b2c3d4e5\nhomepi-a1b2c3d4e5\n");
  assert.equal(status, 0);
  assert.equal(sent, "homepi-a1b2c3d4e5homepi-a1b2c3d4e5\n");
  assert.match(calls, /gh secret set NTFY_TOPIC --repo ElliottRW\/pi-dashboard/);
  assert.match(calls, /umask 077/);
  assert.doesNotMatch(calls + output, /a1b2c3/);
});

test("Away from home, GitHub still gets the topic and it says to run it again later", () => {
  const { status, output } = run("set-topic.sh", "homepi-a1b2c3d4e5\nhomepi-a1b2c3d4e5\n", { away: true });
  assert.equal(status, 0);
  assert.match(output, /Saved on GitHub/);
  assert.match(output, /run this again at home/);
});

test("A topic that's easy to guess, mistyped or not allowed isn't sent", () => {
  for (const [input, message] of [["homepi\nhomepi\n", /16 to 64/], ["homepi has spaces in\nhomepi has spaces in\n", /16 to 64/], ["homepi-a1b2c3d4e5\nhomepi-a1b2c3d4e6\n", /didn't match/]]) {
    const { status, output, calls } = run("set-topic.sh", input);
    assert.equal(status, 1);
    assert.match(output, message);
    assert.equal(calls, "");
  }
});
