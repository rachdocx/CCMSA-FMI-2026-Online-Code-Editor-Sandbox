import { type CreateProjectDto, type CreateFileDto, type FileLanguage, type GetFileContentDto, type GetProjectDto } from "../types/dto";
import { apiRequest } from "./client";

export function createFile(projectId: string, name: string, language: FileLanguage){
    return apiRequest<GetProjectDto>("POST", `/projects/${projectId}/files`, {name, language})
}

export function getFileCotent(projectId: string, fileId: string ){
    return apiRequest<GetFileContentDto>("GET", `/projects/${projectId}/files/${fileId}`)
}