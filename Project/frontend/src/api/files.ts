import { type CreateProjectDto, type CreateFileDto, type FileLanguage } from "../types/dto";
import { apiRequest } from "./client";

export function createFile(projectId: string, name: string, language: FileLanguage){
    return apiRequest<CreateFileDto>("POST", `/projects/${projectId}/files`, {name, language})
}

export function createProject(name: string){
    return apiRequest<CreateProjectDto>("POST", `/projects`, {name})
}

export function deleteProjectById(projectId: string){
    return apiRequest<void>("DELETE", `/projects/${projectId}`)
}