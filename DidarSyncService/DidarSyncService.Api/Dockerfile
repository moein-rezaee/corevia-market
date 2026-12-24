ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_SOURCE=http://nexus.example.invalid:8081/repository/nuget-hosted/index.json
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
    NUGET_XMLDOC_MODE=skip

# Copy NuGet.config first to force restore through the internal Nexus source.
COPY NuGet.config .
RUN dotnet nuget update source NexusHosted --source "${NUGET_SOURCE}" --allow-insecure-connections --configfile ./NuGet.config

COPY Corevia.sln .
COPY global.json .
COPY shared/BusinessId/BusinessId.csproj shared/BusinessId/
COPY shared/CDCExtension/CDCExtension.csproj shared/CDCExtension/
COPY shared/CacheService/CacheService.csproj shared/CacheService/
COPY shared/ConfigCenterExtension/ConfigCenterExtension.csproj shared/ConfigCenterExtension/
COPY shared/ConfigLoaderExtension/ConfigLoaderExtension.csproj shared/ConfigLoaderExtension/
COPY shared/DataSyncExtension/DataSyncExtension.csproj shared/DataSyncExtension/
COPY shared/ErrorHandling/ErrorHandling.csproj shared/ErrorHandling/
COPY shared/EventBus/EventBus.csproj shared/EventBus/
COPY shared/HttpClientRestExtension/HttpClientRestExtension.csproj shared/HttpClientRestExtension/
COPY shared/JwtSecurityExtension/JwtSecurityExtension.csproj shared/JwtSecurityExtension/
COPY shared/Logging/Logging.csproj shared/Logging/
COPY shared/MessagingProvider/MessagingProvider.csproj shared/MessagingProvider/
COPY shared/ProviderPolicy/ProviderPolicy.csproj shared/ProviderPolicy/
COPY shared/PushNotificationExtension/PushNotificationExtension.csproj shared/PushNotificationExtension/
COPY shared/SecretStoreExtension/SecretStoreExtension.csproj shared/SecretStoreExtension/
COPY shared/SepidarExtension/SepidarExtension.csproj shared/SepidarExtension/
COPY shared/ServiceAuthExtension/ServiceAuthExtension.csproj shared/ServiceAuthExtension/
COPY shared/ServiceDiscoveryExtension/ServiceDiscoveryExtension.csproj shared/ServiceDiscoveryExtension/
COPY shared/SmsProvider/SmsProvider.csproj shared/SmsProvider/
COPY shared/Swagger/Swagger.csproj shared/Swagger/
COPY DidarSyncService/DidarSyncService.Api/DidarSyncService.Api.csproj DidarSyncService/DidarSyncService.Api/
COPY DidarSyncService/DidarSyncService.Application/DidarSyncService.Application.csproj DidarSyncService/DidarSyncService.Application/
COPY DidarSyncService/DidarSyncService.Domain/DidarSyncService.Domain.csproj DidarSyncService/DidarSyncService.Domain/
COPY DidarSyncService/DidarSyncService.Infrastructure/DidarSyncService.Infrastructure.csproj DidarSyncService/DidarSyncService.Infrastructure/
COPY DidarSyncService/DidarSyncService.Infrastructure.Didar/DidarSyncService.Infrastructure.Didar.csproj DidarSyncService/DidarSyncService.Infrastructure.Didar/
COPY DidarSyncService/DidarSyncService.Infrastructure.Sepidar/DidarSyncService.Infrastructure.Sepidar.csproj DidarSyncService/DidarSyncService.Infrastructure.Sepidar/

RUN dotnet restore DidarSyncService/DidarSyncService.Api/DidarSyncService.Api.csproj --configfile ./NuGet.config

COPY shared/ shared/
COPY DidarSyncService/ DidarSyncService/
RUN dotnet publish DidarSyncService/DidarSyncService.Api/DidarSyncService.Api.csproj -c Release --no-restore -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5276
ENV ASPNETCORE_URLS=http://+:5276
ENTRYPOINT ["dotnet", "DidarSyncService.Api.dll"]
