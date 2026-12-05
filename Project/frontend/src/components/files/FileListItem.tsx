import type { FileDto } from "../../types/dto";

interface FileListItemProps {
  file: FileDto;
  isSelected: boolean;
  onSelect: (fileId: string) => void;
}

export function FileListItem({ file, isSelected, onSelect }: FileListItemProps) {
  return (
    <li>
      <button
        size-="small"
        variant-={isSelected ? "blue" : undefined}
        aria-pressed={isSelected}
        onClick={() => onSelect(file.fileId)}
      >
        {file.name}
      </button>
    </li>
  );
}
