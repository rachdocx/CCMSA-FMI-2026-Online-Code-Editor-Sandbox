import type { FileLanguage } from "../../types/dto";

const MONACO_LANGUAGE: Record<FileLanguage, string> = {
  Python: "python",
  C: "c",
  Cpp: "cpp",
  JavaScript: "javascript",
  Java: "java",
};

export function toMonacoLanguage(language: FileLanguage | undefined): string {
  return language ? MONACO_LANGUAGE[language] : "plaintext";
}
