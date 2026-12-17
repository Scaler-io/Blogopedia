# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY shared/Blogopedia.Contracts/Blogopedia.Contracts.csproj shared/Blogopedia.Contracts/
COPY shared/Blogopedia.Hosting/Blogopedia.Hosting.csproj shared/Blogopedia.Hosting/
COPY shared/Blogopedia.Observability/Blogopedia.Observability.csproj shared/Blogopedia.Observability/
COPY services/media-service/src/MediaService.Api/MediaService.Api.csproj services/media-service/src/MediaService.Api/
COPY services/media-service/src/MediaService.Application/MediaService.Application.csproj services/media-service/src/MediaService.Application/
COPY services/media-service/src/MediaService.Domain/MediaService.Domain.csproj services/media-service/src/MediaService.Domain/
COPY services/media-service/src/MediaService.Infrastructure/MediaService.Infrastructure.csproj services/media-service/src/MediaService.Infrastructure/
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore services/media-service/src/MediaService.Api/MediaService.Api.csproj
COPY . .
RUN --mount=type=cache,id=blogopedia-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish services/media-service/src/MediaService.Api/MediaService.Api.csproj \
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
ENTRYPOINT ["dotnet", "MediaService.Api.dll"]
