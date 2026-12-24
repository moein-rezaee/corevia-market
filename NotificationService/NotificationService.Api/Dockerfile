ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY NotificationService/NotificationService.Api/NotificationService.Api.csproj NotificationService/NotificationService.Api/
COPY NotificationService/NotificationService.Application/NotificationService.Application.csproj NotificationService/NotificationService.Application/
COPY NotificationService/NotificationService.Domain/NotificationService.Domain.csproj NotificationService/NotificationService.Domain/
COPY NotificationService/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj NotificationService/NotificationService.Infrastructure/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore NotificationService/NotificationService.Api/NotificationService.Api.csproj --configfile /run/secrets/nuget_config

# Copy the rest of the source
COPY . .
RUN dotnet publish NotificationService/NotificationService.Api/NotificationService.Api.csproj -c Release -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5260
ENV ASPNETCORE_URLS=http://+:5260
ENTRYPOINT ["dotnet", "NotificationService.Api.dll"]
