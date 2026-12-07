interface EditorToolbarProps {
  fileName: string;
  isDirty: boolean;
  isSaving: boolean;
  error: string | null;
  onSave: () => void;
  onDelete: () => void;
}

export function EditorToolbar({ fileName, isDirty, isSaving, error, onSave, onDelete }: EditorToolbarProps) {
  return (
    <div className="editor-toolbar">
      <span className="editor-toolbar__name">
        {fileName}
        {isDirty && <span className="muted"> • unsaved</span>}
      </span>
      {error && <span className="error">{error}</span>}
      <button size-="small" onClick={onDelete}>
        {"delete"}
      </button>
      <button size-="small" onClick={onSave} disabled={!isDirty || isSaving}>
        {isSaving ? "saving…" : "save"}
      </button>
    </div>
  );
}
