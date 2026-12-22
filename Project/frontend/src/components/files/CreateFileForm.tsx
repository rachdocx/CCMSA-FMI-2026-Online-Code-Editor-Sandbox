import { useState, type FormEvent } from "react";
import type { CreateFileDto} from "../../types/dto";

interface CreateFileFormProps {
  onCreate: (file: CreateFileDto) => Promise<void>;
}

export function CreateFileForm({ onCreate }: CreateFileFormProps) {
  const [name, setName] = useState("");

  const [creating, setCreating] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    setCreating(true);
    try {
      await onCreate({ name });
      setName("");
    } finally {
      setCreating(false);
    }
  }

  return (
    <form className="create-file-form" onSubmit={handleSubmit}>
      <input required disabled={creating} placeholder="new file name" value={name} onChange={(e) => setName(e.target.value)} />
      <button disabled={creating} type="submit" size-="small"> create file </button>
    </form>
  );
}
