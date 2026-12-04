import './App.css'
import Editor from '@monaco-editor/react';

import { createFile, createProject, deleteProjectById } from './api/files';
import { useState } from 'react';

function App() {

  const [content, setContent] = useState("");

  return (
    <>
    <button onClick={() => createFile("08465113-56fd-47ae-85fe-5d9edafc48d4", "myfirstproject", "Python" )}>Create a file</button>
    <button onClick={() => createProject("myfirstproject")}>Create a project</button>
    <button onClick={() => deleteProjectById("08465113-56fd-47ae-85fe-5d9edafc48d4")}>Delete a project</button>
    <Editor height="90vh" defaultLanguage="go" defaultValue="//hellowrrsss????" onChange={(value) => setContent(value ?? "")} />;

    
    </>
  )
}

export default App
