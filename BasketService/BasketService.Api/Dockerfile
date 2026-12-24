ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY BasketService/BasketService.Api/BasketService.Api.csproj BasketService/BasketService.Api/
COPY BasketService/BasketService.Application/BasketService.Application.csproj BasketService/BasketService.Application/
COPY BasketService/BasketService.Domain/BasketService.Domain.csproj BasketService/BasketService.Domain/
COPY BasketService/BasketService.Infrastructure/BasketService.Infrastructure.csproj BasketService/BasketService.Infrastructure/
COPY BasketService/BasketService.Infrastructure.Postgres/BasketService.Infrastructure.Postgres.csproj BasketService/BasketService.Infrastructure.Postgres/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore BasketService/BasketService.Api/BasketService.Api.csproj --configfile /run/secrets/nuget_config

COPY . .
RUN dotnet publish BasketService/BasketService.Api/BasketService.Api.csproj -c Release -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5269
ENV ASPNETCORE_URLS=http://+:5269
ENTRYPOINT ["dotnet", "BasketService.Api.dll"]
