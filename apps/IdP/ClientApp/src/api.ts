import type { Antiforgery } from './spa';

/**
 * A failed API call: the HTTP status and the problem details the server answered with (RFC 9457), or the messages
 * per field when the input was not valid.
 */
export class ApiError extends Error {
  status: number;
  errors: Record<string, string[]>;

  constructor(status: number, message: string, errors: Record<string, string[]> = {}) {
    super(message);
    this.status = status;
    this.errors = errors;
  }

  /** Every message, for a form that shows them together. */
  get messages(): string[] {
    const all = Object.values(this.errors).flat();
    return all.length > 0 ? all : [this.message];
  }
}

export interface Page<T> {
  items: T[];
  total: number;
  pageNumber: number;
  pageSize: number;
}

/**
 * The JSON client of the consoles. Calls are same-origin, authenticated by the session cookie; the antiforgery token
 * of the page goes in a header on every state-changing call.
 */
export class Api {
  constructor(private readonly antiforgery: Antiforgery) {}

  get<T>(url: string): Promise<T> {
    return this.send<T>('GET', url);
  }

  post<T = void>(url: string, body?: unknown): Promise<T> {
    return this.send<T>('POST', url, body);
  }

  put<T = void>(url: string, body?: unknown): Promise<T> {
    return this.send<T>('PUT', url, body);
  }

  delete<T = void>(url: string): Promise<T> {
    return this.send<T>('DELETE', url);
  }

  private async send<T>(method: string, url: string, body?: unknown): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json' };
    if (method !== 'GET') headers[this.antiforgery.headerName] = this.antiforgery.token;
    if (body !== undefined) headers['Content-Type'] = 'application/json';

    const response = await fetch(url, { method, headers, body: body === undefined ? undefined : JSON.stringify(body), credentials: 'same-origin' });
    if (response.status === 401) {
      // The session ended: back to the login page, and here again afterwards.
      window.location.assign(`/login?returnUrl=${encodeURIComponent(window.location.pathname + window.location.search)}`);
      throw new ApiError(401, 'Your session has ended.');
    }

    if (!response.ok) {
      let code: unknown;
      let message = `The server answered ${response.status}.`;
      let errors: Record<string, string[]> = {};
      try {
        const problem = await response.json();
        code = problem.code;
        if (problem.title) message = problem.detail ? `${problem.title} ${problem.detail}` : problem.title;
        if (problem.errors) errors = problem.errors;
        else if (isErrorDictionary(problem)) errors = fieldKeys(problem);
      } catch {
        // not a problem details body
      }
      if (code === 'recent_sign_in_required') {
        // Signed in too long ago for this: the login page asks again, and comes back here.
        window.location.assign(`/login?prompt=login&returnUrl=${encodeURIComponent(window.location.pathname + window.location.search)}`);
      }
      throw new ApiError(response.status, message, errors);
    }

    if (response.status === 204) return undefined as T;
    return (await response.json()) as T;
  }
}

/** The body of a failed input validation: the messages per property (`{ "Body.Name": ["..."] }`), not problem details. */
function isErrorDictionary(body: unknown): body is Record<string, string[]> {
  if (body === null || typeof body !== 'object' || Array.isArray(body)) return false;
  const values = Object.values(body);
  return values.length > 0 && values.every(value => Array.isArray(value) && value.every(message => typeof message === 'string'));
}

/** Keys by field, as the problem details do: `Body.Name` is the field `name`. */
function fieldKeys(errors: Record<string, string[]>): Record<string, string[]> {
  const fields: Record<string, string[]> = {};
  for (const [key, messages] of Object.entries(errors)) {
    const name = key.slice(key.lastIndexOf('.') + 1);
    const field = name.charAt(0).toLowerCase() + name.slice(1);
    fields[field] = [...(fields[field] ?? []), ...messages];
  }
  return fields;
}

/** Builds a query string from the defined values. */
export function query(params: Record<string, string | number | boolean | null | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') search.set(key, String(value));
  }
  const s = search.toString();
  return s ? `?${s}` : '';
}
