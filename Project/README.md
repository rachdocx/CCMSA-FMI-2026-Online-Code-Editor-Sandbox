# Online Code Editor & Sandbox

Project for "Cloud Computing using Microsoft Azure", completed as part of the BSc in Computer Science curriculum at the University of Bucharest third year, first semester.

---

## Overview

A browser-based code editor and execution sandbox that allows users to write, run, and manage multi-file projects in multiple languages.

The API runs on Azure Functions. An Ubuntu VM runs [a .NET background service](backend/src/CodeEditor.Worker/QueueListener.cs) under systemd. Each submission gets a separate Docker container. The worker has no public HTTP endpoint.

**Access and isolation.** Any signed-in personal Microsoft account with the delegated API scope can submit code. Docker containers share the VM kernel. A compromised kernel could expose the host and its managed identity.

---

## Functional Requirements

- **Authentication**: Sign-up, login, and session handling via **Microsoft Entra ID** with JWT bearer tokens.

- **Project Management**: Create, list, rename, and delete projects configured for specific languages (Python, C/C++, JavaScript, Java and more).

- **File Management**: Create, edit, rename, and delete files/folders within a virtual tree. In-browser editing with the **Monaco Editor** component (the one Visual Studio Code uses). Code files are saved in **Azure Blob Storage**.

- **Code Execution**: Run a file in a disposable Linux container with resource and execution time limits.

- **Execution History**: Execution metadata, outputs (`stdout`/`stderr`), exit codes, and statuses are stored in **Azure Cosmos DB**.

- **AI Debug Assistant (planned)**: Send failing code and error outputs to **Azure OpenAI (GPT-4o)** to get root-cause explanations and suggested fixes.

---

## VM architecture

![Architecture Diagram](Assets/architecture.drawio.png)

### What happens when you click Run?

1. The browser sends the current editor contents to the API. The API validates the Entra token and file ownership, creates a queued run in Cosmos DB and returns a run ID after sending the job to Service Bus.
2. A .NET background service on the VM receives the run ID, user ID and source from the `run-jobs` queue. It loads the language from Cosmos DB and marks the run as running. The VM makes the connection to Service Bus, so the worker needs no public HTTP endpoint.
3. The worker starts one disposable Docker container from a locally cached [runner image](backend/src/CodeEditor.Worker/Dockerfile). The same image supports Python, JavaScript, Java, C and C++. The VM pulls it from Azure Container Registry (ACR) at release time.
4. The worker selects a fixed command for the language and pipes the source directly into the container. The container writes it to a temporary file and runs the compiler or interpreter as an unprivileged user. The worker gives Docker 30 seconds including startup, compilation and execution. It records the exit code and up to 20,000 characters of combined output.
5. The worker removes the container even on failure, saves the result through [RunRepository.cs](backend/src/CodeEditor.Execution/RunRepository.cs) and completes the message. The editor polls `GET /api/runs/{runId}` for the result. Service Bus can redeliver a job.

![VM networking and execution sequence](Assets/networking.drawio.png)

### Infrastructure

| Resource | Purpose |
|---|---|
| Static Web Apps (Free) | Hosts React and Monaco. Microsoft Entra ID handles personal Microsoft account sign-in. |
| Azure Functions (Flex Consumption) | Runs the .NET 10 HTTP API. Its managed identity can send jobs, access source files and update the database. |
| Blob Storage | Keeps saved files in the private `source-files` container. The separate private `worker-releases` container holds the self-contained Linux worker archive. A separate account holds the Functions host data and deployment package. |
| Cosmos DB for NoSQL | The `CodeEditor` database shares 400 RU/s across `Projects` and `Runs`. The partition keys are `/UserId` for Projects and `/userId` for Runs. The casing matches each model’s JSON. |
| Service Bus (Basic) | Holds jobs for up to five minutes. Submissions can expire while the VM is offline. |
| Ubuntu 24.04 VM | Hosts the .NET service and Docker. Its identity can receive jobs, update `Runs` read the worker archive and pull images. An NSG denies inbound connections. A static IPv4 address provides outbound connectivity. |
| Container Registry (Basic) | Stores only the five-language runtime image, tagged with the Git commit. |
| Application Insights | Separate API and worker telemetry resources share a Log Analytics workspace. The worker authenticates its exporter with the VM identity. |

### Deploying to a new subscription

[Download the ARM template](infra/main.json). It creates infrastructure in a resource group. Application releases, Entra registrations, DNS and migration of existing files or database records are separate steps.

