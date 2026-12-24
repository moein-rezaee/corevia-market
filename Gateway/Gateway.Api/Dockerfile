ARG DOCKER_REGISTRY=nexus.example.invalid:8083
FROM ${DOCKER_REGISTRY}/dotnet/sdk:9.0 AS build
ARG NUGET_CERT_REVOCATION_MODE=offline
ENV NUGET_CERT_REVOCATION_MODE=${NUGET_CERT_REVOCATION_MODE}
WORKDIR /src

# Copy NuGet.config first to use Nexus repository
COPY NuGet.config .

COPY Corevia.sln .
COPY shared/ shared/
COPY Gateway/Gateway.Api/Gateway.Api.csproj Gateway/Gateway.Api/
COPY Gateway/Gateway.Application/Gateway.Application.csproj Gateway/Gateway.Application/
COPY Gateway/Gateway.Domain/Gateway.Domain.csproj Gateway/Gateway.Domain/
COPY Gateway/Gateway.Infrastructure/Gateway.Infrastructure.csproj Gateway/Gateway.Infrastructure/

RUN --mount=type=secret,id=nuget_config,required=true \
    dotnet restore Gateway/Gateway.Api/Gateway.Api.csproj --configfile /run/secrets/nuget_config

COPY . .
RUN dotnet publish Gateway/Gateway.Api/Gateway.Api.csproj -c Release -o /app/publish

FROM ${DOCKER_REGISTRY}/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Copy Ocelot route configuration files from each service
COPY --from=build /src/IdentityService/ocelot.identity.json /app/ocelot/IdentityService.json
COPY --from=build /src/OTPService/ocelot.otp.json /app/ocelot/OTPService.json
COPY --from=build /src/NotificationService/ocelot.notification.json /app/ocelot/NotificationService.json
COPY --from=build /src/CustomerService/ocelot.customer.json /app/ocelot/CustomerService.json
COPY --from=build /src/CatalogService/ocelot.catalog.json /app/ocelot/CatalogService.json
COPY --from=build /src/BasketService/ocelot.basket.json /app/ocelot/BasketService.json
COPY --from=build /src/OrderService/ocelot.order.json /app/ocelot/OrderService.json
COPY --from=build /src/InvoiceService/ocelot.invoice.json /app/ocelot/InvoiceService.json
COPY --from=build /src/PaymentService/ocelot.payment.json /app/ocelot/PaymentService.json

EXPOSE 5280
ENV ASPNETCORE_URLS=http://+:5280
ENTRYPOINT ["dotnet", "Gateway.Api.dll"]
