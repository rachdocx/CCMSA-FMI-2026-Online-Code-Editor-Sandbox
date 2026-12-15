import { useExecution } from "../../hooks/useExecution";
import type { GetFileContentDto } from "../../types/dto";
import { CodeEditor } from "./CodeEditor";
import { EditorToolbar } from "./EditorToolbar";
import { ExecutionOutput } from "./ExecutionOutput";
import { toMonacoLanguage } from "./monacoLanguage";

interface EditorPaneProps {
  accountId?: string;
  projectId: string;
  file: GetFileContentDto;
  code: string;
  onChange: (code: string) => void;
  isSaving: boolean;
  onSave: () => void;
  onDelete: () => void;
  saveEdits: () => Promise<void>;
}

export function EditorPane(props: EditorPaneProps) {
  const { accountId, projectId, file, code, isSaving } = props;
  const { execution, isRunning, handleRun, handleRetry } = useExecution(accountId, projectId, file.fileId);

  function run() {
    const hasChanges = code !== file.content;
    return handleRun(code, hasChanges ? props.saveEdits : undefined);
  }

  return (
    <div className="editor-pane">
      <EditorToolbar
        fileName={file.name}
        isRunning={isRunning}
        isBusy={isSaving || isRunning}
        onSave={props.onSave}
        onDelete={props.onDelete}
        onRun={run}
      />
      <div className="editor-pane__editor">
        <CodeEditor path={file.fileId} value={code} language={toMonacoLanguage(file.language)} onChange={props.onChange} />
      </div>
      {execution && <ExecutionOutput execution={execution} onRetry={handleRetry} />}
    </div>
  );
}
