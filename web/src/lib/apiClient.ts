import { WEB_CONFIG } from '../config';
import type { AuthTokenResponse } from '../types/api';

const STORAGE_KEY = 'hader_web_session';

export class ApiError extends Error {
  status?: number;
  errorCode: string;

  constructor(message: string, errorCode = 'UNKNOWN_ERROR', status?: number) {
    super(message);
    this.errorCode = errorCode;
    this.status = status;
  }
}

export function loadStoredSession(): AuthTokenResponse | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    return JSON.parse(raw) as AuthTokenResponse;
  } catch {
    return null;
  }
}

export function saveStoredSession(session: AuthTokenResponse | null): void {
  if (!session) {
    localStorage.removeItem(STORAGE_KEY);
  } else {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }
}

let refreshPromise: Promise<AuthTokenResponse | null> | null = null;
let sessionChangeListener: ((session: AuthTokenResponse | null) => void) | null = null;

export function registerSessionChangeListener(fn: (session: AuthTokenResponse | null) => void): void {
  sessionChangeListener = fn;
}

async function refreshSessionSingleFlight(): Promise<AuthTokenResponse | null> {
  if (!refreshPromise) {
    refreshPromise = (async () => {
      const current = loadStoredSession();
      if (!current?.refreshToken) {
        saveStoredSession(null);
        sessionChangeListener?.(null);
        return null;
      }

      try {
        const res = await fetch(`${WEB_CONFIG.apiBaseUrl}/api/v1/auth/web/refresh`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
          body: JSON.stringify({ refreshToken: current.refreshToken }),
        });

        if (!res.ok) {
          saveStoredSession(null);
          sessionChangeListener?.(null);
          return null;
        }

        const nextSession = (await res.json()) as AuthTokenResponse;
        saveStoredSession(nextSession);
        sessionChangeListener?.(nextSession);
        return nextSession;
      } catch {
        return null;
      }
    })().finally(() => {
      refreshPromise = null;
    });
  }

  return refreshPromise;
}

export async function apiRequest<T>(
  path: string,
  options: {
    method?: string;
    body?: unknown;
    token?: string | null;
    skipAuth?: boolean;
    isFormData?: boolean;
  } = {}
): Promise<T> {
  const { method = 'GET', body, token, skipAuth = false, isFormData = false } = options;

  const buildHeaders = (bearer?: string | null): HeadersInit => {
    const h: Record<string, string> = { Accept: 'application/json' };
    if (!isFormData && body !== undefined) {
      h['Content-Type'] = 'application/json';
    }
    if (bearer) {
      h.Authorization = `Bearer ${bearer}`;
    }
    return h;
  };

  const session = skipAuth ? null : loadStoredSession();
  const effectiveToken = token ?? session?.accessToken ?? null;

  const doFetch = (bearer: string | null) =>
    fetch(`${WEB_CONFIG.apiBaseUrl}${path}`, {
      method,
      headers: buildHeaders(bearer),
      body:
        body === undefined
          ? undefined
          : isFormData
          ? (body as FormData)
          : JSON.stringify(body),
    });

  let response: Response;
  try {
    response = await doFetch(effectiveToken);
  } catch {
    throw new ApiError('Network connection failed', 'NO_INTERNET');
  }

  if (response.status === 401 && !skipAuth && !path.startsWith('/api/v1/auth/')) {
    const refreshed = await refreshSessionSingleFlight();
    if (refreshed?.accessToken) {
      response = await doFetch(refreshed.accessToken);
    }
  }

  if (!response.ok) {
    let errorCode = 'UNKNOWN_ERROR';
    let detail = response.statusText || 'Request failed';
    try {
      const data = (await response.json()) as { errorCode?: string; detail?: string; title?: string; errors?: Record<string, string[]> };
      errorCode = data.errorCode || errorCode;
      if (data.errors) {
        const firstErr = Object.values(data.errors).flat()[0];
        if (firstErr) detail = firstErr;
      } else {
        detail = data.detail || data.title || detail;
      }
    } catch {
      // ignore non-json error bodies
    }
    throw new ApiError(detail, errorCode, response.status);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const text = await response.text();
  if (!text) return undefined as T;
  return JSON.parse(text) as T;
}

export async function downloadAuthorizedFile(path: string, fallbackFileName: string): Promise<void> {
  let session = loadStoredSession();
  let res = await fetch(`${WEB_CONFIG.apiBaseUrl}${path}`, {
    headers: session?.accessToken ? { Authorization: `Bearer ${session.accessToken}` } : undefined,
  });

  if (res.status === 401) {
    session = await refreshSessionSingleFlight();
    if (session?.accessToken) {
      res = await fetch(`${WEB_CONFIG.apiBaseUrl}${path}`, {
        headers: { Authorization: `Bearer ${session.accessToken}` },
      });
    }
  }

  if (!res.ok) {
    throw new ApiError('Failed to download file', 'DOWNLOAD_FAILED', res.status);
  }

  const blob = await res.blob();
  const disp = res.headers.get('content-disposition');
  const match = disp?.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/);
  const fileName = match?.[1]?.replace(/['"]/g, '') || fallbackFileName;

  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fileName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  URL.revokeObjectURL(url);
}
