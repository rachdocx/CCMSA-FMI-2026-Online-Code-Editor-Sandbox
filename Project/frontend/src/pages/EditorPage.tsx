import { useEffect, useState } from "react";
import { CURRENT_USER_ID } from "../config";
import { useProjects } from "../hooks/useProjects";
import { useFileContent } from "../hooks/useFileContent";
import { AppLayout } from "../components/layout/AppLayout";
import { CreateProjectForm } from "../components/projects/CreateProjectForm";
import { ProjectList } from "../components/projects/ProjectList";
import { FileList } from "../components/files/FileList";
import { CodeEditor } from "../components/editor/CodeEditor";
import { EditorToolbar } from "../components/editor/EditorToolbar";
import { toMonacoLanguage } from "../components/editor/monacoLanguage";
import { deleteFile, saveFileContent } from "../api/files";

interface Draft {
  fileId: string;
  code: string;
}

interface SaveError {
  fileId: string;
  message: string;
}

export function EditorPage() {
  const { projects, isLoading, error, create, createFile } = useProjects(CURRENT_USER_ID);
  const [selectedProjectId, setSelectedProjectId] = useState<string | null>(null);
  const [selectedFileId, setSelectedFileId] = useState<string | null>(null);
  // Unsaved edits, tied to the file they were made in.
  const [draft, setDraft] = useState<Draft | null>(null);
  const [savingFileId, setSavingFileId] = useState<string | null>(null);
  const [saveError, setSaveError] = useState<SaveError | null>(null);

  const selectedProject = projects.find((p) => p.projectId === selectedProjectId);
  const fileContent = useFileContent(selectedProjectId, selectedFileId);

  // Show the local edits for this file if there are any, otherwise what the server sent.
  const code =
    draft && draft.fileId === selectedFileId ? draft.code : (fileContent.file?.content ?? "");

  const isDirty =
    fileContent.file !== null &&
    draft !== null &&
    draft.fileId === selectedFileId &&
    draft.code !== fileContent.file.content;
  const isSaving = savingFileId !== null && savingFileId === selectedFileId;
  const currentSaveError = saveError && saveError.fileId === selectedFileId ? saveError.message : null;

  async function handleSave() {
    if (!selectedProjectId || !selectedFileId || !isDirty || isSaving) return;

    const fileId = selectedFileId;
    const savedCode = code;
    const { replace } = fileContent;

    setSavingFileId(fileId);
    setSaveError(null);
    try {
      const saved = await saveFileContent(selectedProjectId, fileId, { content: savedCode });
      replace(saved);
      // Drop the draft only if nothing was typed while the save was in flight.
      setDraft((prev) => (prev && prev.fileId === fileId && prev.code === savedCode ? null : prev));
    } catch (err) {
      setSaveError({ fileId, message: err instanceof Error ? err.message : String(err) });
    } finally {
      setSavingFileId((prev) => (prev === fileId ? null : prev));
    }
  }

  async function handleDelete(){
    if(!selectedProjectId)
      return;
    if(!selectedFileId)
      return;

    const fileId = selectedFileId;
    const projectId = selectedProjectId;
    try{
      await deleteFile(projectId, fileId);
    }catch (err){
      setSaveError({ fileId, message: err instanceof Error ? err.message : String(err) });
    }finally{
      setSelectedFileId(null);
      setSelectedProjectId(null);
    }

  }
  // Ctrl+S / Cmd+S saves instead of opening the browser's "save page" dialog.
  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "s") {
        event.preventDefault();
        void handleSave();
      }
    }
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  });

  function handleSelectProject(projectId: string) {
    if (projectId === selectedProjectId) return;
    setSelectedProjectId(projectId);
    setSelectedFileId(null);
    setDraft(null);
  }

  function handleSelectFile(fileId: string) {
    if (fileId === selectedFileId) return;
    setSelectedFileId(fileId);
    setDraft(null);
  }

  function handleCodeChange(next: string) {
    if (selectedFileId) setDraft({ fileId: selectedFileId, code: next });
  }

  const sidebar = (
    <>
      <CreateProjectForm onCreate={create} />
      <ProjectList
        projects={projects}
        isLoading={isLoading}
        error={error}
        selectedProjectId={selectedProjectId}
        onSelectProject={handleSelectProject}
      />
      {selectedProject && (
        <FileList
          project={selectedProject}
          selectedFileId={selectedFileId}
          onSelectFile={handleSelectFile}
          onCreateFile={(file) => createFile(selectedProject.projectId, file)}
        />
      )}
    </>
  );

  let main;
  if (!selectedFileId) {
    main = <p className="muted">select a file to open it</p>;
  } else if (fileContent.isLoading) {
    main = <p className="muted">loading…</p>;
  } else if (fileContent.error) {
    main = <p className="error">{fileContent.error}</p>;
  } else {
    main = (
      <div className="editor-pane">
        <EditorToolbar
          fileName={fileContent.file?.name ?? ""}
          isDirty={isDirty}
          isSaving={isSaving}
          error={currentSaveError}
          onSave={() => void handleSave()}
          onDelete={() => void handleDelete()}
        />
        <div className="editor-pane__editor">
          <CodeEditor
            value={code}
            language={toMonacoLanguage(fileContent.file?.language)}
            onChange={handleCodeChange}
          />
        </div>
      </div>
    );
  }

  return <AppLayout sidebar={sidebar}>{main}</AppLayout>;
}
