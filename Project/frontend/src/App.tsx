import './App.css'
import Editor from '@monaco-editor/react';


import { useState } from 'react';
import { createProject } from './api/projects';
import { ProjectList } from './components/projects/projectsList';
function App() {

  const [content, setContent] = useState("");

  return (
    <>
    <button onClick={() => createProject({ name: "proiect nerd" })}>Create a project</button>
    <ProjectList userId='local-test-user'></ProjectList>
    <Editor height="90vh" defaultLanguage="go" defaultValue="//hellowrrsss????" onChange={(value) => setContent(value ?? "")} />;

    </>
  )
}

export default App
