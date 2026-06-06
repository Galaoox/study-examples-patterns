FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY src/SagaEcommerce.sln ./src/
COPY src/Shared/SagaEcommerce.Shared/SagaEcommerce.Shared.csproj ./src/Shared/SagaEcommerce.Shared/
COPY src/Shared/SagaEcommerce.Infrastructure/SagaEcommerce.Infrastructure.csproj ./src/Shared/SagaEcommerce.Infrastructure/
COPY src/Orchestrator/SagaEcommerce.Orchestrator/SagaEcommerce.Orchestrator.csproj ./src/Orchestrator/SagaEcommerce.Orchestrator/
COPY src/Api/SagaEcommerce.Api/SagaEcommerce.Api.csproj ./src/Api/SagaEcommerce.Api/
COPY src/Services/SagaEcommerce.OrderService/SagaEcommerce.OrderService.csproj ./src/Services/SagaEcommerce.OrderService/
COPY src/Services/SagaEcommerce.PaymentService/SagaEcommerce.PaymentService.csproj ./src/Services/SagaEcommerce.PaymentService/
COPY src/Services/SagaEcommerce.InventoryService/SagaEcommerce.InventoryService.csproj ./src/Services/SagaEcommerce.InventoryService/
COPY src/Services/SagaEcommerce.ShippingService/SagaEcommerce.ShippingService.csproj ./src/Services/SagaEcommerce.ShippingService/
COPY tests/SagaEcommerce.Tests/SagaEcommerce.Tests.csproj ./tests/SagaEcommerce.Tests/

RUN dotnet restore ./src/SagaEcommerce.sln

COPY src/ ./src/
RUN dotnet publish ./src/Api/SagaEcommerce.Api/SagaEcommerce.Api.csproj -c Release -o /app/api --no-restore
RUN dotnet publish ./src/Orchestrator/SagaEcommerce.Orchestrator/SagaEcommerce.Orchestrator.csproj -c Release -o /app/orchestrator --no-restore
RUN dotnet publish ./src/Services/SagaEcommerce.OrderService/SagaEcommerce.OrderService.csproj -c Release -o /app/order --no-restore
RUN dotnet publish ./src/Services/SagaEcommerce.PaymentService/SagaEcommerce.PaymentService.csproj -c Release -o /app/payment --no-restore
RUN dotnet publish ./src/Services/SagaEcommerce.InventoryService/SagaEcommerce.InventoryService.csproj -c Release -o /app/inventory --no-restore
RUN dotnet publish ./src/Services/SagaEcommerce.ShippingService/SagaEcommerce.ShippingService.csproj -c Release -o /app/shipping --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-api
WORKDIR /app
COPY --from=build /app/api .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SagaEcommerce.Api.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-orchestrator
WORKDIR /app
COPY --from=build /app/orchestrator .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SagaEcommerce.Orchestrator.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-order
WORKDIR /app
COPY --from=build /app/order .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SagaEcommerce.OrderService.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-payment
WORKDIR /app
COPY --from=build /app/payment .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SagaEcommerce.PaymentService.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-inventory
WORKDIR /app
COPY --from=build /app/inventory .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SagaEcommerce.InventoryService.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime-shipping
WORKDIR /app
COPY --from=build /app/shipping .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SagaEcommerce.ShippingService.dll"]
