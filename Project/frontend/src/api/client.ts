import { API_BASE_URL } from "../config";
import { apiScope, msalInstance } from "../auth/msal";

export async function apiRequest<T>(method: string, path: string, body?: unknown): Promise<T> {
  const account = msalInstance.getActiveAccount() ?? msalInstance.getAllAccounts()[0];

  const tokenResult = await msalInstance.acquireTokenSilent({
    account,
    scopes: [apiScope],
  });

  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    Authorization: `Bearer ${tokenResult.accessToken}`,
  };

  const response = await fetch(API_BASE_URL + path, {
    method: method,
    headers: headers,
    body: body !== undefined ? JSON.stringify(body) : undefined,
  });

  if (!response.ok) {
    const errorText = await response.text();
    throw new Error(`${response.status}: ${errorText}`);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json();
}
