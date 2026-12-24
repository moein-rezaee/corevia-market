ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY CatalogService/CatalogService.Api/CatalogService.Api.csproj CatalogService/CatalogService.Api/
COPY CatalogService/CatalogService.Application/CatalogService.Application.csproj CatalogService/CatalogService.Application/
COPY CatalogService/CatalogService.Domain/CatalogService.Domain.csproj CatalogService/CatalogService.Domain/
COPY CatalogService/CatalogService.Infrastructure/CatalogService.Infrastructure.csproj CatalogService/CatalogService.Infrastructure/
COPY CatalogService/CatalogService.Infrastructure.SepidarRest/CatalogService.Infrastructure.SepidarRest.csproj CatalogService/CatalogService.Infrastructure.SepidarRest/
COPY CatalogService/CatalogService.Infrastructure.SepidarDB/CatalogService.Infrastructure.SepidarDB.csproj CatalogService/CatalogService.Infrastructure.SepidarDB/
RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore CatalogService/CatalogService.Api/CatalogService.Api.csproj --configfile /run/secrets/nuget_config

COPY . .
RUN dotnet publish CatalogService/CatalogService.Api/CatalogService.Api.csproj -c Release -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5267
ENV ASPNETCORE_URLS=http://+:5267
ENTRYPOINT ["dotnet", "CatalogService.Api.dll"]
