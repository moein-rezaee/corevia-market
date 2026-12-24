# Intentionally no `# syntax=...` line: some environments cannot reach Docker Hub to pull `docker/dockerfile:*`.
ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    NUGET_XMLDOC_MODE=skip \
    NUGET_PACKAGES=/root/.nuget/packages

COPY Corevia.sln .
COPY shared/ shared/
COPY OrderService/OrderService.Api/OrderService.Api.csproj OrderService/OrderService.Api/
COPY OrderService/OrderService.Application/OrderService.Application.csproj OrderService/OrderService.Application/
COPY OrderService/OrderService.Domain/OrderService.Domain.csproj OrderService/OrderService.Domain/
COPY OrderService/OrderService.Infrastructure/OrderService.Infrastructure.csproj OrderService/OrderService.Infrastructure/
COPY OrderService/OrderService.Infrastructure.SepidarDB/OrderService.Infrastructure.SepidarDB.csproj OrderService/OrderService.Infrastructure.SepidarDB/
COPY OrderService/OrderService.Infrastructure.SepidarRest/OrderService.Infrastructure.SepidarRest.csproj OrderService/OrderService.Infrastructure.SepidarRest/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore OrderService/OrderService.Api/OrderService.Api.csproj --configfile /run/secrets/nuget_config

COPY OrderService/ OrderService/
RUN dotnet publish OrderService/OrderService.Api/OrderService.Api.csproj -c Release -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5271
ENV ASPNETCORE_URLS=http://+:5271
ENTRYPOINT ["dotnet", "OrderService.Api.dll"]
