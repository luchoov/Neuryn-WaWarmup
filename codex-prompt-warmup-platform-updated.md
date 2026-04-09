# Codex Prompt — Scaffold: Plataforma de Maduración de Líneas

## Contexto del proyecto

Construir el scaffold completo de una plataforma de maduración ("calentamiento") de números de WhatsApp. El sistema simula comportamiento humano para elevar el Trust Score de líneas nuevas ante los algoritmos de Meta, antes de usarlas en producción.

La arquitectura es un **monolito modular** en el backend (.NET 10) y un frontend separado (Next.js 16), desplegados como dos servicios Docker independientes.

---

## Stack exacto — respetar versiones

###### Backend

* **Runtime**: .NET 10 / ASP.NET Core 10
* **ORM**: Entity Framework Core 10 con `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x
* **Base de datos**: PostgreSQL 18
* **Cache / Locks**: StackExchange.Redis 2.8.x apuntando a Redis 8
* **Scheduler**: Hangfire 1.8.x con `Hangfire.PostgreSql` como storage (NO SqlServer)
* **Realtime**: SignalR (built-in ASP.NET Core 10)
* **HTTP Client**: `IHttpClientFactory` con Refit 8.x para el adapter de Evolution API
* **Serialización**: System.Text.Json (NO Newtonsoft)

### Frontend

* **Framework**: Next.js 16 (App Router, server components)
* **Estilos**: Tailwind CSS v4 (nuevo sistema de configuración con `@import "tailwindcss"`, sin `tailwind.config.js` por defecto)
* **Componentes**: shadcn/ui (latest, compatible con Tailwind v4)
* **Estado servidor**: TanStack Query v5 (`@tanstack/react-query`)
* **Estado cliente**: Zustand v5
* **Realtime**: `@microsoft/signalr` v10.x
* **TypeScript**: strict mode

---

## Estructura de directorios a generar

```
/
├── backend/
│   ├── WarmupPlatform.sln
│   └── src/
│       ├── WarmupPlatform.Api/              ← ASP.NET Core entry point
│       │   ├── Program.cs
│       │   ├── appsettings.json
│       │   ├── appsettings.Development.json
│       │   └── Dockerfile
│       ├── WarmupPlatform.InstanceManager/  ← Módulo: CRUD instancias + máquina de estados
│       ├── WarmupPlatform.ProfileManager/   ← Módulo: perfiles de simulación + system prompts
│       ├── WarmupPlatform.Orchestrator/     ← Módulo: Hangfire jobs + warm-up ramp + ventana horaria
│       ├── WarmupPlatform.DialogEngine/     ← Módulo: LLM Manager (Gemini), sliding window, loop detection
│       ├── WarmupPlatform.BehaviorSimulator/← Módulo: typing delay, read receipts, ghosting
│       ├── WarmupPlatform.FlowExecutors/    ← Módulo: FlowA (P2P), FlowB (externa), FlowC (grupos)
│       ├── WarmupPlatform.EvolutionAdapter/ ← Módulo: HTTP client tipado para Evolution API v2
│       └── WarmupPlatform.Shared/           ← Enums, DTOs, contratos entre módulos
└── frontend/
    ├── package.json
    ├── tsconfig.json
    ├── next.config.ts
    ├── Dockerfile
    └── src/
        ├── app/
        │   ├── layout.tsx
        │   ├── page.tsx                     ← redirect a /dashboard
        │   ├── dashboard/page.tsx
        │   ├── instances/page.tsx
        │   ├── instances/[id]/page.tsx
        │   ├── profiles/page.tsx
        │   ├── entities/page.tsx
        │   ├── orchestrator/page.tsx
        │   └── logs/page.tsx
        ├── components/
        │   ├── ui/                          ← shadcn/ui components
        │   └── layout/
        │       ├── Sidebar.tsx
        │       └── Header.tsx
        ├── lib/
        │   ├── api.ts                       ← TanStack Query hooks + fetch client
        │   ├── signalr.ts                   ← SignalR connection singleton
        │   └── store.ts                     ← Zustand global store
        └── types/
            └── index.ts                     ← tipos TypeScript del dominio
