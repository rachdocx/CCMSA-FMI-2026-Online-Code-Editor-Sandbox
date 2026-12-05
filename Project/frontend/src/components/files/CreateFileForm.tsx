import { useState, type FormEvent } from "react";
import type { CreateFileDto, FileLanguage } from "../../types/dto";

interface CreateFileFormProps {
  onCreate: (file: CreateFileDto) => Promise<unknown>;
}

const LANGUAGES: FileLanguage[] = ["Python", "C", "Cpp", "JavaScript", "Java"];

const EXTENSION_TO_LANGUAGE: Record<string, FileLanguage> = {
  py: "Python",
  c: "C",
  h: "C",
  cpp: "Cpp",
  cc: "Cpp",
  cxx: "Cpp",
  hpp: "Cpp",
  js: "JavaScript",
  mjs: "JavaScript",
  java: "Java",
};

function languageFromName(name: string): FileLanguage | null {
  const dot = name.lastIndexOf(".");
  if (dot === -1) return null;
  return EXTENSION_TO_LANGUAGE[name.slice(dot + 1).toLowerCase()] ?? null;
}

export function CreateFileForm({ onCreate }: CreateFileFormProps) {
  const [name, setName] = useState("");
  const [language, setLanguage] = useState<FileLanguage>("Python");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const trimmedName = name.trim();

  function handleNameChange(value: string) {
    setName(value);
    // Auto-pick the language when the extension is recognised.
    const detected = languageFromName(value.trim());
    if (detected) setLanguage(detected);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!trimmedName) return;

    setIsSubmitting(true);
    setError(null);
    try {
      await onCreate({ name: trimmedName, language });
      setName("");
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <form className="create-file-form" onSubmit={handleSubmit}>
      <input
        placeholder="new file name"
        aria-label="New file name"
        value={name}
        onChange={(e) => handleNameChange(e.target.value)}
        disabled={isSubmitting}
      />
      <select
        aria-label="File language"
        value={language}
        onChange={(e) => setLanguage(e.target.value as FileLanguage)}
        disabled={isSubmitting}
      >
        {LANGUAGES.map((lang) => (
          <option key={lang} value={lang}>
            {lang}
          </option>
        ))}
      </select>
      <button type="submit" size-="small" disabled={!trimmedName || isSubmitting}>
        {isSubmitting ? "creating…" : "create file"}
      </button>
      {error && <p className="error">{error}</p>}
    </form>
  );
}
