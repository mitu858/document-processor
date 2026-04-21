# Multi-stage build keeps the runtime image small: we only ship the published
# artifacts and the ASP.NET Core runtime, not the .NET SDK or source code.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files first so docker layer cache can reuse restore output
# across source-only changes.
COPY DocumentProcessor.sln ./
COPY src/DocumentProcessor.Api/DocumentProcessor.Api.csproj              src/DocumentProcessor.Api/
COPY src/DocumentProcessor.Application/DocumentProcessor.Application.csproj src/DocumentProcessor.Application/
COPY src/DocumentProcessor.Domain/DocumentProcessor.Domain.csproj        src/DocumentProcessor.Domain/
COPY src/DocumentProcessor.Infrastructure/DocumentProcessor.Infrastructure.csproj src/DocumentProcessor.Infrastructure/
COPY tests/DocumentProcessor.UnitTests/DocumentProcessor.UnitTests.csproj tests/DocumentProcessor.UnitTests/
COPY tools/DocumentProcessor.SeedGenerator/DocumentProcessor.SeedGenerator.csproj tools/DocumentProcessor.SeedGenerator/

RUN dotnet restore src/DocumentProcessor.Api/DocumentProcessor.Api.csproj

COPY . .
RUN dotnet publish src/DocumentProcessor.Api/DocumentProcessor.Api.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Non-root user for least-privilege at runtime.
RUN adduser --disabled-password --gecos "" --uid 1000 appuser && \
    mkdir -p /app/data /app/logs && \
    chown -R appuser:appuser /app

COPY --from=build --chown=appuser:appuser /app/publish .

USER appuser
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "DocumentProcessor.Api.dll"]
