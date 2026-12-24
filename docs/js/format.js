// Turning seconds into words.

// The logs' own text is in UK time, so everything else is too, even when the phone is abroad.
const uk = options => new Intl.DateTimeFormat("en-GB", { timeZone: "Europe/London", ...options });
const TIME = uk({ hour: "2-digit", minute: "2-digit" });
const DAY = uk({ weekday: "short", day: "numeric", month: "short" });
const DAY_SECONDS = 86400;

const plural = (count, unit) => `${count} ${unit}${count === 1 ? "" : "s"}`;

/** A length of time in its largest sensible unit: "5 min", "3 h", "2 days". */
export function span(seconds) {
  if (seconds < 3600) return `${Math.max(1, Math.round(seconds / 60))} min`;
  if (seconds < DAY_SECONDS) return `${Math.floor(seconds / 3600)} h`;
  return plural(Math.floor(seconds / DAY_SECONDS), "day");
}

/** How long ago something was. */
export const ago = (at, now) => (now - at < 60 ? "just now" : `${span(now - at)} ago`);

/** A time of day, with the day in front unless it's today. */
export function clock(at, now) {
  const day = seconds => DAY.format(seconds * 1000).replace(",", "");
  const names = { [day(now - DAY_SECONDS)]: "yesterday ", [day(now)]: "", [day(now + DAY_SECONDS)]: "tomorrow " };
  return `${names[day(at)] ?? `${day(at)} `}${TIME.format(at * 1000)}`;
}
