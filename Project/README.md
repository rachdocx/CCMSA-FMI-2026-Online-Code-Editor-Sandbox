# rach.exe | Online Code Editor & Sandbox

Write, save and run **Python, C, C++, Java and JavaScript** in your browser. Sign in with a personal Microsoft account, create a project and edit files in Monaco, the editor behind VS Code.

A project can contain several files. **Run executes the selected file on its own**, so other files in the project aren't available inside the sandbox.

Built for the *Cloud Computing using Microsoft Azure* course at the University of Bucharest.

## Architecture

![Architecture of the editor and execution worker](Assets/architecture.drawio.png)

| Component | Responsibility |
| --- | --- |
| React, TypeScript and Monaco | Display projects, edit code and show execution results. |
| Microsoft Entra ID | Signs users in and issues the access token the editor sends to the API. |
| C# API on Azure Functions | Checks file ownership, manages projects and files, and accepts execution requests. |
| Azure Blob Storage | Stores saved source files. A separate private container holds the worker deployment package. |
| Azure Cosmos DB | Stores project and file metadata, run status, output and exit codes. |
| Azure Service Bus | Holds submitted jobs until the worker is ready. |
| .NET worker on an Ubuntu VM | Listens to the queue and runs each submission in a fresh Docker container. |

## What happens when you click Run?

1. **Save and submit.** The editor saves pending changes. The API creates a run in Cosmos DB, sends a snapshot of the code to Service Bus and returns a run ID. Editing the file again won't change a job already in the queue.
2. **Pick up the job.** The worker reads the message, looks up the file's language in Cosmos DB and marks the run as running. It processes one job at a time, so other submissions wait in the queue.
3. **Execute the code.** The worker starts a container from an image already on the VM. It sends the source through standard input. For example, a Python submission becomes `main.py` inside the container, where Python executes it.
4. **Return the result.** The worker captures the program's output, errors and exit code, then saves them in Cosmos DB. The editor periodically asks the API for that run ID until it has a result to display.

### What stays on the VM?

The worker and Docker keep running between submissions. The VM downloads [one image with all five language runtimes and compilers](backend/src/CodeEditor.Worker/Dockerfile) during deployment. Starting a job reuses that image, and Docker removes the job's container when it exits.

Each submission gets **30 seconds, one CPU and 1 GiB of memory**. The container runs as an unprivileged user with networking disabled. Containers share the VM's Linux kernel.

[View the networking and execution diagram](Assets/networking.drawio.png)

## Deployment

GitHub Actions deploys the components affected by a push to `main`. The frontend goes to Azure Static Web Apps and the API goes to Azure Functions.

For a worker release, GitHub Actions publishes the Docker image to Azure Container Registry and the compiled .NET worker to Blob Storage. Azure Run Command tells the running VM to download both and restart the worker. The worker runs directly on Ubuntu. Only submitted programs run inside Docker.

## Observability

The API and worker use the same **run ID** in Application Insights. Search for it in the shared Log Analytics workspace to follow a submission from the queue to the saved result.

- **Queue time** shows how long the job waited for the worker.
- **Execution time** includes container startup, compilation and the program itself.
- **Status and exit code** help distinguish a compiler or program error from a timeout or worker failure.

Run logs omit source code and program output. The editor retrieves the output from Cosmos DB.
