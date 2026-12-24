ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY IdentityService/IdentityService.Api/IdentityService.Api.csproj IdentityService/IdentityService.Api/
COPY IdentityService/IdentityService.Application/IdentityService.Application.csproj IdentityService/IdentityService.Application/
COPY IdentityService/IdentityService.Domain/IdentityService.Domain.csproj IdentityService/IdentityService.Domain/
COPY IdentityService/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj IdentityService/IdentityService.Infrastructure/
COPY IdentityService/IdentityService.Infrastructure.Database/IdentityService.Infrastructure.Database.csproj IdentityService/IdentityService.Infrastructure.Database/
COPY corevia-kit/LICENSE.txt corevia-kit/README.md corevia-kit/
COPY corevia-kit/packages/DatabaseConnection/ corevia-kit/packages/DatabaseConnection/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore IdentityService/IdentityService.Api/IdentityService.Api.csproj --configfile /run/secrets/nuget_config

COPY . .
RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet publish IdentityService/IdentityService.Api/IdentityService.Api.csproj -c Release -o /app/publish --configfile /run/secrets/nuget_config

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5270
ENV ASPNETCORE_URLS=http://+:5270
ENTRYPOINT ["dotnet", "IdentityService.Api.dll"]
