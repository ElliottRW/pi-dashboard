// Runs the Pi's setup scripts with stand-ins for ssh, rsync and dotnet that only write down what they were asked.
import test from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { chmodSync, mkdtempSync, readFileSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";

const pi = fileURLToPath(new URL("../../pi/", import.meta.url));

function run(script, input = "") {
  const folder = mkdtempSync(join(tmpdir(), "pi-status-"));
  for (const tool of ["ssh", "rsync", "dotnet"]) {
    writeFileSync(join(folder, tool), `#!/bin/bash\necho "${tool} $*" >> "${folder}/calls"\n[ "${tool}" = ssh ] && cat >> "${folder}/sent"\nexit 0\n`);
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