```

---

## Modelo de dominio (base de datos)

Generar las siguientes entidades como EF Core entities con Fluent API en `WarmupPlatform.InstanceManager` y `WarmupPlatform.ProfileManager`. Usar **UUIDs v7** como PKs (mediante `Guid.CreateVersion7()` disponible en .NET 9+).

```csharp
// Enums
public enum InstanceRole   { Primary, Support }
public enum InstanceStatus { Idle, Warming, Ready, Banned, Error }
public enum WarmupPhase    { Phase1, Phase2, Phase3 }  // días 1-3, 4-7, 8-15
public enum FlowType       { PeerToPeer, External, PassiveGroup }

// Entities
Instance {
    Id: Guid (PK, uuidv7)
    PhoneNumber: string (unique, not null)
    Role: InstanceRole
    Status: InstanceStatus
    Phase: WarmupPhase
    DailyTxCount: int (default 0)
    LastDailyReset: DateTimeOffset
    ProfileId: Guid (FK → SimulationProfile)
    CreatedAt: DateTimeOffset
    UpdatedAt: DateTimeOffset
}

SimulationProfile {
    Id: Guid (PK, uuidv7)
    FullName: string
    Age: int
    Occupation: string
    FormalityLevel: int  // 1-5
    Interests: JsonDocument  // JSONB en Postgres
    SystemPrompt: string (TEXT)
    CreatedAt: DateTimeOffset
}

ConversationSession {
    Id: Guid (PK, uuidv7)
    InstanceAId: Guid (FK → Instance)
    InstanceBId: Guid? (FK → Instance, nullable para FlowB/C)
    FlowType: FlowType
    TurnCount: int (default 0)
    OpenedAt: DateTimeOffset
    ClosedAt: DateTimeOffset?
}

Message {
    Id: Guid (PK, uuidv7)
    SessionId: Guid (FK → ConversationSession)
    SenderId: Guid (FK → Instance)
    Content: string
    SentAt: DateTimeOffset
}

PublicEntity {
    Id: Guid (PK, uuidv7)
    PhoneNumber: string (unique)
    Name: string
    TriggerKeyword: string
    Category: string
}

WarmupLog {
    Id: Guid (PK, uuidv7)
    InstanceId: Guid (FK → Instance)
    EventType: string
    Detail: JsonDocument  // JSONB
    OccurredAt: DateTimeOffset
}
```

Generar las **EF Core migrations iniciales** para crear el schema completo.

---

## Backend — implementaciones requeridas

### Program.cs (WarmupPlatform.Api)

```csharp
// Registrar en orden:
// 1. DbContext (Npgsql + UseNodaTime=false, UseJsonSerializerOptions con System.Text.Json)
// 2. StackExchange.Redis IConnectionMultiplexer
// 3. Hangfire con PostgreSQL storage (Hangfire.PostgreSql)
//    - UseRecommendedSerializerSettings() con System.Text.Json
//    - AddHangfireServer() con WorkerCount = 5
// 4. SignalR: services.AddSignalR()
// 5. Refit clients para EvolutionAdapter
// 6. Todos los módulos via extension methods: services.AddInstanceManager(), etc.
// 7. MapHangfireDashboard("/hangfire") con auth filter que valide JWT
// 8. MapHub<WarmupHub>("/hubs/warmup")
// 9. CORS para el frontend (via env variable FRONTEND_URL)
```

### WarmupPlatform.EvolutionAdapter

Crear un `IEvolutionApiClient` con Refit que cubra estos endpoints de Evolution API v2:

```csharp
public interface IEvolutionApiClient
{
    [Post("/message/sendText/{instanceName}")]
    Task<SendMessageResponse> SendTextAsync(string instanceName, [Body] SendTextRequest body);

    [Post("/message/sendMedia/{instanceName}")]
    Task<SendMessageResponse> SendMediaAsync(string instanceName, [Body] SendMediaRequest body);

    [Post("/chat/updatePresence/{instanceName}")]
    Task UpdatePresenceAsync(string instanceName, [Body] UpdatePresenceRequest body);
    // presence: "composing" | "recording" | "paused"

    [Post("/chat/markMessageAsRead/{instanceName}")]
    Task MarkAsReadAsync(string instanceName, [Body] MarkAsReadRequest body);

    [Post("/group/acceptInviteCode/{instanceName}")]
    Task<JoinGroupResponse> JoinGroupAsync(string instanceName, [Body] JoinGroupRequest body);

