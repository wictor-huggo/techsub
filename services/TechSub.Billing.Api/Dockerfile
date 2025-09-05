FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5003

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["services/TechSub.Billing.Api/TechSub.Billing.Api.csproj", "services/TechSub.Billing.Api/"]
COPY ["shared/TechSub.Shared/TechSub.Shared.csproj", "shared/TechSub.Shared/"]

RUN dotnet restore "services/TechSub.Billing.Api/TechSub.Billing.Api.csproj"

COPY . .

WORKDIR "/src/services/TechSub.Billing.Api"
RUN dotnet build "TechSub.Billing.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "TechSub.Billing.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENV ASPNETCORE_URLS=http://+:5003
ENV ASPNETCORE_ENVIRONMENT=Development

ENTRYPOINT ["dotnet", "TechSub.Billing.Api.dll"]
