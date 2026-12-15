import { apiRequest } from "./client";

export type RunResult =
  | { runId: string; status: "queued" | "running" }
  | { runId: string; status: "finished"; exitCode: number; output: string }
  | { runId: string; status: "failed" | "timedOut" | "expired"; error: string };

export function runFile(projectId: string, fileId: string, content: string) {
  return apiRequest<{ runId: string }>("POST", `/projects/${projectId}/files/${fileId}/run`, { content });
}

export function getRun(runId: string) {
  return apiRequest<RunResult>("GET", `/runs/${runId}`);
}
