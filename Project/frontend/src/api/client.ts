
const BASE_URL = "http://localhost:7071/api";

export async function apiRequest<T>(method: string, path: string, body?: unknown): Promise<T> {
  
    const headers: Record<string, string> = {
    "Content-Type": "application/json",
  };

  // later, when you add Entra ID:
  // const token = await getAccessToken();
  // headers["Authorization"] = "Bearer " + token;

  const response = await fetch(BASE_URL + path, {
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