export class HttpError extends Error {
  constructor(
    readonly status: number,
    readonly code?: string,
  ) {
    super("API returned HTTP " + status);
  }
}

export function createApiClient(
  baseUrl: string,
  getToken?: () => Promise<string | null>,
) {
  return {
    async request<T>(
      path: `/${string}`,
      validate: (value: unknown) => value is T,
      signal: AbortSignal,
      authenticated = false,
      method: "GET" | "POST" | "PATCH" | "DELETE" = "GET",
      body?: unknown,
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
          method,
          redirect: "error",
          headers: {
            ...(token ? { Authorization: "Bearer " + token } : {}),
            ...(body ? { "Content-Type": "application/json" } : {}),
          },
          body: body ? JSON.stringify(body) : undefined,
        });
        if (!response.ok) {
          const problem = await response.json().catch(() => null);
          throw new HttpError(
            response.status,
            typeof problem?.code === "string" ? problem.code : undefined,
          );
        }
        const data: unknown =
          response.status === 204 ? null : await response.json();
        if (!validate(data)) throw new Error("Invalid API response");
        return data;
      } finally {
        clearTimeout(timer);
        signal.removeEventListener("abort", abort);
      }
    },
  };
}
