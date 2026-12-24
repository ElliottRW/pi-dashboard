# Agent log

## 2026-12-24 15:53 - Show how the Pi is doing on a locked web page
- What changed: A C# app reads the Pi's sensors, services, logs and recent errors, locks them with a password and pushes them to a `data` branch every 10 minutes. A page in `docs/` unlocks and shows them. Scripts in `pi/` install it.
- Why: To see how the Pi is doing from anywhere, without a VPN on it or a port open to it.
- Files: `src/PiStatus/`, `docs/`, `pi/`, `tests/`, `README.md`, project files.
- Tests run and results: `dotnet build -warnaserror` clean. 50 C# tests pass, line coverage 100% (`line-rate` 1). 37 JavaScript tests pass, line coverage 100%. No vulnerable packages, dependencies included. Written test-first, but often a few related behaviours at a time. The first runs failed only because the test runner was misconfigured, so those tests were re-proved by breaking the code on purpose, as were 10 places in the page.
- Dev test steps and result: Ran the real service on the Pi, in its sandbox, against a stand-in repository on the Pi. It published and kept one commit after two runs; a missing repository and a missing password each failed with a clear message, and it then recovered. Opened that file in a browser at phone and desktop sizes, light and dark: a wrong password was refused, the right one opened it, and logs, charts, faults (made-up data) and a lost connection all showed properly. Trial files were removed from the Pi.
- Assumptions or open issues: Not yet published, so GitHub Pages, the deploy key and the real push are untested. Power covers the board's supply rails only. The app and its timer are on the Pi, switched off.
