import { useCallback, useEffect, useState } from "react";
import { createProject, getProjectsByUser } from "../api/projects";
import { createFile as createFileApi } from "../api/files";
import type { CreateFileDto, CreateProjectDto, GetProjectDto } from "../types/dto";

interface UseProjectsResult {
  projects: GetProjectDto[];
  isLoading: boolean;
  error: string | null;
  reload: () => void;
  create: (project: CreateProjectDto) => Promise<GetProjectDto>;
  createFile: (projectId: string, file: CreateFileDto) => Promise<GetProjectDto>;
}

interface FetchResult {
  key: string;
  projects: GetProjectDto[];
  error: string | null;
}

export function useProjects(userId: string): UseProjectsResult {
  // Bumping the version re-runs the fetch effect.
  const [version, setVersion] = useState(0);
  const [result, setResult] = useState<FetchResult | null>(null);

  const requestKey = `${userId}:${version}`;

  useEffect(() => {
    let cancelled = false;

    getProjectsByUser(userId)
      .then((projects) => {
        if (!cancelled) setResult({ key: requestKey, projects, error: null });
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          setResult((prev) => ({
            key: requestKey,
            projects: prev?.projects ?? [],
            error: err instanceof Error ? err.message : String(err),
          }));
        }
      });

    return () => {
      cancelled = true;
    };
  }, [userId, requestKey]);

  const reload = useCallback(() => setVersion((v) => v + 1), []);

  const create = useCallback(
    async (project: CreateProjectDto) => {
      const created = await createProject(project);
      reload();
      return created;
    },
    [reload],
  );

  const createFile = useCallback(
    async (projectId: string, file: CreateFileDto) => {
      const updated = await createFileApi(projectId, file);
      reload();
      return updated;
    },
    [reload],
  );

  return {
    projects: result?.projects ?? [],
    isLoading: result?.key !== requestKey,
    error: result?.error ?? null,
    reload,
    create,
    createFile,
  };
}
