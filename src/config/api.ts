const configured = process.env.EXPO_PUBLIC_API_BASE_URL?.trim();
export const apiBaseUrl =
  configured && /^https?:\/\/[^/?#@\s]+\/*$/i.test(configured)
    ? configured.replace(/\/+$/, "")
    : null;
