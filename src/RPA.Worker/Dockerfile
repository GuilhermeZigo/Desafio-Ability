# ── Stage 1: Build ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Environment variables to skip analyzers and avoid path length issues
ENV NUGET_XMLDOC_MODE=skip
ENV DOTNET_SKIP_FIRST_TIME_EXPERIENCE=true
ENV TreatWarningsAsErrors=false
ENV EnableAnalyzersOnBuild=false
ENV EnforceCodeStyleInBuild=false

COPY ["RPA.Worker.csproj", "."]
RUN dotnet restore RPA.Worker.csproj

COPY . .
RUN dotnet publish RPA.Worker.csproj -c Release -o /app/publish -p:EnableAnalyzersOnBuild=false -p:EnforceCodeStyleInBuild=false

# ── Stage 2: Runtime ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app

# Cria o diretório do banco (volume será montado aqui)
RUN mkdir -p /data

COPY --from=build /app/publish .

# Usuário não-root por boas práticas de segurança
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app /data
USER appuser

ENTRYPOINT ["dotnet", "RPA.Worker.dll"]
