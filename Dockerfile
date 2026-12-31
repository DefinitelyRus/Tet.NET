FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY *.slnx ./
COPY src/TetNet.Core/TetNet.Core.csproj src/TetNet.Core/
COPY src/TetNet.Tools.Hid/TetNet.Tools.Hid.csproj src/TetNet.Tools.Hid/
COPY src/TetNet.Api/TetNet.Api.csproj src/TetNet.Api/
COPY src/TetNet.Cli/TetNet.Cli.csproj src/TetNet.Cli/
COPY tests/TetNet.Tests/TetNet.Tests.csproj tests/TetNet.Tests/
RUN dotnet restore src/TetNet.Api/TetNet.Api.csproj

COPY . .
RUN dotnet publish src/TetNet.Api/TetNet.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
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

ENTRYPOINT ["dotnet", "TetNet.Api.dll"]
