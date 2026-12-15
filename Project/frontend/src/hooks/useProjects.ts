import { useEffect, useState } from "react";
import { createProject, deleteProjectById, getProjectsByUser } from "../api/projects";
import { errorMessage } from "../utils/errorMessage";
import type { CreateProjectDto, GetProjectDto } from "../types/dto";

export function useProjects(setError: (error: string | null) => void) {
  const [projects, setProjects] = useState<GetProjectDto[]>([]);
  const [selectedProjectId, setSelectedProjectId] = useState<string | null>(null);
  const selectedProject = projects.find((project) => project.projectId === selectedProjectId);

  useEffect(() => {
    let active = true;
    getProjectsByUser()
      .then((items) => {
        if (active) setProjects(items);
      })
      .catch((err) => {
        if (active) setError(errorMessage(err));
      });

    return () => { active = false; };
  }, [setError]);

  async function loadProjects() {
    setProjects(await getProjectsByUser());
  }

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
    try {
      await deleteProjectById(projectId);
      setSelectedProjectId((current) => current === projectId ? null : current);
      await loadProjects();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  return {
    projects, selectedProject, selectedProjectId, loadProjects,
    handleSelectProject: setSelectedProjectId, handleCreateProject, handleDeleteProject,
  };
}
