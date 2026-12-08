import Editor from "@monaco-editor/react";

interface CodeEditorProps {
  path: string;
  value: string;
  language: string;
  onChange?: (value: string) => void;
}

export function CodeEditor({ path, value, language, onChange }: CodeEditorProps) {
  return (
    <Editor
      height="100%"
      theme="vs-dark"
      path={path}
      language={language}
      value={value}
      onChange={(next) => onChange?.(next ?? "")}
    />
  );
}
