ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY SepidarGateway/SepidarGateway.Api/SepidarGateway.Api.csproj SepidarGateway/SepidarGateway.Api/
COPY SepidarGateway/SepidarGateway.Application/SepidarGateway.Application.csproj SepidarGateway/SepidarGateway.Application/
COPY SepidarGateway/SepidarGateway.Domain/SepidarGateway.Domain.csproj SepidarGateway/SepidarGateway.Domain/
COPY SepidarGateway/SepidarGateway.Infrastructure/SepidarGateway.Infrastructure.csproj SepidarGateway/SepidarGateway.Infrastructure/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore SepidarGateway/SepidarGateway.Api/SepidarGateway.Api.csproj --configfile /run/secrets/nuget_config

COPY . .
RUN dotnet publish SepidarGateway/SepidarGateway.Api/SepidarGateway.Api.csproj -c Release -o /app/publish --no-restore

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5090
ENV ASPNETCORE_URLS=http://+:5090
ENTRYPOINT ["dotnet", "SepidarGateway.Api.dll"]
