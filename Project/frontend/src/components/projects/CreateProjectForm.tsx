import { useState, type FormEvent } from "react";
import type { CreateProjectDto } from "../../types/dto";

interface CreateProjectFormProps {
  onCreate: (project: CreateProjectDto) => Promise<void>;
}

export function CreateProjectForm({ onCreate }: CreateProjectFormProps) {
  const [name, setName] = useState("");

  const [creating, setCreating] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (creating || !name.trim()) return;

    setCreating(true);
    try {
      await onCreate({ name: name.trim() });
      setName("");
    } finally {
      setCreating(false);
    }
  }

  return (
    <form className="create-project-form" onSubmit={handleSubmit}>
      <input disabled={creating} placeholder="new project name" value={name} onChange={(e) => setName(e.target.value)} />
      <button disabled={creating} type="submit" size-="small">
        create
      </button>
    </form>
  );
}
