ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY CustomerService/CustomerService.Api/CustomerService.Api.csproj CustomerService/CustomerService.Api/
COPY CustomerService/CustomerService.Application/CustomerService.Application.csproj CustomerService/CustomerService.Application/
COPY CustomerService/CustomerService.Domain/CustomerService.Domain.csproj CustomerService/CustomerService.Domain/
COPY CustomerService/CustomerService.Infrastructure/CustomerService.Infrastructure.csproj CustomerService/CustomerService.Infrastructure/
COPY CustomerService/CustomerService.Infrastructure.SepidarRest/CustomerService.Infrastructure.SepidarRest.csproj CustomerService/CustomerService.Infrastructure.SepidarRest/
COPY CustomerService/CustomerService.Infrastructure.SepidarDB/CustomerService.Infrastructure.SepidarDB.csproj CustomerService/CustomerService.Infrastructure.SepidarDB/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore CustomerService/CustomerService.Api/CustomerService.Api.csproj --configfile /run/secrets/nuget_config

COPY . .
RUN dotnet publish CustomerService/CustomerService.Api/CustomerService.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5265
ENV ASPNETCORE_URLS=http://+:5265
ENTRYPOINT ["dotnet", "CustomerService.Api.dll"]