**Check cost first.** The default `deployVm=false` skips the VM, disk and networking. The registry still has a base charge. Storage, messages, logs and other usage can cost credits. Keep Cosmos DB free tier enabled if available. Check the [Azure calculator](https://azure.microsoft.com/pricing/calculator/) for the chosen region and configure a budget alert before creating resources.

1. In the new subscription’s Entra directory, register a new API and a single-page app supporting personal Microsoft accounts. Expose a delegated API scope and grant the SPA access. Keep the two client IDs and full scope URI.
2. In the Azure portal, open **Deploy a custom template → Build your own template in the editor → Load file**. Choose `infra/main.json`, save and select a fresh resource group. The deploying account needs resource creation and role assignment permissions. Use incremental deployment.
3. Set the parameters below. Check **Review + create** for regional availability and quota. After deployment open **Resource group → Deployments → Outputs** for the generated names and endpoints.
4. Register the `frontendOrigin` URL as a SPA redirect URI. The template includes that origin in API CORS. For a custom domain, also configure DNS, bind the domain in Static Web Apps and register its redirect URI.
5. Update the GitHub Actions settings below before publishing. Use fresh credentials from this deployment.

| Parameter | Value |
|---|---|
| `prefix` | Defaults to `rgab80`. Choose a new lowercase alphanumeric prefix if a global name is taken. |
| `githubSubjectPrefix` | Copy the exact `sub_claim_prefix` from the repository’s [OIDC configuration](https://api.github.com/repos/rachdocx/CCMSA-FMI-2026-Online-Code-Editor-Sandbox/actions/oidc/customization/sub). For this repository use `repo:rachdocx@184566220/CCMSA-FMI-2026-Online-Code-Editor-Sandbox@1455830627`. ARM appends the main branch restriction. |
| `apiAudience` | API application client ID used as the token audience |
| `location` / `frontendLocation` | `swedencentral` / `eastus2` by default |
| `customOrigin` | Optional HTTPS origin without a trailing slash |
| `cosmosFreeTier` | Defaults to true. If the subscription's slot is taken, review pricing before enabling paid throughput. |
| `deployVm` | Set true when ready to create the worker VM. The VM must be running for deployment. |
| `vmSize` / `sshPublicKey` | Default `Standard_B2als_v2` with a 32 GiB Standard SSD. Supply an SSH **public** key when enabling the VM. SSH ingress stays closed. |

### Release from GitHub Actions

In the existing repository open **Settings → Secrets and variables → Actions**. Populate these entries before running the workflows on `main`.

| Repository variable | Value |
|---|---|
| `API_APP_NAME` | ARM output `apiName` |
| `VITE_API_BASE_URL` | ARM output `apiBaseUrl`, including `/api` |
| `VITE_ENTRA_CLIENT_ID` | New SPA application client ID |
| `VITE_ENTRA_API_SCOPE` | Full delegated scope, e.g. `api://<api-client-id>/access_as_user` |
| `VITE_ENTRA_REDIRECT_URI` | Exact registered SPA URL, including its trailing slash |
| `RELEASE_REGISTRY` | ARM output `registryLoginServer`, without a URL scheme |
| `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` | Same-named ARM outputs for GitHub OIDC. The client ID belongs to the publisher identity. |
| `WORKER_RESOURCE_GROUP`, `WORKER_VM`, `WORKER_STORAGE_ACCOUNT` | Same-named ARM outputs for the target group, VM and storage account. |

| Repository secret | Source |
|---|---|
| `API_PUBLISH_PROFILE` | New API Function App → Download publish profile. SCM publishing is enabled for this workflow. |
| `FRONTEND_DEPLOYMENT_TOKEN` | New Static Web App → Manage deployment token |

### Deploy the worker

Run **Deploy VM worker** on main after the VM has finished starting. Run **Deploy API** and **Deploy frontend** for a fresh environment. Protect main because the deployment identity can execute commands as root on the worker VM.

1. [GitHub Actions](../.github/workflows/worker.yml) builds the runtime image and tests all five languages. Pull requests end after testing and packaging.
2. On main, GitHub signs in using OIDC. It pushes `runner:<commit>` to ACR and uploads the Linux worker to `worker-releases/worker.tar.gz` in Blob Storage.
3. Azure Run Command runs [deploy-worker.sh](infra/deploy-worker.sh) on the VM. The VM uses its own identity to download the package and matching image. The script verifies the archive checksum, installs the worker and restarts the systemd service. A failed startup switches back to the previous installation when available.
4. The worker starts automatically after a reboot. If the VM was deallocated during a release, start it and rerun the workflow. A successful deployment checks the service process. Verify execution separately below.

To inspect the deployment, use **VM → Run command → RunShellScript**.

```sh
readlink /opt/editor/current
systemctl is-active editor-worker
journalctl -u editor-worker -n 40 --no-pager
```

### Verify execution

Run `dotnet test backend/tests/CodeEditor.Tests -c Release` from the Project directory. Linux integration tests require a local runner image and Docker running Linux containers. Build with `docker build -t editor-runner:local - < backend/src/CodeEditor.Worker/Dockerfile` and set `TEST_RUNNER_IMAGE` to `editor-runner:local` to include them. CI supplies this automatically.

Sign in to the new frontend and run `print("hello")` in a Python file. Confirm the API returns a run ID, Cosmos DB records a finished run and the editor shows `hello`. Repeat for JavaScript, Java, C and C++. Check a compiler error and a timeout. Confirm no `editor-run-` container remains after completion. Test before opening access to other users.

[DockerRunner.cs](backend/src/CodeEditor.Worker/Services/DockerRunner.cs) disables networking, drops capabilities and limits each job to one CPU, 1 GiB and 128 processes. Only temporary directories are writable. The worker controls Docker and must be trusted. Submissions receive neither the Docker socket nor Azure credentials.

**After a demo**, stop the VM in the portal and verify **Stopped (deallocated)**. Disk, static IP and registry charges can continue. Switching `deployVm` back to false during incremental deployment leaves existing resources running.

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
| POST | `/projects/{projectId}/files/{fileId}/run` | Queue the editor contents | ✅ |
| GET | `/runs/{runId}` | Read run status and output | ✅ |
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
- **Backend**: C# (.NET 10 Isolated Worker, ASP.NET Core) on Azure Functions
- **Auth**: Microsoft Entra ID (MSAL, JWT validation)
- **Data & Storage**: Azure Cosmos DB (NoSQL), Azure Blob Storage
- **Compute & Queue**: Ubuntu VM with a .NET worker and Docker, Azure Service Bus, Azure Container Registry (ACR)
- **AI & Observability**: Azure Application Insights, Azure OpenAI (planned)
- **CI/CD**: GitHub Actions

