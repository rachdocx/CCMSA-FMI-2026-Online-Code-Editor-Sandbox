import { useProjects } from "../../hooks/useProjects";

interface ProjectListProps{
    userId: string;
}

export function ProjectList({ userId }: ProjectListProps) {
  const projects = useProjects(userId);

  return (
    <div box-="round" shear-="top">
      <span is-="badge">projects</span>
      <ul>
        {projects.map((p) => (
          <li key={p.projectId}>
            <button size-="small">{p.name}</button>
          </li>
        ))}
      </ul>
    </div>
  );
}