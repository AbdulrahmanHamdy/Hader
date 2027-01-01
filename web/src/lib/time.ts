export const DEFAULT_COMPANY_TIMEZONE = 'Africa/Cairo';

/**
 * Parses an API ISO-8601 timestamp strictly as UTC, even if an upstream
 * payload omits a trailing `Z` or explicit offset.
 */
export function parseUtcDate(raw: string): Date {
  const trimmed = raw.trim();
  const hasZone = /(?:Z|[+-]\d{2}:?\d{2})$/i.test(trimmed);
  return new Date(hasZone ? trimmed : `${trimmed}Z`);
}

function getZoneParts(date: Date, timeZone: string): Record<string, string> {
  const fmt = new Intl.DateTimeFormat('en-CA', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false,
  });
  const map: Record<string, string> = {};
  for (const part of fmt.formatToParts(date)) {
    if (part.type !== 'literal') {
      map[part.type] = part.value === '24' ? '00' : part.value;
    }
  }
  return map;
}

export function formatCompanyTime(utcIso?: string | null, timeZone = DEFAULT_COMPANY_TIMEZONE): string {
  if (!utcIso) return '—';
  const d = parseUtcDate(utcIso);
  if (Number.isNaN(d.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat([], {
      timeZone: timeZone || DEFAULT_COMPANY_TIMEZONE,
      hour: '2-digit',
      minute: '2-digit',
      hour12: false,
    }).format(d);
  } catch {
    return d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }
}

export function formatCompanyDateTime(utcIso?: string | null, timeZone = DEFAULT_COMPANY_TIMEZONE): string {
  if (!utcIso) return '—';
  const d = parseUtcDate(utcIso);
  if (Number.isNaN(d.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat([], {
      timeZone: timeZone || DEFAULT_COMPANY_TIMEZONE,
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      hour12: false,
    }).format(d);
  } catch {
    return d.toLocaleString();
  }
}

export function toCompanyDateTimeInput(utcIso?: string | null, timeZone = DEFAULT_COMPANY_TIMEZONE): string {
  if (!utcIso) return '';
  const d = parseUtcDate(utcIso);
  if (Number.isNaN(d.getTime())) return '';
  const p = getZoneParts(d, timeZone || DEFAULT_COMPANY_TIMEZONE);
  return `${p.year}-${p.month}-${p.day}T${p.hour}:${p.minute}`;
}

/**
 * Converts a `YYYY-MM-DDTHH:mm` wall-clock string in `timeZone` (`Africa/Cairo`)
 * to an exact UTC ISO string using iterative IANA offset resolution (DST-safe).
 */
export function companyInputToUtcIso(localInput: string, timeZone = DEFAULT_COMPANY_TIMEZONE): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})$/.exec(localInput.trim());
  if (!m) {
    return new Date(localInput).toISOString();
  }
  const [, y, mo, da, h, mi] = m;
  const targetMs = Date.UTC(Number(y), Number(mo) - 1, Number(da), Number(h), Number(mi), 0);
  const tz = timeZone || DEFAULT_COMPANY_TIMEZONE;

  let guess = targetMs;
  for (let i = 0; i < 3; i++) {
    const p = getZoneParts(new Date(guess), tz);
    const renderedMs = Date.UTC(
      Number(p.year),
      Number(p.month) - 1,
      Number(p.day),
      Number(p.hour),
      Number(p.minute),
      0
    );
    const diff = targetMs - renderedMs;
    if (diff === 0) break;
    guess += diff;
  }
  return new Date(guess).toISOString();
}
