FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["TechSub.sln", "./"]
COPY ["services/TechSub.Gateway/TechSub.Gateway.csproj", "services/TechSub.Gateway/"]
COPY ["shared/TechSub.Shared/TechSub.Shared.csproj", "shared/TechSub.Shared/"]

# Restore dependencies
RUN dotnet restore "services/TechSub.Gateway/TechSub.Gateway.csproj"

# Copy everything else
COPY . .

# Build
WORKDIR "/src/services/TechSub.Gateway"
RUN dotnet build "TechSub.Gateway.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "TechSub.Gateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Development

ENTRYPOINT ["dotnet", "TechSub.Gateway.dll"]
