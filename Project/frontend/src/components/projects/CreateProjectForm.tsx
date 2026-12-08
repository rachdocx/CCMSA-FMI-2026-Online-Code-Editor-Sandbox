import { useState, type FormEvent } from "react";
import type { CreateProjectDto } from "../../types/dto";

interface CreateProjectFormProps {
  onCreate: (project: CreateProjectDto) => void;
}

export function CreateProjectForm({ onCreate }: CreateProjectFormProps) {
  const [name, setName] = useState("");

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!name.trim()) return;

    onCreate({ name: name.trim() });
    setName("");
  }

  return (
    <form className="create-project-form" onSubmit={handleSubmit}>
      <input placeholder="new project name" value={name} onChange={(e) => setName(e.target.value)} />
      <button type="submit" size-="small">
        create
      </button>
    </form>
  );
}
