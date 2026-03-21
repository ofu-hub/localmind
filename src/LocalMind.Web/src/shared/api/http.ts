export type ProblemDetails = {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
};

export class ApiError extends Error {
  public readonly status: number;
  public readonly traceId?: string;
  public readonly errors?: Record<string, string[]>;

  public constructor(message: string, status: number, traceId?: string, errors?: Record<string, string[]>) {
    super(message);
    this.status = status;
    this.traceId = traceId;
    this.errors = errors;
  }
}

type RequestOptions = RequestInit & {
  parseAs?: "json" | "text" | "void";
};

export async function request<T>(input: string, options: RequestOptions = {}): Promise<T> {
  const { parseAs = "json", headers, ...init } = options;
  const response = await fetch(input, {
    ...init,
    headers: {
      Accept: "application/json",
      ...headers
    }
  });

  if (!response.ok) {
    const problem = await tryReadProblem(response);
    const message = problem?.detail ?? problem?.title ?? `Request failed with status ${response.status}.`;
    throw new ApiError(message, response.status, problem?.traceId, problem?.errors);
  }

  if (parseAs === "void") {
    return undefined as T;
  }

  if (parseAs === "text") {
    return (await response.text()) as T;
  }

  return (await response.json()) as T;
}

async function tryReadProblem(response: Response): Promise<ProblemDetails | undefined> {
  const contentType = response.headers.get("content-type");
  if (!contentType?.includes("application/json")) {
    return undefined;
  }

  try {
    return (await response.json()) as ProblemDetails;
  } catch {
    return undefined;
  }
}
