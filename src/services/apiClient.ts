export class HttpError extends Error {
  constructor(readonly status: number) {
    super("API returned HTTP " + status);
  }
}

export function createApiClient(
  baseUrl: string,
  getToken?: () => Promise<string | null>,
) {
  return {
    async get<T>(
      path: `/${string}`,
      validate: (value: unknown) => value is T,
      signal: AbortSignal,
      authenticated = false,
    ): Promise<T> {
      const token = authenticated ? await getToken?.() : null;
      if (authenticated && !token) throw new Error("Sign-in required");
      const controller = new AbortController();
      const abort = () => controller.abort();
      if (signal.aborted) abort();
      signal.addEventListener("abort", abort);
      const timer = setTimeout(abort, 6000);
      try {
        const response = await fetch(baseUrl + path, {
          signal: controller.signal,
          credentials: "omit",
          headers: token ? { Authorization: "Bearer " + token } : {},
        });
        if (!response.ok) throw new HttpError(response.status);
        const data: unknown = await response.json();
        if (!validate(data)) throw new Error("Invalid API response");
        return data;
      } finally {
        clearTimeout(timer);
        signal.removeEventListener("abort", abort);
      }
    },
  };
}
