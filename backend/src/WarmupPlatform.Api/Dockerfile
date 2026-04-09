FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/WarmupPlatform.Api/WarmupPlatform.Api.csproj", "src/WarmupPlatform.Api/"]
COPY ["src/WarmupPlatform.InstanceManager/WarmupPlatform.InstanceManager.csproj", "src/WarmupPlatform.InstanceManager/"]
COPY ["src/WarmupPlatform.ProfileManager/WarmupPlatform.ProfileManager.csproj", "src/WarmupPlatform.ProfileManager/"]
COPY ["src/WarmupPlatform.Orchestrator/WarmupPlatform.Orchestrator.csproj", "src/WarmupPlatform.Orchestrator/"]
COPY ["src/WarmupPlatform.DialogEngine/WarmupPlatform.DialogEngine.csproj", "src/WarmupPlatform.DialogEngine/"]
COPY ["src/WarmupPlatform.BehaviorSimulator/WarmupPlatform.BehaviorSimulator.csproj", "src/WarmupPlatform.BehaviorSimulator/"]
COPY ["src/WarmupPlatform.FlowExecutors/WarmupPlatform.FlowExecutors.csproj", "src/WarmupPlatform.FlowExecutors/"]
COPY ["src/WarmupPlatform.EvolutionAdapter/WarmupPlatform.EvolutionAdapter.csproj", "src/WarmupPlatform.EvolutionAdapter/"]
COPY ["src/WarmupPlatform.Shared/WarmupPlatform.Shared.csproj", "src/WarmupPlatform.Shared/"]
RUN dotnet restore "src/WarmupPlatform.Api/WarmupPlatform.Api.csproj"
COPY . .
RUN dotnet publish "src/WarmupPlatform.Api/WarmupPlatform.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WarmupPlatform.Api.dll"]
