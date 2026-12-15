import { useState } from "react";
import { AppLayout } from "../components/layout/AppLayout";
import { CreateProjectForm } from "../components/projects/CreateProjectForm";
import { ProjectList } from "../components/projects/ProjectList";
import { FileList } from "../components/files/FileList";
import { EditorPane } from "../components/editor/EditorPane";
import { useProjects } from "../hooks/useProjects";
import { useFiles } from "../hooks/useFiles";
import { useAuth } from "../hooks/useAuth";

export function EditorPage() {
  const [error, setError] = useState<string | null>(null);
  const { account, handleLogout } = useAuth(setError);
  const projectList = useProjects(setError);
  const files = useFiles(projectList.selectedProjectId, projectList.loadProjects, setError);

  function handleSelectProject(projectId: string) {
    files.closeFile();
    projectList.handleSelectProject(projectId);
  }

  const sidebar = (
    <>
      {account && (
        <div>
          <p>{account.username}</p>
          <button type="button" size-="small" onClick={handleLogout}>
            Log out
          </button>
        </div>
      )}
      {error && <p className="error">{error}</p>}
      <CreateProjectForm onCreate={projectList.handleCreateProject} />
      <ProjectList
        projects={projectList.projects}
        selectedProjectId={projectList.selectedProjectId}
        onSelectProject={handleSelectProject}
        onDeleteProject={projectList.handleDeleteProject}
      />
      {projectList.selectedProject && (
        <FileList
          project={projectList.selectedProject}
          selectedFileId={files.file?.fileId ?? null}
          onSelectFile={files.handleSelectFile}
          onCreateFile={files.handleCreateFile}
        />
      )}
    </>
  );

  return (
    <AppLayout sidebar={sidebar}>
      {files.file && projectList.selectedProjectId ? (
        <EditorPane
          key={files.file.fileId}
          accountId={account?.homeAccountId}
          projectId={projectList.selectedProjectId}
          file={files.file}
          code={files.code}
          onChange={files.setCode}
          isSaving={files.isSaving}
          onSave={files.handleSave}
          onDelete={files.handleDelete}
          saveEdits={files.saveEdits}
        />
      ) : (
        <p className="muted">select a file to open it</p>
      )}
    </AppLayout>
  );
}
