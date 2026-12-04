export type FileLanguage = "Python" | "C" | "Cpp" | "JavaScript" | "Java"

export interface GetFileContentDto {
    fileId: string;
    name: string;
    language: FileLanguage;
    content: string;
}

export interface CreateProjectDto{
    name: string;
}

export interface CreateFileDto{
    name: string;
    language: FileLanguage;
}

export interface GetProjectDto{
    projectId: string;
    userId: string;
    name: string;
    createdAt: string;
    updatedAt: string;
}