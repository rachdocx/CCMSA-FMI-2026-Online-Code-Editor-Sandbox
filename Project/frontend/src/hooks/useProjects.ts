import { useEffect, useState } from "react";
import { type GetProjectDto } from "../types/dto";
import { getProjectsByUser } from "../api/projects";

export function useProjects(userId: string) {
  const [projects, setProjects] = useState<GetProjectDto[]>([]);

  useEffect(() => {
    getProjectsByUser(userId).then((data) => setProjects(data)).catch((err) => console.error(err));
  }, [userId]);

  return projects;
}