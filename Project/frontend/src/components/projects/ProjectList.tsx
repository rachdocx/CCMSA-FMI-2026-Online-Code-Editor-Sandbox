import type { GetProjectDto } from "../../types/dto";
import { Panel } from "../common/Panel";
import { ProjectListItem } from "./ProjectListItem";

interface ProjectListProps {
  projects: GetProjectDto[];
  selectedProjectId: string | null;
  onSelectProject: (projectId: string) => void;
  onDeleteProject: (projectId: string) => void;
}

export function ProjectList({ projects, selectedProjectId, onSelectProject, onDeleteProject }: ProjectListProps) {
  return (
    <Panel title="Your Projects">
      {projects.length === 0 && <p className="muted">no projects</p>}
      <ul>
        {projects.map((project) => (
       
          <ProjectListItem
            key={project.projectId}
            project={project}
            isSelected={project.projectId === selectedProjectId}
            onSelect={onSelectProject}
            onDelete={onDeleteProject}
          />
        ))}
      </ul>
    </Panel>
  );
}
