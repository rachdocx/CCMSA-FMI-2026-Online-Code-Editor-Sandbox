import type { ExecutionState } from "../../hooks/useExecution";

interface ExecutionOutputProps {
  execution: ExecutionState;
  onRetry: () => void;
}

export function ExecutionOutput({ execution, onRetry }: ExecutionOutputProps) {
  return (
    <section className="execution-output" aria-label="Run output">
      <div className="execution-output__bar">
        <span>Output</span>
        <span role="status">
          {execution.status === "submitting" && "Submitting…"}
          {execution.status === "queued" && "Queued…"}
          {execution.status === "running" && "Running…"}
          {execution.status === "finished" && `Exit code ${execution.exitCode}`}
        </span>
      </div>
      {execution.status === "unavailable" && (
        <p role="alert">
          Couldn’t check the run. It may still be running.{" "}
          <button type="button" onClick={onRetry}>
            Check again
          </button>
        </p>
      )}
      {execution.status === "finished" && (
        <pre tabIndex={0}>{execution.output || "No output."}</pre>
      )}
      {(execution.status === "failed" || execution.status === "timedOut" ||
        execution.status === "expired") && (
        <p className="error" role="alert">{execution.error}</p>
      )}
    </section>
  );
}
