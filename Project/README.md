# Online Code Editor & Sandbox

Project for "Cloud Computing using Microsoft Azure", completed as part of the BSc in Computer Science curriculum at the University of Bucharest third year, first semester.

---

## Overview

A browser-based code editor and execution sandbox that allows users to write, run, and manage multi-file projects in multiple languages, with integrated AI debugging. 

Code execution runs in isolated cloud containers so users don't need local compilers or runtimes installed.

---

## Functional Requirements

- **Authentication**: Sign-up, login, and session handling via **Microsoft Entra ID** with JWT bearer tokens.

- **Project Management**: Create, list, rename, and delete projects configured for specific languages (Python, C/C++, JavaScript, Java and more).

- **File Management**: Create, edit, rename, and delete files/folders within a virtual tree. In-browser editing with the **Monaco Editor** component (the one Visual Studio Code uses). Code files are saved in **Azure Blob Storage**.

- **Code Execution**: Run code with optional `stdin`. Submissions execute in isolated, disposable **Azure Container Instances** with resource and execution time limits.

- **Execution History**: Execution metadata, outputs (`stdout`/`stderr`), exit codes, and durations are logged in **Azure Cosmos DB**.

- **AI Debug Assistant**: Send failing code and error outputs to **Azure OpenAI (GPT-4o)** to get root-cause explanations and suggested fixes.

---

## Architecture Overview

![Architecture Diagram](architecture.drawio.png)

### Azure Service

| Service | Role | Purpose |
|---|---|---|
| **Azure Static Web Apps** | Frontend Hosting | Hosts the React + Monaco Editor web application |
| **Azure Functions** (C# / .NET 8) | Serverless API | Handles business logic and API routes using the ASP.NET Core isolated worker model |
| **Azure Service Bus** | Message Queue | Decouples execution requests from container provisioning |
| **Azure Container Instances** | Code Execution Sandbox | Runs untrusted user code in ephemeral, isolated Docker containers |
| **Azure Container Registry** | Image Repository | Stores runtime Docker images (Python, GCC, Node, OpenJDK) |
| **Azure Blob Storage** | File Storage | Stores source files under user and project prefixes (`users/{userId}/...`) |
| **Azure Cosmos DB** (NoSQL) | Database | Stores user metadata, project metadata, and execution history |
| **Microsoft Entra ID** | Identity & Auth | Handles user authentication and issues JWT access tokens |
| **Azure OpenAI Service** | AI Debugging | Uses GPT-4o to analyze compiler/runtime errors and suggest fixes |
| **Azure Application Insights** | Observability | Centralized logging, latency tracking, and error monitoring |

---

## Code Execution & Sandboxing

Untrusted user code is executed safely using isolated Azure Container Instances:

1. The API receives `{ language, code, stdin }` and enqueues the job to **Azure Service Bus**.
2. An ephemeral **ACI container** is spun up with the corresponding runtime image (`python:3.12-slim`, `gcc:latest`, `node:20-slim`, `openjdk:21-slim`).
3. Safety constraints applied to every execution:
   - **Timeout**: Hard cutoff at 30 seconds
   - **Memory limit**: 256 MB RAM
   - **Network**: Outbound networking completely disabled
   - **Filesystem**: Read-only root filesystem (only `/tmp` writable)
4. The container captures `stdout`, `stderr`, and exit code, stores the run record in Cosmos DB, and terminates immediately.

---

## API Endpoints

Base URL: `https://<app-name>.azurewebsites.net/api`


### Auth & User
| Method | Endpoint | Description | Status |
|---|---|---|---|
| GET | `/auth/me` | Returns current user profile from validated Entra ID token | ❌ |

### Projects
| Method | Endpoint | Description | Status |
|---|---|---|---|
| GET | `/projects/user/{userId}` | List all projects of a user, with their files (becomes `GET /projects` once the user comes from the token) | ✅ |
| POST | `/projects` | Create a new project from `{ name }` | ✅ |
| GET | `/projects/{id}` | Get project details | ✅ |
| PUT | `/projects/{id}` | Rename a project | ❌ |
| DELETE | `/projects/{id}` | Delete a project and all its file blobs | ✅ |

### Files
| Method | Endpoint | Description | Status |
|---|---|---|---|
| POST | `/projects/{projectId}/files` | Create a file from `{ name }`; the language is detected from the extension | ✅ |
| GET | `/projects/{projectId}/files/{fileId}` | Read file content | ✅ |
| PUT | `/projects/{projectId}/files/{fileId}` | Save file content from `{ content }` | ✅ |
| DELETE | `/projects/{projectId}/files/{fileId}` | Delete a file and its blob | ✅ |
| PUT | `/projects/{projectId}/files/{fileId}/rename` | Rename a file (language re-detected from the new extension) | ❌ |

### Execution & AI
| Method | Endpoint | Description | Status |
|---|---|---|---|
| POST | `/execute` | Submit code for sandboxed execution | ❌ |
| GET | `/execute/{id}` | Get status/result of an execution | ❌ |
| GET | `/execute/history?projectId={id}` | Get execution history for a project | ❌ |
| POST | `/ai/debug` | Send `{ code, language, error }` to GPT-4o for debug suggestions | ❌ |

---

## Validations


### Projects
| Validation | Frontend | Backend |
|---|---|---|
| Project name is not empty | ✅ | ❌ |
| Request body is present on create (400 otherwise) | — | ❌ |
| Unknown project returns 404 on get / delete (currently 500) | — | ❌ |
| Create button disabled while the request runs (prevents duplicate projects) | ❌ | — |
| Confirmation before deleting a project | ❌ | — |

### Files
| Validation | Frontend | Backend |
|---|---|---|
| File name is not empty | ✅ | ❌ |
| Request body is present on create / save (400 otherwise) | — | ✅ |
| Route ids are present (400 otherwise) | — | ✅ |
| Language detected from the extension (`.py` `.c` `.cpp` `.java` `.js`) | — | ✅ |
| Unknown or missing extension is rejected with 400 (currently saved with no language) | — | ❌ |
| Extension matching is case-insensitive (`Main.CPP`) | — | ❌ |
| A name without a dot is not treated as an extension (`py` → Python) | — | ❌ |
| Unknown project returns 404 on create (currently 500) | — | ❌ |
| Unknown file returns 404 on read / save | — | ✅ |
| Unknown file returns 404 on delete (currently 400) | — | ❌ |
| Create button disabled while the request runs | ❌ | — |

---

## Tech Stack

- **Frontend**: React, TypeScript, Monaco Editor
- **Backend**: C# (.NET 8 Isolated Worker, ASP.NET Core) on Azure Functions
- **Auth**: Microsoft Entra ID (MSAL, JWT validation)
- **Data & Storage**: Azure Cosmos DB (NoSQL), Azure Blob Storage
- **Compute & Queue**: Azure Container Instances (ACI), Azure Service Bus, Azure Container Registry (ACR)
- **AI & Observability**: Azure OpenAI (GPT-4o), Azure Application Insights
- **CI/CD**: GitHub Actions
