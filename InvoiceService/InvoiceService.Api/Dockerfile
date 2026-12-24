# Intentionally no `# syntax=...` line: some environments cannot reach Docker Hub to pull `docker/dockerfile:*`.
ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY InvoiceService/InvoiceService.Api/InvoiceService.Api.csproj InvoiceService/InvoiceService.Api/
COPY InvoiceService/InvoiceService.Application/InvoiceService.Application.csproj InvoiceService/InvoiceService.Application/
COPY InvoiceService/InvoiceService.Domain/InvoiceService.Domain.csproj InvoiceService/InvoiceService.Domain/
COPY InvoiceService/InvoiceService.Infrastructure/InvoiceService.Infrastructure.csproj InvoiceService/InvoiceService.Infrastructure/
COPY InvoiceService/InvoiceService.Infrastructure.SepidarDB/InvoiceService.Infrastructure.SepidarDB.csproj InvoiceService/InvoiceService.Infrastructure.SepidarDB/
COPY InvoiceService/InvoiceService.Infrastructure.SepidarRest/InvoiceService.Infrastructure.SepidarRest.csproj InvoiceService/InvoiceService.Infrastructure.SepidarRest/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore InvoiceService/InvoiceService.Api/InvoiceService.Api.csproj --configfile /run/secrets/nuget_config

COPY . .
RUN dotnet publish InvoiceService/InvoiceService.Api/InvoiceService.Api.csproj -c Release -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5272
ENV ASPNETCORE_URLS=http://+:5272
ENTRYPOINT ["dotnet", "InvoiceService.Api.dll"]
