# Patrón SAGA: Guía de estudio e implementación en .NET 10

> **Proyecto de referencia:** `saga-ecommerce/` en este repositorio.  
> Implementación **manual** (sin MassTransit/NServiceBus) con **Orchestration** y documentación de **Choreography**.

---

## Tabla de contenidos

1. [¿Qué es el patrón SAGA?](#1-qué-es-el-patón-saga)
   - [Transacciones ACID](#transacciones-acid-qué-son-y-cuándo-aplican)
   - [Two-Phase Commit (2PC)](#two-phase-commit-2pc-qué-es-y-cómo-funciona)
2. [¿Por qué existe?](#2-por-qué-existe)
3. [¿Qué problemáticas resuelve?](#3-qué-problemáticas-resuelve)
4. [Orchestration vs Choreography: ¿quién coordina la SAGA?](#4-orchestration-vs-choreography-quién-coordina-la-saga)
5. [Transacciones compensatorias](#5-transacciones-compensatorias)
6. [Idempotencia y manejo de fallos](#6-idempotencia-y-manejo-de-fallos)
7. [Implementación paso a paso en .NET](#7-implementación-paso-a-paso-en-net)
8. [Referencias](#8-referencias)

---

## 1. ¿Qué es el patrón SAGA?

### Definición formal

El **patrón SAGA** es una secuencia de **transacciones locales** coordinadas. Cada paso actualiza datos en un solo servicio y publica un evento o comando para el siguiente paso. Si un paso falla, se ejecutan **transacciones compensatorias** en orden inverso para deshacer el efecto de los pasos ya completados.

No existe una transacción distribuida ACID única; en su lugar hay **consistencia eventual** del negocio completo.

### Origen histórico

- **1987:** Héctor García-Molina y Kenneth Salem publican *Sagas* (ACM SIGMOD).
- **2010s:** Microservicios y bases de datos por servicio popularizan SAGA como alternativa práctica al **Two-Phase Commit (2PC)**.

### Transacciones ACID: qué son y cuándo aplican

**ACID** es un acrónimo que describe las garantías de una **transacción** en una base de datos relacional (u otro almacén que las soporte). Una transacción agrupa varias operaciones para que el sistema las trate como **una sola unidad de trabajo**.

| Propiedad | Significado | Ejemplo intuitivo |
|-----------|-------------|-------------------|
| **A**tomicity (atomicidad) | Todo o nada: o se aplican todas las operaciones o ninguna. | Si falla el último `UPDATE`, se deshace el `INSERT` anterior del mismo `BEGIN`. |
| **C**onsistency (consistencia) | La BD pasa de un estado válido a otro válido según reglas (constraints, FK). | No puedes dejar `quantity = -5` si hay un `CHECK (quantity >= 0)`. |
| **I**solation (aislamiento) | Transacciones concurrentes no se “pisan” de forma incorrecta (niveles READ COMMITTED, SERIALIZABLE, etc.). | Dos usuarios reservando el último ítem no ven stock fantasma. |
| **D**urability (durabilidad) | Si el commit fue exitoso, el dato sobrevive a reinicios del servidor. | Tras `COMMIT`, un apagón no borra el pedido guardado en disco/WAL. |

#### Ejemplo ACID en una sola base de datos

En un monolito con **una** PostgreSQL, el checkout podría ser:

```sql
BEGIN;  -- inicia transacción

INSERT INTO orders (id, customer_email, total) VALUES (...);
UPDATE payments SET status = 'Captured' WHERE order_id = ...;
UPDATE inventory SET quantity = quantity - 1 WHERE sku = 'LAPTOP-001';

COMMIT;  -- si algo falla antes, ROLLBACK automático → atomicidad
```

El motor de BD garantiza ACID **dentro de ese servidor**. Es el modelo más simple y el más fuerte para consistencia inmediata.

#### Límite de ACID en microservicios

Con **database per service**, cada `INSERT`/`UPDATE` ocurre en una BD distinta (o esquema aislado bajo otro proceso). **No existe un único `BEGIN/COMMIT` global** entre OrderService y PaymentService. Por eso ACID sigue siendo válido **por servicio**, pero no cubre el flujo de negocio completo sin un mecanismo adicional (2PC o SAGA).

---

### Two-Phase Commit (2PC): qué es y cómo funciona

El **Two-Phase Commit (compromiso en dos fases)** es un **protocolo de coordinación distribuida** para que varios participantes (bases de datos, colas transaccionales, etc.) acuerden **confirmar o abortar juntos** una misma transacción lógica. Objetivo: acercarse a la atomicidad ACID **entre nodos**.

Roles típicos:

- **Coordinador (transaction manager):** inicia la transacción global y decide commit o abort.
- **Participantes:** cada BD/servicio que debe confirmar su parte.

#### Fase 1 — Prepare (votación)

El coordinador pregunta a todos: *“¿Podéis confirmar si yo digo commit?”*

- Cada participante escribe en disco un registro **prepared**, bloquea los recursos necesarios y responde **YES** o **NO**.
- Si alguno responde **NO** o no responde a tiempo → la transacción global **aborta**.

#### Fase 2 — Commit o Abort (decisión)

- Si **todos** votaron YES → el coordinador envía **COMMIT**; cada participante confirma de forma definitiva.
- Si hubo **NO** o fallo → envía **ABORT**; todos deshacen (rollback) su parte preparada.

```mermaid
sequenceDiagram
    participant Coord as Coordinador
    participant OrderDB as BD_Ordenes
    participant PayDB as BD_Pagos

    Coord->>OrderDB: PREPARE
    Coord->>PayDB: PREPARE
    OrderDB-->>Coord: YES
    PayDB-->>Coord: YES
    Coord->>OrderDB: COMMIT
    Coord->>PayDB: COMMIT
    OrderDB-->>Coord: ACK
    PayDB-->>Coord: ACK
```

Si el pago no puede prepararse:

```mermaid
sequenceDiagram
    participant Coord as Coordinador
    participant OrderDB as BD_Ordenes
    participant PayDB as BD_Pagos

    Coord->>OrderDB: PREPARE
    Coord->>PayDB: PREPARE
    OrderDB-->>Coord: YES
    PayDB-->>Coord: NO
    Coord->>OrderDB: ABORT
    Coord->>PayDB: ABORT
```

#### Ventajas de 2PC

- Consistencia **fuerte** cuando termina bien: todos ven el mismo resultado (commit o abort global).
- Modelo bien entendido en bases de datos distribuidas clásicas (XA transactions).

#### Problemas de 2PC (por qué microservicios evitan depender de él)

| Problema | Qué ocurre |
|----------|------------|
| **Bloqueo (blocking)** | Tras PREPARE, un participante espera la decisión del coordinador. Si el coordinador cae, pueden quedar bloqueados hasta recuperación manual. |
| **Punto único de fallo** | Sin coordinador saludable, la transacción global no avanza. |
| **Escalabilidad** | Muchas transacciones globales largas aumentan contención y latencia entre nodos. |
| **Disponibilidad (CAP)** | En partición de red, priorizar consistencia fuerte puede **detener** el sistema en lugar de degradar con gracia. |
| **Acoplamiento** | Todos los participantes deben soportar el protocolo (XA/JTA); poco natural en servicios HTTP/eventos heterogéneos. |

En la práctica, muchos equipos prefieren **SAGA** o **consistencia eventual** antes que 2PC entre microservicios autónomos.

#### ACID vs 2PC vs SAGA (idea clave)

- **ACID:** garantías dentro de **un** almacén transaccional.
- **2PC:** intenta extender la idea de “todo o nada” a **varios** almacenes con un coordinador y dos fases.
- **SAGA:** acepta transacciones **locales** encadenadas; si algo falla, **compensa** en lugar de un rollback automático global.

---

### Comparación resumida: ACID, 2PC y SAGA

| Aspecto | Transacción ACID (1 BD) | 2PC (distribuida) | SAGA |
|--------|-------------------------|-------------------|------|
| Consistencia | Fuerte, inmediata | Fuerte (si completa) | Eventual |
| Bloqueos | Cortos, locales | Bloqueos distribuidos | Sin bloqueo global |
| Escalabilidad | Limitada a 1 BD | Baja en sistemas grandes | Alta |
| Rollback | Automático | Abort global | Compensaciones explícitas |
| Complejidad | Baja | Alta operativa | Media-alta en diseño |

```mermaid
stateDiagram-v2
    [*] --> Started
    Started --> OrderCreated: CreateOrder OK
    OrderCreated --> PaymentProcessed: ProcessPayment OK
    PaymentProcessed --> StockReserved: ReserveStock OK
    StockReserved --> Completed: ArrangeShipment OK
    StockReserved --> Compensating: Shipment FAIL
    PaymentProcessed --> Compensating: Inventory FAIL
    OrderCreated --> Compensating: Payment FAIL
    Compensating --> Failed: Compensations done
    Completed --> [*]
    Failed --> [*]
```

---

## 2. ¿Por qué existe?

### Microservicios y “database per service”

Cada servicio posee su propia base de datos. No puedes hacer:

```sql
BEGIN;
  UPDATE orders.orders SET status = 'Paid';
  UPDATE payments.payments SET status = 'Captured';
  UPDATE inventory.stock SET quantity = quantity - 1;
COMMIT; -- ❌ No es una sola transacción en producción real
```

### Teorema CAP (resumen)

En sistemas **distribuidos**, si la **red se parte (P)** entre servicios, no puedes tener todo a la vez:

- **C (consistencia):** todos ven los mismos datos al instante.
- **A (disponibilidad):** el sistema sigue respondiendo aunque falle algo.
- **P (partición):** el sistema aguanta cortes de red — en la nube casi siempre aplica.

Con partición activa debes priorizar **C** o **A** (el **P** no es opcional en microservicios reales).

### ¿Dónde se sitúa SAGA en CAP? (y por qué)

**Respuesta corta:** una SAGA típica en microservicios se alinea con **AP** bajo partición: **disponibilidad + tolerancia a partición**, renunciando a **consistencia fuerte e instantánea (C)** entre todas las bases de datos a la vez.

| Enfoque | Bajo partición de red | Consistencia entre servicios |
|---------|------------------------|------------------------------|
| **2PC estricto** | Más **CP**: si no puede coordinar, **bloquea** o falla el commit global | Fuerte e inmediata (si completa) |
| **SAGA (este proyecto)** | Más **AP**: cada servicio **sigue** con su transacción local y mensajes | **Eventual** a nivel de proceso de negocio |

**Por qué SAGA no es “C” en CAP**

1. Cada paso hace **commit en su propia BD** sin esperar un “commit global” de todos los servicios (no hay un único momento en el que orden, pago e inventario sean visibles como una sola transacción).
2. Entre un paso y el siguiente hay **tiempo** (mensajes RabbitMQ, latencia, reintentos): otro servicio podría leer un estado intermedio si consultara fuera de la saga.
3. Si la red se parte, el orquestador y los servicios **no se detienen por defecto** como haría un 2PC bloqueante: siguen procesando o reintentan cuando vuelve la conexión.

**Por qué SAGA sí encaja con “A” y “P”**

1. **P:** está pensada para servicios separados que se comunican por red; asume que la red puede fallar.
2. **A:** OrderService, PaymentService, etc. pueden seguir respondiendo a sus comandos; el checkout no depende de un candado global.
3. El **estado de la saga** (`SagaInstance` en el orquestador) documenta en qué paso va el negocio y permite **recuperar** o **compensar** hasta dejar el sistema en un estado coherente **para el caso de uso** (pedido pagado o pedido cancelado y reembolsado), no en cada microsegundo entre tablas.

**Qué tipo de “consistencia” obtienes entonces**

No es la **C de CAP** (misma foto de datos en todos los nodos al instante). Es **consistencia de negocio eventual**:

- Regla de negocio: *“o el checkout termina completo, o se deshace lo ya hecho”*.
- Mecanismo: pasos locales + orquestación + **compensaciones** en orden inverso.
- En este repo: `SagaStatus` pasa por `OrderCreated` → `PaymentProcessed` → … → `Completed`, o entra en `Compensating` → `Failed`.

```mermaid
flowchart LR
    subgraph cap [Bajo particion de red]
        CP[2PC: prioriza C]
        AP[SAGA: prioriza A]
    end
    CP --> Bloquea[Bloquea hasta sincronizar]
    AP --> Sigue[Servicios siguen operando]
    Sigue --> Eventual[Consistencia de negocio eventual]
    Eventual --> Compensa[Compensar si falla un paso]
```

**Resumen para estudiar:** SAGA **no contradice** CAP; **elige** el lado **A** (y asume **P**) en lugar del **C** global instantáneo. La “corrección” del sistema no está en un `ROLLBACK` automático distribuido, sino en un **flujo explícito** que termina bien o se revierte con compensaciones.

### Procesos de larga duración

Un checkout puede tardar segundos o minutos (pasarela de pago, almacén, courier). Las SAGAs modelan **procesos de negocio** con estado persistido, no transacciones de milisegundos.

---

## 3. ¿Qué problemáticas resuelve?

| Problema | Cómo lo aborda SAGA |
|----------|---------------------|
| Consistencia entre servicios | Secuencia de pasos + compensaciones |
| Rollback distribuido | Compensating transactions (orden inverso) |
| Acoplamiento temporal | Mensajería asíncrona entre pasos |
| Escalabilidad vs 2PC | Sin coordinador de bloqueo global |
| Procesos largos | Estado de saga persistido y reanudable |
| Fallos parciales | Reintentos idempotentes + recovery |

### Ejemplo e-commerce (este repositorio)

| Paso | Acción | Compensación |
|------|--------|--------------|
| 1 | Crear orden | Cancelar orden |
| 2 | Cobrar pago | Reembolsar pago |
| 3 | Reservar stock | Liberar stock |
| 4 | Programar envío | Cancelar envío |

**Regla:** solo se compensan los pasos que **ya se completaron con éxito**. El orquestador revisa flags como `OrderCreated`, `PaymentProcessed`, `StockReserved`, `ShipmentArranged` y ejecuta compensaciones en **orden inverso**.

#### Si falla la programación del envío (paso 4)

En ese momento ya existen orden, pago capturado y stock reservado, pero **no** hay envío creado (`ShipmentArranged = false`).

| Compensación de la tabla | ¿Se ejecuta? | Motivo |
|--------------------------|--------------|--------|
| Cancelar envío | **No** | El paso 4 falló; no hay `ShipmentId` que cancelar. |
| Liberar stock | **Sí** | El paso 3 terminó bien (`StockReserved = true`). |
| Reembolsar pago | **Sí** | El paso 2 terminó bien (`PaymentProcessed = true`). |
| Cancelar orden | **Sí** | El paso 1 terminó bien (`OrderCreated = true`). |

Secuencia en este proyecto (`ShipmentFailedEvent` → `SagaOrchestratorService`):

```mermaid
sequenceDiagram
    participant Orch as Orquestador
    participant Inv as InventoryService
    participant Pay as PaymentService
    participant Ord as OrderService

    Note over Orch: Fallo al programar envio
    Orch->>Inv: ReleaseStockCommand
    Inv-->>Orch: StockReleasedEvent
    Orch->>Pay: RefundPaymentCommand
    Pay-->>Orch: PaymentRefundedEvent
    Orch->>Ord: CancelOrderCommand
    Ord-->>Orch: OrderCancelledEvent
    Note over Orch: SagaStatus = Failed
```

#### Otros fallos (resumen)

| Falla en el paso | Compensaciones que sí corren |
|------------------|------------------------------|
| 2 — Pago | Solo cancelar orden |
| 3 — Inventario | Reembolsar pago → cancelar orden |
| 4 — Envío | Liberar stock → reembolsar → cancelar orden |
| 4 — Envío **después** de haberse creado* | Cancelar envío → liberar stock → reembolsar → cancelar orden |

\* Si el envío se llegó a crear y luego hay que deshacerlo (otro escenario de negocio), `ShipmentArranged = true` y la primera compensación sería `CancelShipmentCommand`. En el demo, `SIMULATE_SHIPPING_FAILURE` falla **antes** de crear el envío, por eso no aparece “cancelar envío”.

---

## 4. Orchestration vs Choreography: ¿quién coordina la SAGA?

Hasta aquí vimos **qué** es una SAGA (pasos locales + compensaciones). Falta otra decisión de diseño: **¿quién decide cuál es el siguiente paso y quién dispara las compensaciones?**

Esa decisión define dos estilos de implementación:

| Estilo | Idea en una frase |
|--------|-------------------|
| **Orchestration (orquestación)** | Un **coordinador central** conoce el guion completo: “primero orden, luego pago, luego stock…”. |
| **Choreography (coreografía)** | **No hay director**: cada servicio reacciona a eventos y hace “su parte” del guion. |

Ambos implementan el **mismo patrón SAGA** (mismos pasos y compensaciones posibles); cambia **dónde vive la lógica del flujo**.

```mermaid
flowchart TB
    subgraph orch [Orchestration]
        O[Orquestador conoce todo el flujo]
        O --> S1[Servicio A]
        O --> S2[Servicio B]
        S1 --> O
        S2 --> O
    end
    subgraph chor [Choreography]
        A[Servicio A] -->|evento| B[Servicio B]
        B -->|evento| C[Servicio C]
    end
```

### Mismo checkout, dos formas de coordinarlo

Flujo de negocio (igual en ambos): crear orden → cobrar → reservar stock → enviar.

#### Orchestration — “el director de orquesta”

El componente **`SagaEcommerce.Orchestrator`** es el director:

1. Recibe “iniciar checkout”.
2. Envía `CreateOrderCommand` al servicio de órdenes.
3. Cuando llega `OrderCreatedEvent`, **él** decide enviar `ProcessPaymentCommand`.
4. Si llega un evento de fallo, **él** decide el orden de compensaciones (ver sección 3).

El resto de servicios **no saben** que existen cuatro pasos; solo ejecutan el comando que les toca y publican el resultado.

```mermaid
sequenceDiagram
    participant Client
    participant Orch as Orquestador
    participant Order as OrderService
    participant Pay as PaymentService

    Client->>Orch: Iniciar saga
    Orch->>Order: CreateOrderCommand
    Order-->>Orch: OrderCreatedEvent
    Note over Orch: Yo decido el siguiente paso
    Orch->>Pay: ProcessPaymentCommand
    Pay-->>Orch: PaymentProcessedEvent
```

**Por qué elegimos esto en el repo:** el flujo y las compensaciones están en **un solo lugar** (`SagaOrchestratorService`), fácil de leer, depurar y estudiar.

#### Choreography — “cada músico sigue al anterior”

No hay `SagaOrchestrator`. En su lugar:

1. OrderService crea la orden y publica `OrderCreatedEvent`.
2. PaymentService **está suscrito** a ese evento; al recibirlo, cobra y publica `PaymentProcessedEvent`.
3. InventoryService escucha `PaymentProcessedEvent`, reserva stock, publica `StockReservedEvent`, y así sucesivamente.

El flujo **no está escrito en un archivo central**; emerge de **quién escucha qué evento**.

```mermaid
sequenceDiagram
    participant Order as OrderService
    participant Pay as PaymentService
    participant Inv as InventoryService

    Order->>Pay: OrderCreatedEvent
    Note over Pay: Yo se que tras orden viene pago
    Pay->>Inv: PaymentProcessedEvent
    Note over Inv: Yo se que tras pago viene stock
```

Si el pago falla, **PaymentService** (o quien escuche el fallo) debería publicar eventos que lleven a reembolso/cancelación — la lógica de compensación queda **repartida** entre servicios.

### Comparación directa

| Pregunta | Orchestration | Choreography |
|----------|---------------|--------------|
| ¿Quién sabe el orden completo del checkout? | El orquestador | Nadie por completo; cada servicio conoce “su” transición |
| ¿Dónde está la compensación si falla el envío? | En el orquestador (orden inverso explícito) | Repartida: varios servicios deben reaccionar a eventos de fallo |
| ¿Cómo se añade un paso nuevo (ej. fraude)? | Cambias el orquestador | Cambias varios suscriptores/publicadores |
| Acoplamiento | Servicios acoplados al **contrato de comandos**; orquestador acoplado al **flujo** | Servicios acoplados entre sí por **nombres de eventos** |
| Depuración | Miras `SagaId` y el estado en una tabla | Trazas eventos en muchos logs/servicios |

### Cuándo suele usarse cada uno

| Situación | Recomendación habitual |
|-----------|-------------------------|
| Flujo con muchas ramas, pasos opcionales o reglas complejas | **Orchestration** |
| Aprendizaje, POC, necesidad de ver el guion entero | **Orchestration** (como este proyecto) |
| Pocos pasos lineales y equipos muy autónomos por dominio | **Choreography** puede bastar |
| Muchos equipos que no quieren depender de un componente central | **Choreography** (a cambio de flujo menos visible) |

**Importante:** no son patrones rivales de negocio; son **formas de cablear** la misma SAGA. En la sección 7 verás comandos y eventos que servirían en ambos estilos; aquí solo cambia **quién los envía primero** (orquestador vs servicio anterior).

---

## 5. Transacciones compensatorias

### Semantic rollback vs physical rollback

- **Físico:** `DELETE` de la fila insertada (a veces imposible por auditoría).
- **Semántico:** nueva operación de negocio: `RefundPayment`, `CancelOrder`, `ReleaseStock`.

En producción casi siempre se compensa **semánticamente**.

### Tipos de transacciones en una saga (García-Molina)

| Tipo | Descripción | Ejemplo |
|------|-------------|---------|
| **Pivot** | Punto sin retorno; compensar antes es barato | Tras capturar pago irreversible |
| **Retriable** | Reintentar el mismo paso | Timeout a pasarela |
| **Compensatable** | Debe tener compensación definida | Reserva de inventario |

### Diseño de compensaciones (reglas)

1. **Idempotentes:** `RefundPayment(orderId)` dos veces no debe duplicar reembolso.
2. **Orden inverso:** si falla envío, compensar: envío → inventario → pago → orden.
3. **Registro de estado:** saber qué pasos completaron para compensar solo esos.
4. **Tolerar fallos en compensación:** reintentos, cola DLQ, intervención manual.

### Ejemplo C# (conceptual)

```csharp
// Paso hacia adelante
await _bus.PublishAsync(new ProcessPaymentCommand(sagaId, orderId, amount));

// Si falla ReserveStock, el orquestador publica compensaciones:
await _bus.PublishAsync(new RefundPaymentCommand(sagaId, orderId, amount));
await _bus.PublishAsync(new CancelOrderCommand(sagaId, orderId));
```

En este proyecto: `SagaOrchestratorService` en `SagaEcommerce.Orchestrator`.

---

## 6. Idempotencia y manejo de fallos

### ¿Por qué idempotencia?

Los brokers entregan mensajes **at-least-once**. Sin idempotencia:

- Doble cobro
- Doble reserva de stock
- Compensaciones duplicadas

### Estrategias

| Estrategia | Uso |
|------------|-----|
| `MessageId` + tabla `ProcessedMessages` | Descartar duplicados |
| Clave de negocio única | `PaymentIdempotencyKey = sagaId` |
| Estado en entidad | `if (order.Status == Cancelled) return` |

### Reintentos con backoff exponencial

```csharp
for (var attempt = 0; attempt < maxRetries; attempt++)
{
    try { await ExecuteStep(); return; }
    catch (Exception ex) when (IsTransient(ex))
    {
        await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)));
    }
}
```

### Outbox pattern

Escribir evento en tabla `Outbox` en la **misma transacción** que el cambio de negocio; un worker publica a RabbitMQ. Garantiza que no se pierde el mensaje si el servicio cae tras el commit.

Este demo simplifica publicación directa; en producción combinar Outbox + idempotencia.

### Dead Letter Queue (DLQ)

Mensajes que superan reintentos van a una cola DLQ para análisis manual.

### Observabilidad

- **CorrelationId / SagaId:** mismo GUID en todos los logs y mensajes.
- **OpenTelemetry:** trazas entre API → Orquestador → Servicios.

---

## 7. Implementación paso a paso en .NET 10

> **Requisito:** SDK .NET 10 o superior (`global.json` fija `10.0.300`).

### Paso 1: Contratos compartidos

Ubicación: `src/Shared/SagaEcommerce.Shared/Messages/`

- **Commands:** `CreateOrderCommand`, `ProcessPaymentCommand`, …
- **Events:** `OrderCreatedEvent`, `PaymentProcessedEvent`, …
- Todos implementan `IMessage` con `SagaId`, `MessageId`, `CorrelationId`.

### Paso 2: Infraestructura de mensajería

Ubicación: `src/Shared/SagaEcommerce.Infrastructure/Messaging/`

- `RabbitMqMessageBus`: publicar/consumir JSON.
- Exchange `saga.ecommerce` tipo **topic**.
- Routing keys en `RoutingKeys.cs`.

### Paso 3: Orquestador y máquina de estados

Ubicación: `src/Orchestrator/SagaEcommerce.Orchestrator/`

1. `POST /api/sagas` crea `SagaInstance` en PostgreSQL.
2. Publica `CreateOrderCommand`.
3. Al recibir `OrderCreatedEvent`, avanza y publica `ProcessPaymentCommand`.
4. Si recibe `*FailedEvent`, entra en `Compensating` y publica compensaciones en orden inverso.

Estados (`SagaStatus`):

```
Started → OrderCreated → PaymentProcessed → StockReserved → Completed
                                                      ↘ Compensating → Failed
```

### Paso 4: Servicios de dominio

Cada servicio (`OrderService`, `PaymentService`, …):

1. Escucha su cola de comandos.
2. Ejecuta lógica + EF Core en PostgreSQL.
3. Publica evento de éxito o fallo.
4. Implementa handlers de **compensación** (`CancelOrder`, `RefundPayment`, …).

### Paso 5: API Gateway

`SagaEcommerce.Api` expone HTTP para iniciar saga y consultar estado (`GET /api/sagas/{id}`).

### Paso 6: Docker y pruebas de fallo

Variables de entorno para simular fallos (ver `README.md`):

- `SIMULATE_PAYMENT_FAILURE=true`
- `SIMULATE_INVENTORY_FAILURE=true`
- `SIMULATE_SHIPPING_FAILURE=true`

### Flujo de compensación (inventario falla)

```mermaid
sequenceDiagram
    participant Orch as Orchestrator
    participant Pay as PaymentService
    participant Ord as OrderService

    Note over Orch: StockReservationFailedEvent
    Orch->>Pay: RefundPaymentCommand
    Pay-->>Orch: PaymentRefundedEvent
    Orch->>Ord: CancelOrderCommand
    Ord-->>Orch: OrderCancelledEvent
    Note over Orch: SagaStatus = Failed
```

### Implementación manual vs MassTransit

| Enfoque | Pros | Contras |
|---------|------|---------|
| **Manual (este repo)** | Aprendes cada pieza; sin “magia” | Más código, tú gestionas recovery/DLQ |
| **MassTransit Saga State Machine** | Producción-ready, persistencia, retries | Curva de aprendizaje del framework |

---

## 8. Referencias

- García-Molina, H. & Salem, K. (1987). *Sagas*. ACM SIGMOD.
- Richardson, C. *Microservices Patterns* — capítulos Saga Orchestration/Choreography.
- [Microsoft: Implement the Saga pattern](https://learn.microsoft.com/en-us/azure/architecture/reference-architectures/saga/saga)
- [Chris Richardson - Saga pattern](https://microservices.io/patterns/data/saga.html)
- Proyecto demo: carpeta `saga-ecommerce/` y `AGENTS.md`.

---

## Checklist de estudio

- [ ] Explicar diferencia entre 2PC y SAGA con un ejemplo de checkout.
- [ ] Dibujar orchestration vs choreography para el mismo flujo.
- [ ] Listar compensaciones del e-commerce en orden inverso.
- [ ] Describir por qué `MessageId` evita doble procesamiento.
- [ ] Ejecutar `make up` y probar happy path + fallo de inventario.
- [ ] Revisar `SagaOrchestratorService.cs` y seguir un `SagaId` en logs.
