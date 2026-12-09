export class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

type Request = {
  method?: string;
  body?: unknown;
  token?: string | null;
};

export async function api<T>(path: string, request: Request = {}): Promise<T> {
  const headers = new Headers({ Accept: "application/json" });
  if (request.body !== undefined) {
    headers.set("Content-Type", "application/json");
  }
  if (request.token) {
    headers.set("Authorization", `Bearer ${request.token}`);
  }

  const response = await fetch(path, {
    method: request.method ?? (request.body === undefined ? "GET" : "POST"),
    headers,
    body: request.body === undefined ? undefined : JSON.stringify(request.body),
  });

  if (response.status === 204) {
    return undefined as T;
  }

  const text = await response.text();
  const payload = text ? (JSON.parse(text) as { detail?: string; title?: string }) : null;
  if (!response.ok) {
    throw new ApiError(response.status, payload?.detail || payload?.title || response.statusText);
  }

  return payload as T;
}
