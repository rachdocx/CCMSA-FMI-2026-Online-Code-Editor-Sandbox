# rach.exe | Online Code Editor

A browser-based editor for Python, C, C++, Java and JavaScript. Built for the Cloud Computing using Microsoft Azure course at the University of Bucharest.

Sign in with a Microsoft account, create a project and edit files in Monaco. Blob Storage holds the saved files. Cosmos DB keeps track of projects and run results.

## What happens when you click Run?

1. The API sends a copy of the current code to Azure Service Bus and gives the editor a run ID.
2. A .NET worker on an Ubuntu VM picks up the job and starts a fresh Docker container. The VM already has one image with all five languages installed.
3. The worker passes the code to the container, collects the output and saves the result in Cosmos DB. Docker removes the container when it exits.
4. The editor checks the run ID until it can display the result.

The worker stays running between jobs. Each submission gets up to 30 seconds in its own container with network access disabled.

![Architecture of the editor and execution worker](Assets/architecture.drawio.png)

[View the execution and networking diagram](Assets/networking.drawio.png)

## Deployment

GitHub Actions deploys the parts that changed when a push reaches `main`. The React frontend goes to Azure Static Web Apps and the API runs on Azure Functions.

The worker has two parts. Azure Container Registry stores the language image, and Blob Storage holds the compiled worker. GitHub Actions uses Azure Run Command to install both on the running VM and restart the worker.

## Observability

The API and worker log the same run ID to Application Insights. In the shared Log Analytics workspace, search for that ID to see when the job was queued, when the worker picked it up and how long execution took. The logs include the exit code and failures without recording source code or program output.
