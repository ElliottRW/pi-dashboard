# Agent log

## 2026-12-24 15:53 - Show how the Pi is doing on a locked web page
- What changed: A C# app reads the Pi's sensors, services, logs and recent errors, locks them with a password and pushes them to a `data` branch every 10 minutes. A page in `docs/` unlocks and shows them. Scripts in `pi/` install it.
- Why: To see how the Pi is doing from anywhere, without a VPN on it or a port open to it.
- Files: `src/PiStatus/`, `docs/`, `pi/`, `tests/`, `README.md`, project files.
- Tests run and results: `dotnet build -warnaserror` clean. 50 C# tests pass, line coverage 100% (`line-rate` 1). 37 JavaScript tests pass, line coverage 100%. No vulnerable packages, dependencies included. Written test-first, but often a few related behaviours at a time. The first runs failed only because the test runner was misconfigured, so those tests were re-proved by breaking the code on purpose, as were 10 places in the page.
- Dev test steps and result: Ran the real service on the Pi, in its sandbox, against a stand-in repository on the Pi. It published and kept one commit after two runs; a missing repository and a missing password each failed with a clear message, and it then recovered. Opened that file in a browser at phone and desktop sizes, light and dark: a wrong password was refused, the right one opened it, and logs, charts, faults (made-up data) and a lost connection all showed properly. Trial files were removed from the Pi.
- Assumptions or open issues: Not yet published, so GitHub Pages, the deploy key and the real push are untested. Power covers the board's supply rails only. The app and its timer are on the Pi, switched off.

## 2026-12-24 16:03 - Record going live
- What changed: This log only. The repository is public, GitHub Pages serves `docs/`, the Pi has a key for this repository only, and `pi-status.timer` is on.
- Why: The first entry left the live parts untested.
- Files: `AGENT_LOG.md`
- Tests run and results: `dotnet build -warnaserror` clean. 50 C# and 37 JavaScript tests pass, line coverage 100% for both.
- Dev test steps and result: The Pi's first real upload worked. The 16:03 run started by itself and replaced it in 3 seconds, using 1.4 seconds of processor time. Every page file loads from GitHub, and the published file holds nothing readable. Elliott opened the page on a phone with the real password and it worked.
- Assumptions or open issues: The warning for a Pi that has stopped reporting is tested with made-up times only, not by switching the Pi off.

## 2026-12-24 17:40 - Send a message when the Pi goes quiet
- What changed: A scheduled GitHub job checks the time of the Pi's last update and messages an ntfy topic when it has been quiet for 30 minutes, and when it's back. `pi/set-topic.sh` saves the topic.
- Why: The page only helps when it's open, and a Pi with no power can't report itself.
- Files: `watch/`, `.github/workflows/watch.yml`, `pi/set-topic.sh`, `tests/site/`, `README.md`
- Tests run and results: `dotnet build -warnaserror` clean. 50 C# and 47 JavaScript tests pass, line coverage 100% for both. Four deliberate breaks were all caught.
- Dev test steps and result: Ran the real check against the real GitHub repository and a stand-in ntfy on the Mac. With the Pi reporting it sent nothing; pretending it was an hour later it sent one message, and none when repeated; back at the real time it said the Pi was back. A wrong repository, ntfy being down and no topic were each handled without showing the topic.
- Assumptions or open issues: No message has been sent through the real ntfy yet. GitHub's schedule can be hours late, so a more punctual alert that runs from the Pi is planned to replace this.

## 2026-12-24 17:44 - Send alerts from the Pi itself
- What changed: Each run now messages the phone about problems that last two runs, and when they're over. It also keeps putting off a "gone quiet" message held by ntfy, which arrives if the Pi stops. The Pi now decides what needs attention and the page shows that, so the rules live in one place.
- Why: Failures should reach the phone without opening the page, and GitHub's schedule is too unreliable to be the only offline alert.
- Files: `src/PiStatus/` (new: `Alerts`, `Concern`, `Concerns`, `INotifier`, `NtfyNotifier`), `docs/js/view.js`, `tests/`, `README.md`
- Tests run and results: `dotnet build -warnaserror` clean. 70 C# and 47 JavaScript tests pass, line coverage 100% for both. Three deliberate breaks were all caught. No packages added.
- Dev test steps and result: Ran the real app on the Mac with stand-ins for the Pi's tools, ntfy and GitHub, because the Pi was out of reach. A failing service was reported once on its second run, then reported as fixed. After a pretend two-hour silence it said it was back. With ntfy down the page was still published, the run failed with "Connection refused", and the alert went out on the next run. With no topic it sent nothing.
- Assumptions or open issues: On the `pi-alerts` branch, not merged. Not yet run on the Pi or against the real ntfy. When home: `pi/set-topic.sh`, `pi/deploy.sh`, check a run, then merge and push. The app must be updated before the page, which needs the new `concerns` list.

## 2026-12-26 15:38 - Record the Pi's alerts going live
- What changed: This log only. The alerts version is on the Pi with its topic, and `pi-alerts` is merged into `main`.
- Why: The last entry left the alerts untested on the Pi and against the real ntfy.
- Files: `AGENT_LOG.md`
- Tests run and results: `dotnet build -warnaserror` clean. 70 C# and 47 JavaScript tests pass, line coverage 100% for both.
- Dev test steps and result: On the Pi, a run with no topic published as before. With the topic, a run through the real service left one "gone quiet" message waiting at ntfy for an hour later. With the saved time moved back 40 minutes, the next run put that message off and there was still only one. The new page code drew the Pi's real data correctly: with nothing wrong, an hour after the last update, and with a made-up problem.
- Assumptions or open issues: Not yet seen for real: a failed service being reported from the Pi, and the "gone quiet" message arriving, which needs the Pi switched off for an hour.
