import { useMsal } from "@azure/msal-react";
import { EditorPage } from "./pages/EditorPage";
import { LandingPage } from "./pages/LandingPage";

function App() {

  const { accounts} = useMsal();

  // if the user is connected, he is redirected to the Editor Page
  // if not the user is redirected to the landing page where he can authenticate 
  if(accounts.length > 0){
    return <EditorPage/>
  }else{
    return <LandingPage />
  }

}

export default App;
