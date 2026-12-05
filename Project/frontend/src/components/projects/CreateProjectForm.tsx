import { useState, type FormEvent } from "react";
import type { CreateProjectDto } from "../../types/dto";

interface CreateProjectFormProps {
  onCreate: (project: CreateProjectDto) => Promise<unknown>;
}

export function CreateProjectForm({ onCreate }: CreateProjectFormProps) {
  const [name, setName] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const trimmedName = name.trim();

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!trimmedName) return;

    setIsSubmitting(true);
    setError(null);
    try {
      await onCreate({ name: trimmedName });
      setName("");
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <form className="create-project-form" onSubmit={handleSubmit}>
      <input
        placeholder="new project name"
        aria-label="New project name"
        value={name}
        onChange={(e) => setName(e.target.value)}
        disabled={isSubmitting}
      />
      <button type="submit" size-="small" disabled={!trimmedName || isSubmitting}>
        {isSubmitting ? "creating…" : "create"}
      </button>
      {error && <p className="error">{error}</p>}
    </form>
  );
}
