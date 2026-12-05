import type { CreateFileDto, GetProjectDto } from "../../types/dto";
import { Panel } from "../common/Panel";
import { CreateFileForm } from "./CreateFileForm";
import { FileListItem } from "./FileListItem";

interface FileListProps {
  project: GetProjectDto;
  selectedFileId: string | null;
  onSelectFile: (fileId: string) => void;
  onCreateFile: (file: CreateFileDto) => Promise<unknown>;
}

export function FileList({ project, selectedFileId, onSelectFile, onCreateFile }: FileListProps) {
  return (
    <Panel title={project.name}>
      <CreateFileForm onCreate={onCreateFile} />
      {project.files.length === 0 ? (
        <p className="muted">no files</p>
      ) : (
        <ul>
          {project.files.map((file) => (
            <FileListItem
              key={file.fileId}
              file={file}
              isSelected={file.fileId === selectedFileId}
              onSelect={onSelectFile}
            />
          ))}
        </ul>
      )}
    </Panel>
  );
}