    [Get("/instance/fetchInstances")]
    Task<List<EvolutionInstanceDto>> FetchInstancesAsync();
}
```

La configuración de base URL y API key debe venir de `appsettings.json`:

```json
"EvolutionApi": {
    "BaseUrl": "http://evolution-api:8080",
    "ApiKey": ""
}
```

### WarmupPlatform.BehaviorSimulator

```csharp
public class BehaviorSimulator
{
    // Typing delay: ceil(charCount / 20.0) segundos, clamp [3s, 15s]
    public async Task SimulateTypingAsync(string instanceName, string targetJid, string text)
    {
        // 1. Llamar UpdatePresenceAsync con "composing"
        // 2. await Task.Delay(CalculateTypingDelay(text))
        // 3. Llamar UpdatePresenceAsync con "paused"
    }

    // Ghosting: 7% de probabilidad de no responder (solo marcar como leído)
    public bool ShouldGhost() => Random.Shared.NextDouble() < 0.07;

    // Antes de responder, simular lectura con delay aleatorio [5s, 30s]
    public async Task SimulateReadAsync(string instanceName, string messageId, string remoteJid)
    {
        await Task.Delay(TimeSpan.FromSeconds(Random.Shared.Next(5, 30)));
        // Llamar MarkAsReadAsync
    }
}
```

### WarmupPlatform.DialogEngine

```csharp
public class DialogEngine
{
    // Sliding window: últimos 5 mensajes del historial de la sesión
    public async Task<string> GenerateReplyAsync(
        SimulationProfile senderProfile,
        SimulationProfile receiverProfile,
        Guid sessionId)
    {
        var recentMessages = await GetLastNMessages(sessionId, n: 5);
        // Construir prompt con:
        //   - System prompt del senderProfile
        //   - Contexto del receiverProfile (nombre, ocupación)
        //   - Historial reciente
        // Llamar Gemini Flash 2.0 via HttpClient (endpoint: generativelanguage.googleapis.com)
        // Retornar texto generado
    }

    // Loop detection: ratio de bigrams compartidos > 70% entre últimos 2 mensajes del mismo sender
    // Si se detecta → agregar al prompt: "Cambia el tema de la conversación abruptamente."
    public bool DetectLoop(IEnumerable<Message> recentMessages, Guid senderId)
    {
        // implementar lógica de bigrams
    }
}
```

Configuración en appsettings:

```json
"Gemini": {
    "ApiKey": "",
    "Model": "gemini-2.0-flash",
    "MaxOutputTokens": 150
}
```

### WarmupPlatform.Orchestrator

**Warm-up Ramp Job** (Hangfire RecurringJob, cada 30 min):

```csharp
public class WarmupRampJob
{
    public async Task ExecuteAsync()
    {
        // 1. Verificar ventana horaria (leer OrchestratorConfig de DB/Redis)
        // 2. Obtener todas las instancias Primary en estado Warming
        // 3. Para cada instancia:
        //    a. Calcular fase según (DateTimeOffset.UtcNow - instance.CreatedAt).TotalDays
        //       - Phase1: días 0-3,  max 5 tx/día
        //       - Phase2: días 4-7,  max 15 tx/día
        //       - Phase3: días 8-15, max 40 tx/día
        //    b. Verificar DailyTxCount < límite de fase
        //    c. Si puede operar → encolar ConversationJob con delay aleatorio [0, 20min]
        //       BackgroundJob.Schedule<ConversationJob>(job => job.ExecuteFlowAAsync(instanceId), delay)
        // 4. Actualizar WarmupPhase de la instancia si corresponde
    }
}
```

**Daily Reset Job** (RecurringJob, cada día a las 00:01):

```csharp
// Resetear DailyTxCount = 0 y LastDailyReset para todas las instancias
```

**OrchestratorConfig** (tabla o Redis key):

```json
{
    "OperationWindowStart": "08:00",
    "OperationWindowEnd": "23:00",
    "Timezone": "America/Argentina/Cordoba",
    "GlobalEnabled": true,
    "MaxConcurrentInstances": 10
}
```

**Concurrencia**: usar Redis counter (`warmup:active_count`) con INCR/DECR para no superar `MaxConcurrentInstances`. Implementar como `IDisposable` slot de concurrencia.

### WarmupPlatform.FlowExecutors

**FlowA (Peer-to-Peer)**:

```
1. Seleccionar instancia Support aleatoria (estado != BANNED)
2. DialogEngine.GenerateReplyAsync() para apertura (remitente: Primary)
3. BehaviorSimulator.SimulateTypingAsync() → EvolutionAdapter.SendTextAsync()
4. Loop 3-5 turnos:
   a. Delay aleatorio [45s, 120s]
   b. BehaviorSimulator.SimulateReadAsync()
   c. BehaviorSimulator.ShouldGhost() → si true, loguear y romper
   d. DialogEngine.GenerateReplyAsync() (remitente alterna)
   e. BehaviorSimulator.SimulateTypingAsync() → SendTextAsync()
