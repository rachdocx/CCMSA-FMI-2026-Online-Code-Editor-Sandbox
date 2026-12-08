import { useState, type FormEvent } from "react";
import type { CreateFileDto, FileLanguage } from "../../types/dto";

interface CreateFileFormProps {
  onCreate: (file: CreateFileDto) => void;
}

const LANGUAGES: FileLanguage[] = ["Python", "C", "Cpp", "JavaScript", "Java"];

export function CreateFileForm({ onCreate }: CreateFileFormProps) {
  const [name, setName] = useState("");

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!name.trim()) return;

    onCreate({ name: name.trim()});
    setName("");
  }

  return (
    <form className="create-file-form" onSubmit={handleSubmit}>
      <input placeholder="new file name" value={name} onChange={(e) => setName(e.target.value)} />
      <button type="submit" size-="small"> create file </button>
    </form>
  );
}
