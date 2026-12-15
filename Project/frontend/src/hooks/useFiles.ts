import { useRef, useState } from "react";
import { createFile, deleteFile, getFileContent, saveFileContent } from "../api/files";
import { errorMessage } from "../utils/errorMessage";
import type { CreateFileDto, GetFileContentDto } from "../types/dto";

export function useFiles(projectId: string | null, loadProjects: () => Promise<void>, setError: (error: string | null) => void,) {

  const [file, setFile] = useState<GetFileContentDto | null>(null);
  const [code, setCode] = useState("");
  const [isSaving, setIsSaving] = useState(false);
  const fileRequest = useRef(0);

  function closeFile() {
    fileRequest.current++;
    setFile(null);
  }

  async function handleCreateFile(newFile: CreateFileDto) {
    if (!projectId) return;

    setError(null);
    try {
      await createFile(projectId, newFile);
      await loadProjects();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function handleSelectFile(fileId: string) {
    if (!projectId) return;

    closeFile();
    const request = fileRequest.current;
    setError(null);
    try {
      const opened = await getFileContent(projectId, fileId);
      if (request !== fileRequest.current) return;
      setFile(opened);
      setCode(opened.content);
    } catch (err) {
      if (request === fileRequest.current) {
        setError(errorMessage(err));
      }
    }
  }

  async function saveEdits() {
    if (!projectId || !file) return;
    const saved = await saveFileContent(projectId, file.fileId, { content: code });
    setFile((current) => current === file ? saved : current);
  }

  async function handleSave() {
    if (isSaving) return;

    setError(null);
    setIsSaving(true);
    try {
      await saveEdits();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setIsSaving(false);
    }
  }

  async function handleDelete() {
    if (!projectId || !file || isSaving) return;

    const request = fileRequest.current;
    setError(null);
    try {
      await deleteFile(projectId, file.fileId);
      if (request === fileRequest.current) closeFile();
      await loadProjects();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  return {file, code, setCode, isSaving, closeFile, saveEdits, handleCreateFile, handleSelectFile, handleSave, handleDelete,};
}