5. Cerrar sesión, actualizar TurnCount y DailyTxCount
6. Emitir SignalR event: "SessionCompleted"
```

**FlowB (Externa)**:

```
1. Seleccionar PublicEntity aleatoria
2. Solo disponible en Phase2+
3. Enviar trigger keyword
4. Delay [60s, 180s]
5. Enviar respuesta aleatoria genérica (ej: "1", "info", "opciones")
6. Cerrar sesión
```

**FlowC (Grupos Pasivos)**:

```
1. Solo disponible en Phase3
2. Recibir invite link de la instancia
3. EvolutionAdapter.JoinGroupAsync()
4. NO emitir ningún mensaje. Solo loguear ingreso en WarmupLog.
```

### SignalR Hub

```csharp
public class WarmupHub : Hub
{
    // Grupos por instanceId para updates específicos
    // Eventos emitidos desde Orchestrator y FlowExecutors:
    // - "InstanceStatusChanged" { instanceId, newStatus }
    // - "SessionCompleted"      { sessionId, instanceId, flowType, turnCount }
    // - "LogEvent"              { instanceId, eventType, detail, occurredAt }
    // - "DailyStatsUpdated"     { date, totalSessions, bannedCount, readyCount }
}
```

### Controllers REST (en WarmupPlatform.Api)

Generar controllers con rutas bajo `/api/v1/`:

```
GET    /api/v1/instances              → paginado con keyset (cursor por CreatedAt)
POST   /api/v1/instances              → crear instancia
GET    /api/v1/instances/{id}         → detalle + últimos 20 logs
PATCH  /api/v1/instances/{id}/status  → cambio manual de estado
DELETE /api/v1/instances/{id}

GET    /api/v1/profiles
POST   /api/v1/profiles
PUT    /api/v1/profiles/{id}
DELETE /api/v1/profiles/{id}

GET    /api/v1/entities
POST   /api/v1/entities
DELETE /api/v1/entities/{id}

GET    /api/v1/orchestrator/config
PUT    /api/v1/orchestrator/config
POST   /api/v1/orchestrator/toggle    → { enabled: bool }

GET    /api/v1/dashboard/stats        → { total, idle, warming, ready, banned, todaySessions }
```

Todos los responses deben seguir un envelope:

```json
{ "data": ..., "error": null }
{ "data": null, "error": { "code": "NOT_FOUND", "message": "..." } }
```

---

## Frontend — implementaciones requeridas

### Layout

- Sidebar fijo con navegación a todas las rutas
- Header con indicador de estado global del orquestador (verde/rojo)
- Modo oscuro por defecto

### Vistas

**`/dashboard`**

- Cards con métricas: Total instancias, En calentamiento, Listas, Baneadas hoy
- Gráfico de línea: sesiones por día (últimos 7 días) — usar Recharts
- Lista de actividad reciente vía SignalR (últimos 10 LogEvents en tiempo real)

**`/instances`**

- Tabla con columnas: Número, Rol, Estado (badge con color), Fase, TX hoy / límite, Perfil asignado, Acciones
- Badge de estado: IDLE=gris, WARMING=amarillo, READY=verde, BANNED=rojo, ERROR=naranja
- Filtros por estado y rol
- Botón "Nueva instancia" → modal con form
- Estado actualizado en tiempo real via SignalR `InstanceStatusChanged`

**`/instances/[id]`**

- Header con estado actual y botones de cambio manual
- Tab "Sesiones": historial de ConversationSessions
- Tab "Logs": stream de WarmupLog con EventType como badge
- Tab "Perfil": perfil asignado con opción de reasignar

**`/profiles`**

- Grid de cards con nombre, ocupación, formalidad
- Modal para crear/editar con campo de texto largo para SystemPrompt
- Campo Interests como tag input (array JSON)

**`/orchestrator`**

- Toggle global ON/OFF (grande, prominente)
- Config de ventana horaria con time pickers
- Límites por fase (inputs numéricos)
- Límite de concurrencia máxima
- Botón "Guardar configuración"

**`/logs`**

- Stream en tiempo real via SignalR `LogEvent`
- Filtro por instanceId y eventType
- Auto-scroll al último evento
- Botón de pause/resume del stream

---

## Docker y Dokploy

### backend/Dockerfile

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/WarmupPlatform.Api/WarmupPlatform.Api.csproj", "src/WarmupPlatform.Api/"]
# ... COPY resto de proyectos
RUN dotnet restore "src/WarmupPlatform.Api/WarmupPlatform.Api.csproj"
COPY . .
RUN dotnet publish "src/WarmupPlatform.Api/WarmupPlatform.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WarmupPlatform.Api.dll"]
```

