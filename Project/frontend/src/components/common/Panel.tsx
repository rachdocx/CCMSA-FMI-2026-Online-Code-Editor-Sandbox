import type { ReactNode } from "react";

interface PanelProps {
  title: string;
  children: ReactNode;
}

export function Panel({ title, children }: PanelProps) {
  return (
    <section box-="round" shear-="top">
      <span is-="badge">{title}</span>
      {children}
    </section>
  );
}
