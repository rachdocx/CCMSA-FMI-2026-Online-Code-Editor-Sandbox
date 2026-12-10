import type { CreateProjectDto, GetProjectDto } from "../types/dto";
import { apiRequest } from "./client";

export function createProject(project: CreateProjectDto) {
  return apiRequest<GetProjectDto>("POST", "/projects", project);
}

export function getProjectsByUser() {
  return apiRequest<GetProjectDto[]>("GET", `/projects`);
}

export function getProjectById(projectId: string) {
  return apiRequest<GetProjectDto>("GET", `/projects/${projectId}`);
}

export function deleteProjectById(projectId: string) {
  return apiRequest<void>("DELETE", `/projects/${projectId}`);
}
