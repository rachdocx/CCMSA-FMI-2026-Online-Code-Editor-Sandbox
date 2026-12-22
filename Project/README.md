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

- **Code Execution**: Run a file in a disposable **Azure Container Apps Dynamic Session** with resource and execution time limits.

- **Execution History**: Execution metadata, outputs (`stdout`/`stderr`), exit codes, and durations are logged in **Azure Cosmos DB**.

- **AI Debug Assistant**: Send failing code and error outputs to **Azure OpenAI (GPT-4o)** to get root-cause explanations and suggested fixes.

---

## Architecture Overview

The diagrams show the previous ACI deployment. The session pool replaces the ACI and Resource Manager execution path on this branch.

![Architecture Diagram](Assets/architecture.drawio.png)

### Azure Service

| Service | Role | Purpose |
|---|---|---|
| **Azure Static Web Apps** | Frontend Hosting | Hosts the React + Monaco Editor web application |
| **Azure Functions** (C# / .NET 8) | Serverless API | Handles business logic and API routes using the ASP.NET Core isolated worker model |
| **Azure Service Bus** | Message Queue | Delivers execution requests to the Worker |
| **Azure Container Apps Dynamic Sessions** | Code Execution Sandbox | Allocates one isolated session per run |
| **Azure Container Registry** | Image Repository | Stores the shared runner image with Python, GCC, Node.js and OpenJDK |
| **Azure Blob Storage** | File Storage | Stores source files under user and project prefixes (`users/{userId}/...`) |
| **Azure Cosmos DB** (NoSQL) | Database | Stores user metadata, project metadata, and execution history |
| **Microsoft Entra ID** | Identity & Auth | Handles user authentication and issues JWT access tokens |
| **Azure OpenAI Service** | AI Debugging | Uses GPT-4o to analyze compiler/runtime errors and suggest fixes |
| **Azure Application Insights** | Observability | Centralized logging, latency tracking, and error monitoring |

---

## Code Execution & Sandboxing

![Networking Diagram](Assets/networking.drawio.png)

When you click **Run**, the API checks file ownership and creates a Cosmos DB record. A Service Bus message carries the run ID, user ID and source code.

1. [RunWorker.cs](backend/src/CodeEditor.Worker/RunWorker.cs) receives the message. It loads the language from Cosmos DB and marks the run as running.
2. [SessionService.cs](backend/src/CodeEditor.Worker/Services/SessionService.cs) sends the language and source to `POST /execute?identifier={runId}`. Azure uses the run ID to assign a sandbox.
3. [Runner.cs](backend/src/CodeEditor.Runner/Runner.cs) runs inside that sandbox. It writes the file and executes a fixed command as an unprivileged user. Compilation and execution share 30 seconds. The HTTP response contains the exit code, timeout flag and up to 20,000 characters of combined output.
4. The session service asks Azure to stop the sandbox. The worker saves the result through [RunRepository.cs](backend/src/CodeEditor.Execution/RunRepository.cs). The editor polls `GET /api/runs/{runId}` to display it.

The API reports overdue pending runs as expired when read. Service Bus redelivery can repeat an execution.

### Session pool setup

- Build the [runner image](backend/src/CodeEditor.Runner/Dockerfile) for Linux AMD64 using its directory as the build context. Push it to Azure Container Registry. Updating the Worker alone does not update the image.
- In a **Workload Profiles** environment, create a **CustomContainer** session pool with egress disabled, target port `8080`, 1 CPU and 2 GiB RAM. Use a dedicated registry pull identity. The runner accepts `GET /health` and one `POST /execute` per session. Set the fallback cooldown to 300 seconds. Ready sessions consume credits.
- Assign **Azure ContainerApps Session Executor** on the pool to the Worker identity and any local developer testing the pool. Set `Sessions__Endpoint` on the Worker to the pool management endpoint. For local development set `Sessions__Credential` to `cli`. In Azure set `AZURE_CLIENT_ID` to the Worker identity client ID and leave `Sessions__Credential` unset.
- Keep the existing Service Bus and Cosmos DB settings. No session credentials belong in the frontend or the runner image.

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
| GET | `/projects` | List the current user's projects, with their files | ✅ |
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
- **Compute & Queue**: Azure Container Apps Dynamic Sessions, Azure Service Bus, Azure Container Registry (ACR)
- **AI & Observability**: Azure OpenAI (GPT-4o), Azure Application Insights
- **CI/CD**: GitHub Actions

