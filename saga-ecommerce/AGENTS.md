# AGENTS.md — Guía para agentes AI

## Propósito

Repositorio de estudio del **patrón SAGA (Orchestration)** en **.NET 10**. Escenario: checkout e-commerce (orden → pago → inventario → envío).

## Reglas importantes

- **No introducir** MassTransit, NServiceBus ni frameworks de saga externos sin pedirlo explícitamente; la implementación es **manual** a propósito pedagógico.
- **Target framework:** `net10.0` en todos los proyectos. Respetar `global.json` (SDK 10.0.300).
- **Mensajería:** RabbitMQ exchange `saga.ecommerce` (topic). Contratos en `SagaEcommerce.Shared`.
- **Persistencia:** PostgreSQL única (`sagadb`), esquemas por servicio (`saga`, `orders`, `payments`, `inventory`, `shipping`).

## Puntos de entrada

| Componente | Ruta | Rol |
|------------|------|-----|
| Orquestador | `src/Orchestrator/SagaEcommerce.Orchestrator/Saga/SagaOrchestratorService.cs` | Máquina de estados y compensaciones |
| Contratos | `src/Shared/SagaEcommerce.Shared/Messages/` | Commands y Events |
| RabbitMQ | `src/Shared/SagaEcommerce.Infrastructure/Messaging/` | Publicación/consumo |
| API | `src/Api/SagaEcommerce.Api/Program.cs` | Proxy HTTP al orquestador |
| Documentación | `docs/SAGA-PATTERN.md` | Teoría y pasos |

## Flujo de mensajes

1. `POST /api/orders` (API) → `POST /api/sagas` (Orquestador)
2. Orquestador publica comandos en RabbitMQ
3. Servicios consumen, persisten, publican eventos
4. Orquestador consume eventos en cola `orchestrator.events` y avanza o compensa

## Compensación (orden inverso)

Envío cancelado → stock liberado → pago reembolsado → orden cancelada.

## Simulación de fallos

Variables de entorno `SIMULATE_*_FAILURE` en cada servicio (ver `README.md`).

## Comandos útiles

```bash
dotnet build src/SagaEcommerce.sln
dotnet test tests/SagaEcommerce.Tests/SagaEcommerce.Tests.csproj
docker compose up --build -d
```

## Docker en WSL (Windows)

El mantenedor suele usar **Docker Desktop + WSL2**. Preferir terminal WSL y ruta `/mnt/d/...` o copia en `~/` si el build es lento. `localhost:5000` funciona desde el navegador en Windows. Ver `README.md` sección *Docker en WSL*.

## Al modificar el flujo SAGA

1. Añadir command/event en `Shared`
2. Registrar en `MessageTypeRegistry`
3. Añadir `RoutingKeys` y binding en consumidor correspondiente
4. Implementar handler en servicio
5. Actualizar `SagaOrchestratorService` (forward + compensación)
6. Actualizar `docs/SAGA-PATTERN.md` y tests en `SagaOrchestratorServiceTests`
