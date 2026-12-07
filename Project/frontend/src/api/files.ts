import type {
  CreateFileDto,
  GetFileContentDto,
  GetProjectDto,
  UpdateFileContentDto,
} from "../types/dto";
import { apiRequest } from "./client";

export function createFile(projectId: string, file: CreateFileDto) {
  return apiRequest<GetProjectDto>("POST", `/projects/${projectId}/files`, file);
}

export function getFileContent(projectId: string, fileId: string) {
  return apiRequest<GetFileContentDto>("GET", `/projects/${projectId}/files/${fileId}`);
}


export function saveFileContent(projectId: string, fileId: string, file: UpdateFileContentDto) {
  return apiRequest<GetFileContentDto>("PUT", `/projects/${projectId}/files/${fileId}`, file);
}

export function deleteFile(projectId: string, fileId: string){
  return apiRequest<void>("DELETE", `/projects/${projectId}/files/${fileId}`);
}
