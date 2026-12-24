// A healthy pretend Pi for the page's tests.
export const NOW = Date.parse("2026-12-24T15:00:00Z") / 1000;

export const service = (changes = {}, logs = []) => ({
  service: { name: "energy", description: "Energy dashboard", isUser: true, state: "running", since: NOW - 7200, lastRun: null, nextRun: null, restarts: 0, ...changes }, logs,
});

export const sample = (changes = {}) => ({
  generatedAt: NOW - 300,
  temperature: 47.2,
  power: { watts: 1.64, supplyVolts: 5.11 },
  throttling: { now: [], sinceStart: [] },
  system: { uptimeSeconds: 11007, loadPercent: 0.2, memoryPercent: 12.3, fanRpm: 1824, diskPercent: 12.4, diskFreeGb: 52.1 },
  concerns: [],
  services: [service()],
  problems: [],
  history: [
    { at: NOW - 3 * 86400, temperature: 44, watts: 1.5, loadPercent: 1, memoryPercent: 11 },
    { at: NOW - 300, temperature: 47.2, watts: null, loadPercent: 0.2, memoryPercent: 12.3 },
  ],
  ...changes,
});
