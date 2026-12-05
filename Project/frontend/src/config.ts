export const API_BASE_URL: string =
  import.meta.env.VITE_API_BASE_URL ?? "http://localhost:7071/api";

// Placeholder until Entra ID auth is wired in; the backend uses the same id.
export const CURRENT_USER_ID = "local-test-user";
