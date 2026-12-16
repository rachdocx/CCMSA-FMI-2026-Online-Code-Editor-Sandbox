import { useMsal } from "@azure/msal-react";
import { Editor } from "@monaco-editor/react";
import { apiScope } from "../auth/msal";

export function LandingPage() {

  const { instance } = useMsal();

  return (
    <main className="landing">
      <header className="landing__header">

        <span className="landing__brand">
           <img src="/favicon.svg" alt="" width={24} height={24} />
          rach.exe
        </span>
      </header>

      <section className="landing__hero">
        <div className="landing__copy">
          
          <h1>Online code editor, compiler and sandbox</h1>
          <p className="landing__description">
            Create projects, organize files, and edit code in your browser.
          </p>
          <p>Supported programming languages: Python, C, C++, Java, JavaScript
          </p>
            
          <button type="button" onClick={() => instance.loginRedirect({ scopes: [apiScope] })}>
            Log in
          </button>

        </div>
        
        <Editor
          height="230px"
          path="landing-preview.py"
          defaultLanguage="cpp"
          defaultValue={'#include <iostream> \nusing namespace std;\nint main(){\n    cout << "Hello World!"\n    return 0;\n}'}
          theme="vs-dark"
          options={{
            minimap: { enabled: false },
            scrollBeyondLastLine: false,
            fontSize: 14,
            automaticLayout: true,
          }}
        />
      </section>
    </main>
  );
}
