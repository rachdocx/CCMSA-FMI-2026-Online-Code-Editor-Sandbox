import { useEffect, useState } from "react";
import { createProject, deleteProjectById, getProjectsByUser } from "../api/projects";
import { createFile, deleteFile, getFileContent, saveFileContent } from "../api/files";
import type { CreateFileDto, CreateProjectDto, GetFileContentDto, GetProjectDto } from "../types/dto";
import { AppLayout } from "../components/layout/AppLayout";
import { CreateProjectForm } from "../components/projects/CreateProjectForm";
import { ProjectList } from "../components/projects/ProjectList";
import { FileList } from "../components/files/FileList";
import { CodeEditor } from "../components/editor/CodeEditor";
import { EditorToolbar } from "../components/editor/EditorToolbar";
import { toMonacoLanguage } from "../components/editor/monacoLanguage";

import { useMsal } from "@azure/msal-react";

function errorMessage(err: unknown) {
  return err instanceof Error ? err.message : String(err);
}

export function EditorPage() {
  const [projects, setProjects] = useState<GetProjectDto[]>([]);
  const [selectedProjectId, setSelectedProjectId] = useState<string | null>(null);
  const [file, setFile] = useState<GetFileContentDto | null>(null);
  const [code, setCode] = useState("");
  const [error, setError] = useState<string | null>(null);

  const selectedProject = projects.find((p) => p.projectId === selectedProjectId);

  //the account the user is logged in with
  const { instance, accounts } = useMsal();
  const account = accounts[0];

  //handler for the login
  async function handleLogout() {

    if (!account) 
      return;

    setError(null);
    try {
      //we clear the recived token and redirect the user to the landing page
      await instance.clearCache({ account });
      window.location.replace(window.location.origin);
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function loadProjects() {
    try {
      setProjects(await getProjectsByUser());
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  useEffect(() => {
    getProjectsByUser().then(setProjects).catch((err) => setError(errorMessage(err)));
  }, []);

  async function handleCreateProject(project: CreateProjectDto) {
    setError(null);
    try {
      await createProject(project);
      await loadProjects();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function handleDeleteProject(projectId: string){
    setError(null);

    try{
      await deleteProjectById(projectId);
      setSelectedProjectId(null);
      setFile(null);
      await loadProjects();
    }catch (err){
      setError(errorMessage(err));
    }
  }
  function handleSelectProject(projectId: string) {
    setSelectedProjectId(projectId);
    setFile(null);
  }

  async function handleCreateFile(newFile: CreateFileDto) {
    if (!selectedProjectId) return;

    setError(null);
    try {
      await createFile(selectedProjectId, newFile);
      await loadProjects();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function handleSelectFile(fileId: string) {
    if (!selectedProjectId) return;

    setError(null);
    try {
      const opened = await getFileContent(selectedProjectId, fileId);
      setFile(opened);
      setCode(opened.content);
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function handleSave() {
    if (!selectedProjectId || !file) return;

    setError(null);
    try {
      await saveFileContent(selectedProjectId, file.fileId, { content: code });
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function handleDelete() {
    if (!selectedProjectId || !file) return;

    setError(null);
    try {
      await deleteFile(selectedProjectId, file.fileId);
      setFile(null);
      await loadProjects();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  const sidebar = (
    <>
    {account && (
      <div>
        <p>{account.username}</p>
        <button type="button" size-="small" onClick={() => void handleLogout()}>
          Log out
        </button>
      </div>
      )
    }
    
      {error && <p className="error">{error}</p>}
      <CreateProjectForm onCreate={handleCreateProject} />
      <ProjectList
        projects={projects}
        selectedProjectId={selectedProjectId}
        onSelectProject={handleSelectProject}
        onDeleteProject={handleDeleteProject}
      />
      {selectedProject && (
        <FileList
          project={selectedProject}
          selectedFileId={file?.fileId ?? null}
          onSelectFile={handleSelectFile}
          onCreateFile={handleCreateFile}
        />
      )}
    </>
  );

  return (
    <AppLayout sidebar={sidebar}>
      {file ? (
        <div className="editor-pane">
          <EditorToolbar fileName={file.name} onSave={handleSave} onDelete={handleDelete} />
          <div className="editor-pane__editor">
            <CodeEditor path={file.fileId} value={code} language={toMonacoLanguage(file.language)} onChange={setCode} />
          </div>
        </div>
      ) : (
        <p className="muted">select a file to open it</p>
      )}
    </AppLayout>
  );
}
