FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5002

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["services/TechSub.Subscriptions.Api/TechSub.Subscriptions.Api.csproj", "services/TechSub.Subscriptions.Api/"]
COPY ["shared/TechSub.Shared/TechSub.Shared.csproj", "shared/TechSub.Shared/"]

RUN dotnet restore "services/TechSub.Subscriptions.Api/TechSub.Subscriptions.Api.csproj"

COPY . .

WORKDIR "/src/services/TechSub.Subscriptions.Api"
RUN dotnet build "TechSub.Subscriptions.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "TechSub.Subscriptions.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENV ASPNETCORE_URLS=http://+:5002
ENV ASPNETCORE_ENVIRONMENT=Development

ENTRYPOINT ["dotnet", "TechSub.Subscriptions.Api.dll"]
