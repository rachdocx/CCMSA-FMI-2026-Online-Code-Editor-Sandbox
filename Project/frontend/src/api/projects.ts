import { apiRequest } from "./client"
import { type GetProjectDto, type CreateProjectDto } from "../types/dto"

export function createProject(name: string){
    return apiRequest<GetProjectDto>("POST", `/projects`, {name})
}

export function getProjectsByUser(userId: string){
    return apiRequest<Array<GetProjectDto>>("GET", `/projects/user/${userId}`)
}

export function getProjectById(projectId: string){
    return apiRequest<GetProjectDto>("GET", `/projects/${projectId}`)
}
export function deleteProjectById(projectId: string){
    return apiRequest<void>("DELETE", `/projects/${projectId}`)
}