const rawApiUrl = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.trim().replace(/\/+$/, '');
const normalizedApiUrl = rawApiUrl
  ? rawApiUrl.startsWith('ttps://')
    ? `h${rawApiUrl}`
    : /^https?:\/\//i.test(rawApiUrl)
      ? rawApiUrl
      : `https://${rawApiUrl}`
  : '';

export const WEB_CONFIG = {
  apiBaseUrl: normalizedApiUrl || 'https://hadeer.runasp.net',
};
