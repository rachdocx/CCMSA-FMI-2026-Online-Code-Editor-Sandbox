import type { CreateFileDto, GetFileContentDto, GetProjectDto } from "../types/dto";
import { apiRequest } from "./client";

export function createFile(projectId: string, file: CreateFileDto) {
  return apiRequest<GetProjectDto>("POST", `/projects/${projectId}/files`, file);
}

export function getFileContent(projectId: string, fileId: string) {
  return apiRequest<GetFileContentDto>("GET", `/projects/${projectId}/files/${fileId}`);
}
