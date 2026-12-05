import type { CreateProjectDto, GetProjectDto } from "../types/dto";
import { apiRequest } from "./client";

export function createProject(project: CreateProjectDto) {
  return apiRequest<GetProjectDto>("POST", "/projects", project);
}

export function getProjectsByUser(userId: string) {
  return apiRequest<GetProjectDto[]>("GET", `/projects/user/${userId}`);
}

export function getProjectById(projectId: string) {
  return apiRequest<GetProjectDto>("GET", `/projects/${projectId}`);
}

export function deleteProjectById(projectId: string) {
  return apiRequest<void>("DELETE", `/projects/${projectId}`);
}
