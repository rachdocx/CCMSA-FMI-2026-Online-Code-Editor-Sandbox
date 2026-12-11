import { PublicClientApplication } from "@azure/msal-browser";

export const apiScope = import.meta.env.VITE_ENTRA_API_SCOPE;

// creates one msal client, checks the SPA client id and redirect URI
// Use the common authority so users from supported account types can sign in.
export const msalInstance = new PublicClientApplication({
  auth: {
    clientId: import.meta.env.VITE_ENTRA_CLIENT_ID,
    authority: "https://login.microsoftonline.com/consumers",
    redirectUri: import.meta.env.VITE_ENTRA_REDIRECT_URI,
  },
});
