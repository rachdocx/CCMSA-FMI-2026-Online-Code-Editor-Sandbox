import { useEffect, useRef, useState } from "react";
import { getRun, runFile, type RunResult } from "../api/execution";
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

type ExecutionState = { projectId: string; fileId: string; runId?: string } & (
  | RunResult
  | { status: "submitting" }
  | { status: "unavailable"; runId: string }
  | { status: "failed"; error: string }
);

function latestRunKey(accountId: string, projectId: string, fileId: string) {
  return `code-editor:run:${accountId}:${projectId}:${fileId}`;
}

export function EditorPage() {
  const [projects, setProjects] = useState<GetProjectDto[]>([]);
  const [selectedProjectId, setSelectedProjectId] = useState<string | null>(null);
  const [file, setFile] = useState<GetFileContentDto | null>(null);
  const [code, setCode] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [execution, setExecution] = useState<ExecutionState | null>(null);
  const fileRequest = useRef(0);

  const selectedProject = projects.find((p) => p.projectId === selectedProjectId);
  const selectedExecution = execution?.projectId === selectedProjectId && execution.fileId === file?.fileId
    ? execution
    : null;
  const isRunning = selectedExecution?.status === "submitting" ||
    selectedExecution?.status === "queued" || selectedExecution?.status === "running";
  const isBusy = isSaving || isRunning;
  const pollingRunId = execution?.status === "queued" || execution?.status === "running"
    ? execution.runId
    : null;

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

  useEffect(() => {
    if (!pollingRunId) return;

    const runId = pollingRunId;
    let active = true;
    let retries = 0;
    let timer: ReturnType<typeof setTimeout> | undefined;

    async function poll() {
      try {
        const run = await getRun(runId);
        if (!active) return;

        retries = 0;
        setExecution((current) => current?.runId === run.runId ? { ...current, ...run } : current);
        if (run.status === "queued" || run.status === "running") {
          timer = setTimeout(poll, 2000);
        }
      } catch {
        if (!active) return;
        if (retries < 3) {
          retries++;
          timer = setTimeout(poll, 3000);
          return;
        }

        setExecution((current) => current?.runId === runId
          ? { ...current, runId, status: "unavailable" }
          : current);
      }
    }

    void poll();
    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [pollingRunId]);

  async function handleCreateProject(project: CreateProjectDto) {
    setError(null);
    try {
      await createProject(project);
      await loadProjects();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function handleDeleteProject(projectId: string) {
    if (!window.confirm("Delete this project and all its files?")) return;
    setError(null);

    try{
      await deleteProjectById(projectId);
      fileRequest.current += 1;
      setSelectedProjectId(null);
      setFile(null);
      await loadProjects();
    }catch (err){
      setError(errorMessage(err));
    }
  }
  function handleSelectProject(projectId: string) {
    fileRequest.current += 1;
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

    const request = ++fileRequest.current;
    setError(null);
    setFile(null);
    try {
      const opened = await getFileContent(selectedProjectId, fileId);
      if (request !== fileRequest.current) return;
      setFile(opened);
      setCode(opened.content);
      const runId = account
        ? localStorage.getItem(latestRunKey(account.homeAccountId, selectedProjectId, fileId))
        : null;
      setExecution(runId ? { projectId: selectedProjectId, fileId, runId, status: "queued" } : null);
    } catch (err) {
      if (request === fileRequest.current) setError(errorMessage(err));
    }
  }

  async function saveEdits(projectId: string, openedFile: GetFileContentDto, content: string) {
    const saved = await saveFileContent(projectId, openedFile.fileId, { content });
    setFile((current) => current === openedFile ? saved : current);
  }

  async function handleSave() {
    if (!selectedProjectId || !file || isBusy) return;

    setError(null);
    setIsSaving(true);
    try {
      await saveEdits(selectedProjectId, file, code);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setIsSaving(false);
    }
  }

  async function handleRun() {
    if (!selectedProjectId || !file || isBusy) return;

    const target = { projectId: selectedProjectId, fileId: file.fileId };
    const submission: ExecutionState = { ...target, status: "submitting" };
    setExecution(submission);
    try {
      if (code !== file.content) {
        await saveEdits(target.projectId, file, code);
      }

      const { runId } = await runFile(target.projectId, target.fileId, code);

      if (account) {
        localStorage.setItem(latestRunKey(account.homeAccountId, target.projectId, target.fileId), runId);
      }
      setExecution((current) => current === submission ? { ...target, runId, status: "queued" } : current);
    } catch (err) {
      setExecution((current) => current === submission
        ? { ...target, status: "failed", error: errorMessage(err) }
        : current);
    }
  }

  async function handleDelete() {
    if (!selectedProjectId || !file || isBusy) return;

    const request = fileRequest.current;
    setError(null);
    try {
      await deleteFile(selectedProjectId, file.fileId);
      if (request === fileRequest.current) setFile(null);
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
          <EditorToolbar
            fileName={file.name}
            isRunning={isRunning}
            isBusy={isBusy}
            onSave={handleSave}
            onDelete={handleDelete}
            onRun={handleRun}
          />
          <div className="editor-pane__editor">
            <CodeEditor path={file.fileId} value={code} language={toMonacoLanguage(file.language)} onChange={setCode} />
          </div>

          {selectedExecution && (
            <section className="execution-output" aria-label="Run output">
              <div className="execution-output__bar">
                <span>Output</span>
                <span role="status">
                  {selectedExecution.status === "submitting" && "Submitting…"}
                  {selectedExecution.status === "queued" && "Queued…"}
                  {selectedExecution.status === "running" && "Running…"}
                  {selectedExecution.status === "finished" && `Exit code ${selectedExecution.exitCode}`}
                </span>
              </div>
              {selectedExecution.status === "unavailable" && (
                <p role="alert">
                  Couldn’t check the run. It may still be running.{" "}
                  <button type="button" onClick={() => setExecution({ ...selectedExecution, status: "queued" })}>
                    Check again
                  </button>
                </p>
              )}
              {selectedExecution.status === "finished" && (
                <pre tabIndex={0}>{selectedExecution.output || "No output."}</pre>
              )}
              {(selectedExecution.status === "failed" || selectedExecution.status === "timedOut" ||
                selectedExecution.status === "expired") && (
                <p className="error" role="alert">{selectedExecution.error}</p>
              )}
            </section>
          )}
        </div>
      ) : (
        <p className="muted">select a file to open it</p>
      )}
    </AppLayout>
  );
}
