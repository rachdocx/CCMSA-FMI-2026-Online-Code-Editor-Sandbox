import { useEffect, useState } from "react";
import { getRun, runFile, type RunResult } from "../api/execution";
import { errorMessage } from "../utils/errorMessage";

export type ExecutionState =
  | RunResult
  | { status: "submitting" }
  | { status: "unavailable"; runId: string }
  | { status: "failed"; error: string };

export function useExecution(accountId: string | undefined, projectId: string, fileId: string) {

  const storageKey = accountId ? `code-editor:run:${accountId}:${projectId}:${fileId}` : null;

  const [execution, setExecution] = useState<ExecutionState | null>(() => {
    if (!storageKey) return null;
    try {
      const runId = localStorage.getItem(storageKey);
      return runId ? { runId, status: "queued" } : null;
    } catch {
      return null;
    }
  });

  const pollingRunId = execution?.status === "queued" || execution?.status === "running" ? execution.runId : null;
  
  const isRunning = execution?.status === "submitting" || pollingRunId !== null;

  useEffect(() => {
    if (!pollingRunId) return;

    const runId = pollingRunId;
    let active = true;
    let retries = 0;
    let timer: ReturnType<typeof setTimeout> | undefined;

    async function poll() {
      try {
        const run = await getRun(runId);
        if (!active) return;

        retries = 0;
        setExecution(run);
        if (run.status === "queued" || run.status === "running") {
          timer = setTimeout(poll, 2000);
        }
      } catch {
        if (!active) return;
        if (retries < 3) {
          retries++;
          timer = setTimeout(poll, 3000);
          return;
        }

        setExecution({ runId, status: "unavailable" });
      }
    }

    void poll();
    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [pollingRunId]);

  async function handleRun(code: string, saveChanges?: () => Promise<void>) {
    if (isRunning) return;

    setExecution({ status: "submitting" });
    try {
      if (saveChanges) await saveChanges();
      const { runId } = await runFile(projectId, fileId, code);
      setExecution({ runId, status: "queued" });
      try {
        if (storageKey) localStorage.setItem(storageKey, runId);
      } catch {
        // Polling still works when the browser blocks storage.
      }
    } catch (err) {
      setExecution({ status: "failed", error: errorMessage(err) });
    }
  }

  function handleRetry() {
    if (execution?.status === "unavailable") {
      setExecution({ runId: execution.runId, status: "queued" });
    }
  }

  return { execution, isRunning, handleRun, handleRetry };
}
