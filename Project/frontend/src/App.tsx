import { InteractionStatus } from "@azure/msal-browser";
import { useMsal } from "@azure/msal-react";
import { EditorPage } from "./pages/EditorPage";
import { LandingPage } from "./pages/LandingPage";

function App() {
  const { accounts, inProgress } = useMsal();

  if (
    inProgress === InteractionStatus.Startup ||
    inProgress === InteractionStatus.HandleRedirect
  ) {
    return <p role="status">Checking your sign-in…</p>;
  }

  return accounts.length > 0 ? <EditorPage /> : <LandingPage />;
}

export default App;
