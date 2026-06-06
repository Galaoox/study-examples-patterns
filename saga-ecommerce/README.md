# Saga E-Commerce — Patrón SAGA en .NET 10

Proyecto educativo que implementa el **patrón SAGA (Orchestration)** de forma **manual** (sin MassTransit/NServiceBus) para un flujo de checkout e-commerce distribuido.

## Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download) (`dotnet --version` ≥ 10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) con integración **WSL 2** (recomendado en Windows)

## Docker en WSL (Windows)

Si usas Docker a través de WSL, ten en cuenta lo siguiente:

### Configuración recomendada

1. **Docker Desktop** → *Settings* → *Resources* → *WSL integration* → activa tu distro (Ubuntu, etc.).
2. Ejecuta los comandos desde la **terminal WSL**, no desde PowerShell, para evitar diferencias de rutas y de `make`.

```bash
# El proyecto en disco D: se ve así dentro de WSL:
cd /mnt/d/otros/pruebas/saga-ecommerce

# Si no tienes make:
sudo apt update && sudo apt install -y make curl

docker compose up --build -d
# equivalente a: make up
```

3. Abre el navegador en **Windows** con `http://localhost:5000` — Docker Desktop reenvía los puertos al host; no hace falta la IP de WSL.

### Rendimiento del build

Los proyectos bajo `/mnt/d/...` (disco de Windows) pueden compilar **más lento** en Docker. Si el `docker compose build` tarda mucho, copia el repo al filesystem de Linux y trabaja desde ahí:

```bash
cp -r /mnt/d/otros/pruebas/saga-ecommerce ~/saga-ecommerce
cd ~/saga-ecommerce
docker compose up --build -d
```

### Sin `make` (PowerShell en Windows)

Desde la carpeta del proyecto en PowerShell también puedes usar Docker directamente:

```powershell
cd D:\otros\pruebas\saga-ecommerce
docker compose up --build -d
docker compose down
docker compose logs -f
```

`make order-happy` usa `jq`; en PowerShell prueba sin formatear o instala `jq`/`curl` en WSL.

### Comprobar que Docker responde en WSL

```bash
docker version
docker compose version
docker ps
```

Si `docker` no se encuentra en WSL pero sí en Windows, reinicia Docker Desktop y verifica la integración WSL.

## Arquitectura

```
Cliente → API Gateway → Orquestador → RabbitMQ → Servicios (Order, Payment, Inventory, Shipping)
                              ↓
                         PostgreSQL (estado de saga + datos por servicio)
```

| Paso | Comando | Compensación |
|------|---------|--------------|
| 1 | Crear orden | Cancelar orden |
| 2 | Cobrar pago | Reembolsar |
| 3 | Reservar stock | Liberar stock |
| 4 | Programar envío | Cancelar envío |

Documentación teórica: [docs/SAGA-PATTERN.md](docs/SAGA-PATTERN.md)

## Inicio rápido (Docker)

```bash
cd saga-ecommerce
make up
```

Servicios expuestos:

| Servicio | URL |
|----------|-----|
| API Gateway | http://localhost:5000 |
| Orquestador | http://localhost:5101 |
| RabbitMQ Management | http://localhost:15672 (saga / saga123) |
| Inventario (catálogo) | http://localhost:5203/api/products |

### Crear una orden (happy path)

```bash
curl -X POST http://localhost:5000/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerEmail": "cliente@ejemplo.com",
    "productSku": "LAPTOP-001",
    "quantity": 1,
    "unitPrice": 1299.99,
    "shippingAddress": "Calle 123, Bogota"
  }'
```

Consultar estado (reemplaza `{sagaId}`):

```bash
curl http://localhost:5000/api/orders/{sagaId}
```

Estados finales esperados: `Completed` (éxito) o `Failed` (tras compensación).

## Simular fallos

Variables de entorno en `docker-compose.yml`:

| Variable | Efecto |
|----------|--------|
| `SIMULATE_ORDER_FAILURE=true` | Falla creación de orden |
| `SIMULATE_PAYMENT_FAILURE=true` | Falla pago → cancela orden |
| `SIMULATE_INVENTORY_FAILURE=true` | Falla inventario → reembolso + cancelación |
| `SIMULATE_SHIPPING_FAILURE=true` | Falla envío → libera stock, reembolso, cancelación |

Ejemplo (fallo de inventario):

```bash
SIMULATE_INVENTORY_FAILURE=true docker compose up --build -d
# Luego crea una orden con curl (ver arriba)
```

## Desarrollo local (sin Docker)

1. Levantar PostgreSQL y RabbitMQ (o `docker compose up postgres rabbitmq -d`).
2. Ejecutar cada proyecto (orden sugerido: servicios → orquestador → API):

```bash
dotnet run --project src/Services/SagaEcommerce.OrderService
dotnet run --project src/Services/SagaEcommerce.PaymentService
dotnet run --project src/Services/SagaEcommerce.InventoryService
dotnet run --project src/Services/SagaEcommerce.ShippingService
dotnet run --project src/Orchestrator/SagaEcommerce.Orchestrator
dotnet run --project src/Api/SagaEcommerce.Api
```

## Comandos Make

| Comando | Descripción |
|---------|-------------|
| `make build` | Compila la solución |
| `make test` | Ejecuta tests unitarios |
| `make up` | `docker compose up --build -d` |
| `make down` | Detiene contenedores |
| `make logs` | Sigue logs de Docker |
| `make clean` | Limpia build y volúmenes Docker |

## Estructura del repositorio

```
saga-ecommerce/
├── docs/SAGA-PATTERN.md      # Guía de estudio
├── src/SagaEcommerce.sln
├── src/Shared/               # Contratos + infraestructura RabbitMQ
├── src/Orchestrator/         # Máquina de estados SAGA
├── src/Services/             # Microservicios de dominio
├── src/Api/                  # API Gateway HTTP
├── tests/                    # Tests del orquestador
├── docker-compose.yml
├── Dockerfile
├── Makefile
└── AGENTS.md
```

## Tests

```bash
dotnet test tests/SagaEcommerce.Tests/SagaEcommerce.Tests.csproj
```

## Stack

- .NET 10
- PostgreSQL 16
- RabbitMQ 3.13
- Entity Framework Core 10
