interface EditorToolbarProps {
  fileName: string;
  onSave: () => void;
  onDelete: () => void;
}

export function EditorToolbar({ fileName, onSave, onDelete }: EditorToolbarProps) {
  return (
    <div className="editor-toolbar">
      <span className="editor-toolbar__name">{fileName}</span>
      <button size-="small" onClick={onDelete}>
        delete
      </button>
      <button size-="small" onClick={onSave}>
        save
      </button>
    </div>
  );
}
