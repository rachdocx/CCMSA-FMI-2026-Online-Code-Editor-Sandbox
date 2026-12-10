import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { MsalProvider } from '@azure/msal-react'
import { msalInstance } from './auth/msal.ts'

import './index.css'
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  //we wrap the root in the MSAL provider
  <MsalProvider instance={msalInstance}>  
    <StrictMode>
      <App />
    </StrictMode>,
  </MsalProvider>
)
