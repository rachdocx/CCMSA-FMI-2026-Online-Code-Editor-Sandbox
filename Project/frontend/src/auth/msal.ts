import { PublicClientApplication } from "@azure/msal-browser";

export const apiScope = import.meta.env.VITE_ENTRA_API_SCOPE;

// creates one msal client, checks the SPA client id and redirect URI
// uses the common authority so everyone can log in, not only a specific tenant
export const msalInstance = new PublicClientApplication({
  auth: {clientId: import.meta.env.VITE_ENTRA_CLIENT_ID, 
    authority: `https://login.microsoftonline.com/common`, 
    redirectUri: import.meta.env.VITE_ENTRA_REDIRECT_URI,},
});
