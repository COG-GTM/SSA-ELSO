# ============================================================================
# EventService Dockerfile — multi-stage build (STIG-compliant)
# ============================================================================

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files first for layer caching
COPY EventService.sln .
COPY EventService.Api/EventService.Api.csproj EventService.Api/
COPY EventService.Core/EventService.Core.csproj EventService.Core/
COPY EventService.Data/EventService.Data.csproj EventService.Data/
COPY EventService.Model/EventService.Model.csproj EventService.Model/
COPY EventService.Tests/EventService.Tests.csproj EventService.Tests/

# Restore dependencies
RUN dotnet restore

# Copy all source code
COPY . .

# Build release
RUN dotnet publish EventService.Api/EventService.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Runtime (minimal image)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# STIG: Run as non-root user
RUN addgroup --system --gid 1001 appgroup && \
    adduser --system --uid 1001 --ingroup appgroup appuser

# Copy published output
COPY --from=build /app/publish .

# STIG: Set ownership to non-root user
RUN chown -R appuser:appgroup /app

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Set environment
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "EventService.Api.dll"]
