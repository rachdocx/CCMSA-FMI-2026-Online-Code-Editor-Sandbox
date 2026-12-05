import type { GetProjectDto } from "../../types/dto";

interface ProjectListItemProps {
  project: GetProjectDto;
  isSelected: boolean;
  onSelect: (projectId: string) => void;
}

export function ProjectListItem({ project, isSelected, onSelect }: ProjectListItemProps) {
  return (
    <li>
      <button
        size-="small"
        variant-={isSelected ? "blue" : undefined}
        aria-pressed={isSelected}
        onClick={() => onSelect(project.projectId)}
      >
        {project.name}
      </button>
    </li>
  );
}