### frontend/Dockerfile

```dockerfile
FROM node:22-alpine AS base
RUN npm install -g pnpm

FROM base AS deps
WORKDIR /app
COPY package.json pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile

FROM base AS builder
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
RUN pnpm build

FROM base AS runner
WORKDIR /app
ENV NODE_ENV=production
COPY --from=builder /app/.next/standalone ./
COPY --from=builder /app/.next/static ./.next/static
COPY --from=builder /app/public ./public
EXPOSE 3000
CMD ["node", "server.js"]
```

### docker-compose.yml (desarrollo local)

```yaml
version: "3.9"
services:
  postgres:
    image: postgres:18
    environment:
      POSTGRES_DB: warmup_platform
      POSTGRES_USER: warmup
      POSTGRES_PASSWORD: warmup_dev
    ports: ["5432:5432"]
    volumes: ["pgdata:/var/lib/postgresql/data"]

  redis:
    image: redis:8-alpine
    ports: ["6379:6379"]

  backend:
    build: ./backend
    environment:
      ConnectionStrings__Default: "Host=postgres;Database=warmup_platform;Username=warmup;Password=warmup_dev"
      ConnectionStrings__Redis: "redis:6379"
      EvolutionApi__BaseUrl: "http://evolution-api:8080"
      EvolutionApi__ApiKey: ""
      Gemini__ApiKey: ""
      Jwt__Secret: "dev-secret-change-in-production-min-32-chars"
      Frontend__Url: "http://localhost:3000"
    ports: ["5000:8080"]
    depends_on: [postgres, redis]

  frontend:
    build: ./frontend
    environment:
      NEXT_PUBLIC_API_URL: "http://localhost:5000"
      NEXT_PUBLIC_SIGNALR_URL: "http://localhost:5000"
    ports: ["3000:3000"]
    depends_on: [backend]

volumes:
  pgdata:
```

---

## Variables de entorno requeridas (producción)

```env
# Backend
ConnectionStrings__Default=
ConnectionStrings__Redis=
EvolutionApi__BaseUrl=
EvolutionApi__ApiKey=
Gemini__ApiKey=
Jwt__Secret=
Frontend__Url=

# Frontend
NEXT_PUBLIC_API_URL=
NEXT_PUBLIC_SIGNALR_URL=
```

---

## Restricciones para Codex

1. **NO usar Newtonsoft.Json** en ningún proyecto — solo `System.Text.Json`
2. **NO usar fluent validators externos** por ahora — validación simple con Data Annotations
3. **NO agregar autenticación compleja** — JWT simple con un solo rol de admin, sin refresh tokens todavía
4. **Todos los async methods** deben tener `CancellationToken ct = default` como último parámetro
5. **Logging**: usar `ILogger<T>` built-in en todos los servicios, NO Serilog todavía
6. **Tests**: no generar tests en este scaffold — se agregarán en iteración siguiente
7. **Migrations**: generar la migration inicial completa y lista para ejecutar
8. **NO usar minimal API** — usar controllers tradicionales con `[ApiController]`

---

## Output esperado

El scaffold debe compilar con `dotnet build` sin errores y `pnpm build` sin errores de TypeScript. Las páginas del frontend pueden tener datos mockeados/vacíos donde no hay datos reales todavía. Los servicios deben estar registrados correctamente en DI. Las migrations deben poder aplicarse con `dotnet ef database update`.
