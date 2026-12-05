import type { GetProjectDto } from "../../types/dto";
import { Panel } from "../common/Panel";
import { ProjectListItem } from "./ProjectListItem";

interface ProjectListProps {
  projects: GetProjectDto[];
  isLoading: boolean;
  error: string | null;
  selectedProjectId: string | null;
  onSelectProject: (projectId: string) => void;
}

export function ProjectList({
  projects,
  isLoading,
  error,
  selectedProjectId,
  onSelectProject,
}: ProjectListProps) {
  return (
    <Panel title="projects">
      {isLoading && <p className="muted">loading…</p>}
      {error && <p className="error">{error}</p>}
      {!isLoading && !error && projects.length === 0 && <p className="muted">no projects</p>}

      <ul>
        {projects.map((project) => (
          <ProjectListItem
            key={project.projectId}
            project={project}
            isSelected={project.projectId === selectedProjectId}
            onSelect={onSelectProject}
          />
        ))}
      </ul>
    </Panel>
  );
}
