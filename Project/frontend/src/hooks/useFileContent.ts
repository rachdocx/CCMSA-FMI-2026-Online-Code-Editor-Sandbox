import { useCallback, useEffect, useState } from "react";
import { getFileContent } from "../api/files";
import type { GetFileContentDto } from "../types/dto";

interface UseFileContentResult {
  file: GetFileContentDto | null;
  isLoading: boolean;
  error: string | null;
  /** Replace the loaded file, e.g. with what the server returned after a save. */
  replace: (file: GetFileContentDto) => void;
}

interface FetchResult {
  key: string;
  file: GetFileContentDto | null;
  error: string | null;
}

export function useFileContent(projectId: string | null, fileId: string | null): UseFileContentResult {
  const [result, setResult] = useState<FetchResult | null>(null);

  const requestKey = projectId && fileId ? `${projectId}:${fileId}` : null;

  useEffect(() => {
    if (!projectId || !fileId || !requestKey) return;

    let cancelled = false;

    getFileContent(projectId, fileId)
      .then((file) => {
        if (!cancelled) setResult({ key: requestKey, file, error: null });
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          setResult({
            key: requestKey,
            file: null,
            error: err instanceof Error ? err.message : String(err),
          });
        }
      });

    return () => {
      cancelled = true;
    };
  }, [projectId, fileId, requestKey]);

  const replace = useCallback(
    (file: GetFileContentDto) => {
      // Ignore it if another file has been opened in the meantime.
      setResult((prev) => (prev && prev.key === requestKey ? { key: requestKey, file, error: null } : prev));
    },
    [requestKey],
  );

  // Only trust a result that belongs to the current request.
  const current = requestKey !== null && result?.key === requestKey ? result : null;

  return {
    file: current?.file ?? null,
    isLoading: requestKey !== null && current === null,
    error: current?.error ?? null,
    replace,
  };
}
