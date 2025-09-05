FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5001

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["services/TechSub.Identity.Api/TechSub.Identity.Api.csproj", "services/TechSub.Identity.Api/"]
COPY ["shared/TechSub.Shared/TechSub.Shared.csproj", "shared/TechSub.Shared/"]

# Restore
RUN dotnet restore "services/TechSub.Identity.Api/TechSub.Identity.Api.csproj"

# Copy everything else
COPY . .

# Build
WORKDIR "/src/services/TechSub.Identity.Api"
RUN dotnet build "TechSub.Identity.Api.csproj" -c Release -o /app/build

# Publish
FROM build AS publish
RUN dotnet publish "TechSub.Identity.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Force listening on all interfaces
ENV ASPNETCORE_URLS=http://+:5001
ENV ASPNETCORE_ENVIRONMENT=Development

# Add wait script inline to avoid external dependencies
RUN echo '#!/bin/sh\n\
set -e\n\
\n\
echo "Waiting for PostgreSQL to be ready..."\n\
for i in $(seq 1 30); do\n\
    if dotnet TechSub.Identity.Api.dll 2>&1 | grep -q "Database migrations applied successfully"; then\n\
        echo "Application started successfully"\n\
        exec dotnet TechSub.Identity.Api.dll\n\
    fi\n\
    echo "Waiting for database (attempt $i/30)..."\n\
    sleep 2\n\
done\n\
\n\
echo "Starting application..."\n\
exec dotnet TechSub.Identity.Api.dll' > /app/entrypoint.sh && chmod +x /app/entrypoint.sh

ENTRYPOINT ["dotnet", "TechSub.Identity.Api.dll"]
