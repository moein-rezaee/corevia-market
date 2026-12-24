ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY OTPService/OTPService.Api/OTPService.Api.csproj OTPService/OTPService.Api/
COPY OTPService/OTPService.Application/OTPService.Application.csproj OTPService/OTPService.Application/
COPY OTPService/OTPService.Domain/OTPService.Domain.csproj OTPService/OTPService.Domain/
COPY OTPService/OTPService.Infrastructure/OTPService.Infrastructure.csproj OTPService/OTPService.Infrastructure/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore OTPService/OTPService.Api/OTPService.Api.csproj --configfile /run/secrets/nuget_config

# Copy remaining sources and publish
COPY . .
RUN dotnet publish OTPService/OTPService.Api/OTPService.Api.csproj -c Release -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5254
ENV ASPNETCORE_URLS=http://+:5254
ENTRYPOINT ["dotnet", "OTPService.Api.dll"]
