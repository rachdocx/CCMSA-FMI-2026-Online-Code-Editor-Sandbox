FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /build
COPY Runner.cs .
RUN dotnet publish Runner.cs -c Release -o /publish --no-self-contained

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
RUN apt-get update && apt-get install -y --no-install-recommends \
    python3 gcc g++ libc6-dev openjdk-21-jdk-headless nodejs util-linux procps \
    && rm -rf /var/lib/apt/lists/* \
    && useradd --user-group --home-dir /workspace --create-home --shell /usr/sbin/nologin submission
WORKDIR /app
COPY --from=build /publish/ .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Runner.dll"]
