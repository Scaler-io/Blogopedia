# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY shared/Blogopedia.Contracts/Blogopedia.Contracts.csproj shared/Blogopedia.Contracts/
COPY shared/Blogopedia.Hosting/Blogopedia.Hosting.csproj shared/Blogopedia.Hosting/
COPY shared/Blogopedia.Observability/Blogopedia.Observability.csproj shared/Blogopedia.Observability/
COPY services/notification-service/src/NotificationService.Api/NotificationService.Api.csproj services/notification-service/src/NotificationService.Api/
COPY services/notification-service/src/NotificationService.Application/NotificationService.Application.csproj services/notification-service/src/NotificationService.Application/
COPY services/notification-service/src/NotificationService.Domain/NotificationService.Domain.csproj services/notification-service/src/NotificationService.Domain/
COPY services/notification-service/src/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj services/notification-service/src/NotificationService.Infrastructure/
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore services/notification-service/src/NotificationService.Api/NotificationService.Api.csproj
COPY . .
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish services/notification-service/src/NotificationService.Api/NotificationService.Api.csproj \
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
ENTRYPOINT ["dotnet", "NotificationService.Api.dll"]
