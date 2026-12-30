export const WEB_CONFIG = {
  apiBaseUrl: (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/+$/, '') || 'https://hadeer.runasp.net',
};
