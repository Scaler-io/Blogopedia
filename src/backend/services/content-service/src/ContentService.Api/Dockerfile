# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY shared/Blogopedia.Contracts/Blogopedia.Contracts.csproj shared/Blogopedia.Contracts/
COPY shared/Blogopedia.Hosting/Blogopedia.Hosting.csproj shared/Blogopedia.Hosting/
COPY shared/Blogopedia.Observability/Blogopedia.Observability.csproj shared/Blogopedia.Observability/
COPY services/content-service/src/ContentService.Api/ContentService.Api.csproj services/content-service/src/ContentService.Api/
COPY services/content-service/src/ContentService.Application/ContentService.Application.csproj services/content-service/src/ContentService.Application/
COPY services/content-service/src/ContentService.Domain/ContentService.Domain.csproj services/content-service/src/ContentService.Domain/
COPY services/content-service/src/ContentService.Infrastructure/ContentService.Infrastructure.csproj services/content-service/src/ContentService.Infrastructure/
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore services/content-service/src/ContentService.Api/ContentService.Api.csproj
COPY . .
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish services/content-service/src/ContentService.Api/ContentService.Api.csproj \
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
ENTRYPOINT ["dotnet", "ContentService.Api.dll"]
