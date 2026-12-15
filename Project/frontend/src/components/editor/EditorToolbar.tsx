interface EditorToolbarProps {
  fileName: string;
  isRunning: boolean;
  isBusy: boolean;
  onSave: () => void;
  onDelete: () => void;
  onRun: () => void;
}

export function EditorToolbar({
  fileName,
  isRunning,
  isBusy,
  onSave,
  onDelete,
  onRun,
}: EditorToolbarProps) {
  return (
    <div className="editor-toolbar">
      <span className="editor-toolbar__name">{fileName}</span>
      <button type="button" size-="small" disabled={isBusy} onClick={onDelete}>
        delete
      </button>
      <button type="button" size-="small" disabled={isBusy} onClick={onSave}>
        save
      </button>
      <button type="button" size-="small" disabled={isBusy} onClick={onRun}>
        {isRunning ? "Running…" : "Run"}
      </button>
    </div>
  );
}
