FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /build
COPY Runner.cs .
RUN dotnet publish Runner.cs -c Release -o /publish --no-self-contained

FROM mcr.microsoft.com/dotnet/runtime:10.0-noble
RUN apt-get update && apt-get install -y --no-install-recommends \
    python3 gcc g++ libc6-dev openjdk-21-jdk-headless nodejs \
    && rm -rf /var/lib/apt/lists/* \
    && useradd --uid 10001 --user-group --home-dir /workspace --create-home --shell /usr/sbin/nologin submission
COPY --from=build /publish/ /app/
ENV HOME=/workspace DOTNET_EnableDiagnostics=0
USER submission
WORKDIR /workspace
ENTRYPOINT ["dotnet", "/app/Runner.dll"]
