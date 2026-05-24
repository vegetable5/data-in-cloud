FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY CarSalon.sln ./
COPY CarSalon.Api/CarSalon.Api.csproj CarSalon.Api/
COPY CarSalon.Dal/CarSalon.Dal.csproj CarSalon.Dal/
COPY CarSalon.Orchestrator/CarSalon.Orchestrator.csproj CarSalon.Orchestrator/
COPY CarSalon.Model/CarSalon.Model.csproj CarSalon.Model/
COPY CarSalon.UnitTests/CarSalon.UnitTests.csproj CarSalon.UnitTests/
COPY CarSalon.IntegrationTests/CarSalon.IntegrationTests.csproj CarSalon.IntegrationTests/
RUN dotnet restore CarSalon.Api/CarSalon.Api.csproj

COPY . .
RUN dotnet publish CarSalon.Api/CarSalon.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CarSalon.Api.dll"]
