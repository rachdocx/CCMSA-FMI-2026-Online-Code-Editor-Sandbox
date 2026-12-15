import { useMsal } from "@azure/msal-react";
import { errorMessage } from "../utils/errorMessage";

export function useAuth(setError: (error: string | null) => void) {
  const { instance, accounts } = useMsal();
  const account = accounts[0];

  async function handleLogout() {
    if (!account) return;

    setError(null);
    try {
      await instance.clearCache({ account });
      window.location.replace(window.location.origin);
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  return { account, handleLogout };
}
