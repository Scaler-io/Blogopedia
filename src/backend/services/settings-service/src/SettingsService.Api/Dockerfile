# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY shared/Blogopedia.Contracts/Blogopedia.Contracts.csproj shared/Blogopedia.Contracts/
COPY shared/Blogopedia.Hosting/Blogopedia.Hosting.csproj shared/Blogopedia.Hosting/
COPY shared/Blogopedia.Observability/Blogopedia.Observability.csproj shared/Blogopedia.Observability/
COPY services/settings-service/src/SettingsService.Api/SettingsService.Api.csproj services/settings-service/src/SettingsService.Api/
COPY services/settings-service/src/SettingsService.Application/SettingsService.Application.csproj services/settings-service/src/SettingsService.Application/
COPY services/settings-service/src/SettingsService.Domain/SettingsService.Domain.csproj services/settings-service/src/SettingsService.Domain/
COPY services/settings-service/src/SettingsService.Infrastructure/SettingsService.Infrastructure.csproj services/settings-service/src/SettingsService.Infrastructure/
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore services/settings-service/src/SettingsService.Api/SettingsService.Api.csproj
COPY . .
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish services/settings-service/src/SettingsService.Api/SettingsService.Api.csproj \
      -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build --chown=app:app /app/publish .
ENTRYPOINT ["dotnet", "SettingsService.Api.dll"]
