import Editor from "@monaco-editor/react";

interface CodeEditorProps {
  value: string;
  language: string;
  onChange?: (value: string) => void;
}

export function CodeEditor({ value, language, onChange }: CodeEditorProps) {
  return (
    <Editor
      height="100%"
      theme="vs-dark"
      language={language}
      value={value}
      onChange={(next) => onChange?.(next ?? "")}
    />
  );
}
