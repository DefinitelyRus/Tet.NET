FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY *.slnx ./
COPY src/Swarm.Core/Swarm.Core.csproj src/Swarm.Core/
COPY src/Swarm.Tools.Hid/Swarm.Tools.Hid.csproj src/Swarm.Tools.Hid/
COPY src/Swarm.Api/Swarm.Api.csproj src/Swarm.Api/
COPY src/Swarm.Cli/Swarm.Cli.csproj src/Swarm.Cli/
COPY tests/Swarm.Tests/Swarm.Tests.csproj tests/Swarm.Tests/
RUN dotnet restore src/Swarm.Api/Swarm.Api.csproj

COPY . .
RUN dotnet publish src/Swarm.Api/Swarm.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends git curl \
    && rm -rf /var/lib/apt/lists/*

ENV DOTNET_RUNNING_IN_CONTAINER=true
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "Swarm.Api.dll"]
