# QWEN.md

# 1. Propósito del documento

Este documento define de forma **oficial, cerrada y operativa** el contexto funcional, técnico, arquitectónico y de dominio de la solución **HSoft.Boardgame**.

Su objetivo es servir como **fuente única de verdad** para el desarrollo del sistema y como documento base para futuras tareas asistidas por QWEN u otras herramientas de generación de código.

Este documento debe utilizarse como referencia para:

* implementar el backend `HSoft.Boardgame.Api`,
* implementar la aplicación móvil `HSoft.Boardgame.Mobile`,
* mantener los contratos compartidos en `HSoft.Boardgame.Models`,
* modelar correctamente las reglas de negocio,
* implementar comandos, queries, handlers, validadores y endpoints,
* mantener coherencia entre dominio, aplicación, persistencia y UI.

Todo lo descrito aquí se considera **decisión confirmada del proyecto**, salvo modificación explícita posterior.

---

# 2. Solución y proyectos

La solución se llama **HSoft.Boardgame** y está formada por tres proyectos:

## 2.1. `HSoft.Boardgame.Api`

Proyecto backend en **ASP.NET Core Web API**.

### Responsabilidades

* exponer endpoints REST consumidos por la app MAUI,
* autenticar usuarios mediante Google y emitir un JWT propio + Refresh Token,
* ejecutar casos de uso mediante Mediator (Mediator.SourceGenerator),
* validar requests con FluentValidation (pipeline behaviors + action filter),
* aplicar reglas de negocio del dominio,
* persistir usuarios, partidas, participaciones y refresh tokens,
* devolver contratos del proyecto `HSoft.Boardgame.Models`.

### Organización interna del proyecto

`HSoft.Boardgame.Api` **no se divide en proyectos separados** para Domain, Application o Infrastructure.
La separación se realiza mediante **carpetas internas** dentro del mismo proyecto.

El proyecto contiene estas carpetas de alto nivel:

* `Controllers`
* `Application`
* `Domain`
* `Infrastructure`
* `Persistence`

---

## 2.2. `HSoft.Boardgame.Mobile`

Aplicación **.NET MAUI**, orientada inicialmente a **Android**.

### Responsabilidades

* autenticación del usuario con Google,
* intercambio del token de Google por JWT del backend,
* almacenamiento y uso del JWT,
* visualización de partidas futuras,
* creación, edición y eliminación de partidas,
* alta y baja en partidas,
* edición del perfil del usuario.

---

## 2.3. `HSoft.Boardgame.Models`

Librería .NET compartida entre backend y app móvil.

### Responsabilidades

* contener los **request models** y **response models** usados por la API,
* centralizar los contratos de comunicación entre backend y MAUI,
* evitar duplicación de DTOs entre proyectos.

### Restricción

`HSoft.Boardgame.Models` **no contiene entidades de dominio ni lógica de negocio**.
Solo contiene contratos de transporte compartidos.

---

# 3. Stack tecnológico confirmado

## Backend

* ASP.NET Core Web API (net10.0)
* **Mediator.SourceGenerator** 3.0.2 (source-generated mediator, no reflection)
* **FluentValidation** 12.1.1 (pipeline behaviors + action filter)
* **CSharpFunctionalExtensions** 3.7.0 (Result<T> pattern for command handlers)
* **Entity Framework Core** 10.0.9
* **Microsoft.EntityFrameworkCore.Sqlite** 10.0.9
* **Microsoft.AspNetCore.Authentication.Google** 10.0.9
* **Microsoft.AspNetCore.Authentication.JwtBearer** 10.0.9
* **System.IdentityModel.Tokens.Jwt** 8.19.1
* **Serilog.AspNetCore** 10.0.0 (logging)
* **Scalar.AspNetCore** 2.16.10 (API reference UI, replaces Swagger)
* validación del token de Google en backend

## Base de datos

* **SQLite** (archivo `HSoft.Boardgame.db`)

## Móvil

* .NET MAUI
* Android como plataforma objetivo inicial

## Librería compartida

* .NET Class Library para contratos API

---

# 4. Objetivo funcional de la aplicación

La aplicación permitirá a los miembros de un club de juegos de mesa **organizar y gestionar partidas** desde una app móvil.

## Funcionalidades principales

* un usuario podrá crear una partida para una fecha y hora concretas,
* al crearla indicará el número máximo de jugadores,
* el creador quedará apuntado automáticamente a la partida,
* otros usuarios podrán apuntarse o desapuntarse,
* los usuarios podrán consultar las partidas futuras,
* los usuarios podrán abrir una partida y ver su detalle,
* el creador podrá editar o eliminar la partida,
* el usuario podrá editar su perfil, especialmente su nick.

## Restricción funcional principal

La aplicación **no mostrará partidas de días anteriores** en los listados estándar del sistema.

---

# 5. Flujo funcional principal

1. El usuario abre la app.
2. Si no tiene sesión iniciada, se autentica con Google.
3. La app obtiene un `IdToken` de Google.
4. La app llama al backend enviando ese `IdToken`.
5. El backend valida el token, localiza o crea al usuario y devuelve un JWT propio.
6. La app guarda el JWT y lo usa en llamadas posteriores.
7. El usuario puede:

   * ver partidas futuras,
   * consultar el detalle de una partida,
   * crear una partida,
   * modificar o eliminar una partida propia,
   * apuntarse o desapuntarse,
   * actualizar su nick.

---

# 6. Arquitectura de la solución

La solución seguirá una arquitectura **Clean Architecture ligera dentro del propio proyecto `HSoft.Boardgame.Api`**, combinada con modelado de dominio limpio.

No se crearán proyectos separados de `Domain`, `Application` o `Infrastructure`, pero sí se respetará la separación conceptual dentro del backend.

## Reglas arquitectónicas

* **Domain** contendrá entidades, invariantes, reglas de negocio y excepciones de dominio.
* **Application** contendrá comandos, queries, handlers, validadores y abstracciones.
* **Infrastructure** contendrá persistencia, autenticación, servicios técnicos e implementación de repositorios.
* **Controllers** expondrán endpoints HTTP y delegarán en MediatR.
* `HSoft.Boardgame.Models` contendrá los contratos compartidos entre backend y app.

---

# 7. Estructura oficial de `HSoft.Boardgame.Api`

```text
HSoft.Boardgame.Api
│
├─ Controllers
│  ├─ AuthController.cs
│  ├─ GameSessionsController.cs
│  ├─ ManagementController.cs
│  └─ UserController.cs
│
├─ Application
│  ├─ Behaviors
│  │  ├─ LoggingBehavior.cs
│  │  └─ ValidationBehavior.cs
│  │
│  ├─ Commands
│  │  ├─ Authentication
│  │  │  ├─ ProcessGoogleLoginCommand.cs
│  │  │  ├─ ProcessGoogleLoginCommandHandler.cs
│  │  │  ├─ CreateTokenFromRefreshTokenCommand.cs
│  │  │  └─ CreateTokenFromRefreshTokenCommandHandler.cs
│  │  │
│  │  ├─ GameSession
│  │  │  ├─ CreateGameSessionCommand.cs
│  │  │  ├─ CreateGameSessionCommandHandler.cs
│  │  │  ├─ UpdateGameSessionCommand.cs
│  │  │  ├─ UpdateGameSessionCommandHandler.cs
│  │  │  ├─ DeleteGameSessionCommand.cs
│  │  │  └─ DeleteGameSessionCommandHandler.cs
│  │  │
│  │  ├─ Migrations
│  │  │  ├─ MigrationCommand.cs
│  │  │  └─ MigrationCommandHandler.cs
│  │  │
│  │  └─ User
│  │     ├─ UpdateDisplayNameCommand.cs
│  │     └─ UpdateDisplayNameCommandHandler.cs
│  │
│  ├─ Configuration
│  │  ├─ ApplicationOptions.cs
│  │  ├─ GoogleAuthOptions.cs
│  │  ├─ JwtOptions.cs
│  │  └─ RefreshTokenOptions.cs
│  │
│  ├─ IoC
│  │  └─ ApplicationServiceCollection.cs
│  │
│  ├─ Queries
│  │  └─ GetSessionGameQuery.cs
│  │
│  ├─ Repositories
│  │  ├─ IGameSessionRepository.cs
│  │  ├─ IRefreshTokenRepository.cs
│  │  └─ IUserRepository.cs
│  │
│  ├─ Services
│  │  ├─ IJwtTokenService.cs
│  │  └─ JwtTokenService.cs
│  │
│  └─ Validators
│     ├─ Commands
│     │  ├─ CreateGameSessionCommandValidator.cs
│     │  ├─ CreateTokenFromRefreshTokenCommandValidator.cs
│     │  ├─ DeleteGameSessionCommandValidator.cs
│     │  ├─ ProcessGoogleLoginCommandValidator.cs
│     │  ├─ UpdateDisplayNameCommandValidator.cs
│     │  └─ UpdateGameSessionCommandValidator.cs
│     │
│     └─ Request
│        ├─ CreateGameSessionRequestValidator.cs
│        ├─ RefreshTokenRequestValidator.cs
│        ├─ UpdateDisplayNameRequestValidator.cs
│        └─ UpdateGameSessionRequestValidator.cs
│
├─ Domain
│  ├─ Entities
│  │  ├─ GameSession.cs
│  │  ├─ GameSessionParticipant.cs
│  │  ├─ RefreshToken.cs
│  │  └─ User.cs
│  │
│  └─ Exceptions
│     ├─ CreatorCannotLeaveOwnGameSessionException.cs
│     ├─ DomainException.cs
│     ├─ GameSessionFullException.cs
│     └─ UserAlreadyJoinedGameSessionException.cs
│
├─ Infrastructure
│  ├─ ExceptionHandlers
│  │  └─ GlobalExceptionHandler.cs
│  ├─ Extensions
│  │  └─ UserExtensions.cs
│  ├─ Filters
│  │  └─ FluentValidationFilter.cs
│  └─ IoC
│     └─ ServiceCollectionExtensions.cs
│
├─ Persistence
│  ├─ IoC
│  │  └─ PersistenceServiceCollection.cs
│  ├─ Repositories
│  │  ├─ GameSessionRepository.cs
│  │  ├─ RefreshTokenRepository.cs
│  │  └─ UserRepository.cs
│  └─ AppDbContext.cs
│
├─ Migrations
│  └─ (EF Core generated migration files)
│
└─ Program.cs

---

# 8. Estructura oficial de `HSoft.Boardgame.Models`

```text
HSoft.Boardgame.Models
│
├─ GameSession
│  ├─ Request
│  │  ├─ CreateGameSessionRequest.cs
│  │  └─ UpdateGameSessionRequest.cs
│  │
│  └─ Response
│     ├─ GameSessionCreatedResponse.cs
│     └─ GameSessionUpdatedResponse.cs
│
├─ RefreshToken
│  ├─ Request
│  │  └─ RefreshTokenRequest.cs
│  │
│  └─ Response
│     └─ (empty — response uses AuthenticatedResponse from User)
│
└─ User
   ├─ Request
   │  └─ UpdateDisplayNameRequest.cs
   │
   └─ Response
      └─ AuthenticatedResponse.cs (contains UserResponse + AuthenticatedResponse records)
```

### Contratos actuales

```csharp
// GameSession/Request/CreateGameSessionRequest.cs
public class CreateGameSessionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public int MaxPlayers { get; set; }
}

// GameSession/Request/UpdateGameSessionRequest.cs
public class UpdateGameSessionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MaxPlayers { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
}

// GameSession/Response/GameSessionCreatedResponse.cs
public record GameSessionCreatedResponse(Guid Id);

// GameSession/Response/GameSessionUpdatedResponse.cs
public record GameSessionUpdatedResponse(Guid Id);

// RefreshToken/Request/RefreshTokenRequest.cs
public record RefreshTokenRequest(string RefreshToken);

// User/Request/UpdateDisplayNameRequest.cs
public class UpdateDisplayNameRequest
{
    public string DisplayName { get; set; } = string.Empty;
}

// User/Response/AuthenticatedResponse.cs
public record AuthenticatedResponse(string AccessToken, string RefreshToken, int ExpiresIn, UserResponse User);
public record UserResponse(Guid UserId, string Email, string Name, bool IsNew);
```

---

# 9. Estructura oficial de `HSoft.Boardgame.Mobile`

```text
HSoft.Boardgame.Mobile
│
├─ App
│  ├─ Navigation
│  ├─ Shell
│  └─ Startup
│
├─ Features
│  ├─ Auth
│  ├─ Profile
│  └─ GameSessions
│     ├─ List
│     ├─ Detail
│     ├─ CreateEdit
│     └─ Shared
│
├─ Services
│  ├─ Api
│  ├─ Auth
│  ├─ Storage
│  └─ Navigation
│
├─ ViewModels
├─ Views
├─ Resources
└─ Common
```

---

# 10. Lenguaje ubicuo del dominio

Para mantener consistencia, el proyecto usará el siguiente lenguaje ubicuo:

* **User**: usuario autenticado en la aplicación.
* **Profile**: datos básicos del usuario, especialmente el nick.
* **GameSession**: partida organizada para una fecha y hora concretas.
* **Participant**: usuario apuntado a una partida.
* **Owner / Creator**: usuario creador de una partida.
* **Join**: acción de apuntarse a una partida.
* **Leave**: acción de desapuntarse de una partida.
* **Google Login**: autenticación del usuario mediante Google.
* **Backend JWT**: token emitido por la API tras validar el login.

---

# 11. Bounded context

La aplicación trabajará inicialmente con un único bounded context:

## `BoardgameClub`

Dentro de este contexto existen los siguientes agregados principales:

* `User`
* `GameSession`

La participación en una partida se modela mediante la entidad `GameSessionParticipant`, que pertenece al agregado `GameSession`.

---

# 12. Reglas globales de negocio

## 12.1. Reglas sobre partidas

1. Una partida tiene:

   * creador,
   * título,
   * descripción opcional,
   * fecha/hora,
   * número máximo de jugadores,
   * participantes.

2. El creador queda apuntado automáticamente al crear la partida.

3. Solo el creador puede:

   * modificar la partida,
   * eliminar la partida.

4. El creador **no puede desapuntarse** de su propia partida.

5. Un usuario no puede apuntarse dos veces a la misma partida.

6. No se puede apuntar un usuario a una partida si el aforo está completo.

7. No se puede crear una partida en el pasado.

8. No se puede modificar una partida para moverla al pasado.

9. No se puede reducir el aforo por debajo del número actual de participantes.

10. Los listados estándar del sistema no mostrarán partidas pasadas.

---

## 12.2. Reglas sobre usuarios

1. La identidad del usuario se obtiene mediante Google.
2. El backend mantiene su propia entidad local de usuario.
3. El usuario puede actualizar su `Nick`.
4. El backend devolverá si el usuario es nuevo o no en el proceso de login.

---

# 13. Decisiones de dominio confirmadas

## 13.1. Campos de la partida

La entidad `GameSession` tendrá estos campos funcionales:

* `Title`
* `Description`

## 13.2. Creador y baja

El creador no puede desapuntarse de su propia partida.

## 13.3. Fechas

Toda la API usará **UTC como contrato oficial**.

## 13.4. Borrado

La eliminación de partidas será **física**.

---

# 14. Contrato temporal oficial

Todos los `DateTime` del backend y de los contratos compartidos se expresarán en **UTC**.

## Convención obligatoria de nombres

Toda propiedad de fecha/hora UTC debe incluir el sufijo `Utc`.

Ejemplos:

* `ScheduledAtUtc`
* `CreatedAtUtc`
* `UpdatedAtUtc`
* `JoinedAtUtc`
* `StartDateUtc`
* `EndDateUtc`
* `ExpiresAtUtc`

## Responsabilidad de la app móvil

La app MAUI convertirá las fechas UTC a hora local únicamente para mostrarlas al usuario si fuese necesario.

---

# 15. Modelo de dominio oficial

El dominio del proyecto queda definido con las siguientes entidades y agregados:

* `User`
* `GameSession`
* `GameSessionParticipant`

Además, el dominio ya dispone de excepciones propias para representar errores de negocio.

---

# 16. Entidad `User`

## Ubicación

`HSoft.Boardgame.Api/Domain/Entities/User.cs`

## Rol en el dominio

`User` es un **Aggregate Root** que representa a un usuario autenticado dentro del sistema.

## Propiedades

```csharp
namespace HSoft.Boardgame.Api.Domain.Entities;

public class User
{
    private readonly List<RefreshToken> _refreshTokens = new();

    public Guid Id { get; private set; }
    public string GoogleSubjectId { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? DisplayName { get; private set; }
    public string? PhotoUrl { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? LastLoginAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();
}
```

## Reglas de dominio de `User`

* `GoogleSubjectId` es obligatorio y único.
* `Email` es obligatorio.
* el usuario puede actualizar su `DisplayName`.
* el usuario puede registrar su último login.

## Comportamientos de dominio de `User`

* `Create(...)` — factory static
* `UpdateDisplayName(string displayName)`
* `RegisterLogin(DateTime utcNow)`

---

# 17. Entidad `RefreshToken`

## Ubicación

`HSoft.Boardgame.Api/Domain/Entities/RefreshToken.cs`

## Rol en el dominio

`RefreshToken` es una entidad del agregado `User` que representa un token de actualización JWT.

## Propiedades

```csharp
namespace HSoft.Boardgame.Api.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public string Token { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByToken { get; set; }

    // Computed
    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsExpired => DateTime.UtcNow >= ExpiresAtUtc;
    public bool IsActive => !IsRevoked && !IsExpired;
}
```

## Reglas de persistencia

* `Token` es único y obligatorio.
* `UserId` referencia a `User` con cascade delete.
* Relación one-to-many: `User.RefreshTokens` → `RefreshToken.User`.

---

# 17. Entidad `GameSession`

## Ubicación

`HSoft.Boardgame.Api/Domain/GameSessions/GameSession.cs`

## Rol en el dominio

`GameSession` es un **Aggregate Root** que representa una partida organizada por un usuario.

`GameSession` es el responsable de proteger las reglas de negocio asociadas a la participación, aforo, creador y edición.

## Propiedades

```csharp
namespace HSoft.Boardgame.Api.Domain.GameSessions;

using HSoft.Boardgame.Api.Domain.Users;

public class GameSession
{
    private readonly List<GameSessionParticipant> _participants = new();

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateTime ScheduledAtUtc { get; private set; }

    public int MaxPlayers { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public User? CreatedByUser { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<GameSessionParticipant> Participants => _participants.AsReadOnly();
}
```

## Significado de cada propiedad

* `Id`: identificador interno de la partida.
* `Title`: título de la partida.
* `Description`: descripción opcional.
* `ScheduledAtUtc`: fecha y hora de celebración de la partida en UTC.
* `MaxPlayers`: aforo máximo permitido.
* `CreatedByUserId`: identificador del creador.
* `CreatedByUser`: navegación EF Core al usuario creador para consultas y lecturas.
* `CreatedAtUtc`: fecha de creación.
* `UpdatedAtUtc`: fecha de última modificación.
* `Participants`: colección de participaciones pertenecientes al agregado.

## Reglas de dominio de `GameSession`

1. `Title` es obligatorio.
2. `ScheduledAtUtc` debe ser futura al crear la partida.
3. `MaxPlayers` debe ser mayor que 0.
4. el creador debe quedar apuntado automáticamente.
5. no puede haber dos participaciones del mismo usuario.
6. no se puede superar el aforo.
7. el creador no puede abandonar su propia partida.
8. no se puede reducir el aforo por debajo del número de participantes.
9. solo el creador puede modificar o eliminar la partida.

## Comportamientos de dominio de `GameSession`

La entidad `GameSession` ya dispone de los siguientes métodos de dominio:

* `Create(...)`
* `Update(...)`
* `AddParticipant(Guid userId, DateTime joinedAtUtc)`
* `RemoveParticipant(Guid userId)`
* `EnsureCreatedBy(Guid userId)`
* `HasParticipant(Guid userId)`
* `IsFull()`

## Reglas de comportamiento esperadas

### `Create(...)`

* valida datos básicos de la partida,
* establece creador,
* establece aforo,
* establece fecha de creación,
* añade automáticamente al creador como participante.

### `Update(...)`

* solo puede ejecutarse por el creador,
* valida título y aforo,
* no permite mover la partida al pasado,
* no permite reducir el aforo por debajo de los participantes ya inscritos.

### `AddParticipant(...)`

* impide apuntar dos veces al mismo usuario,
* impide apuntarse si el aforo está completo,
* crea un `GameSessionParticipant` y lo agrega a la colección interna.

### `RemoveParticipant(...)`

* impide desapuntar a un usuario no inscrito,
* impide que el creador abandone su propia partida,
* elimina la participación correspondiente de la colección interna.

### `EnsureCreatedBy(...)`

* valida que el usuario indicado es el creador de la partida.

### `HasParticipant(...)`

* comprueba si un usuario ya está apuntado.

### `IsFull()`

* devuelve si el aforo está completo.

---

# 18. Entidad `GameSessionParticipant`

## Ubicación

`HSoft.Boardgame.Api/Domain/GameSessions/GameSessionParticipant.cs`

## Rol en el dominio

`GameSessionParticipant` es una **entidad interna del agregado `GameSession`** y representa la participación de un usuario en una partida.

No es un agregado raíz independiente.

## Propiedades

```csharp
namespace HSoft.Boardgame.Api.Domain.GameSessions;

using HSoft.Boardgame.Api.Domain.Users;

public class GameSessionParticipant
{
    public Guid GameSessionId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTime JoinedAtUtc { get; private set; }

    public User? User { get; private set; }
}
```

## Significado de cada propiedad

* `GameSessionId`: identificador de la partida a la que pertenece la participación.
* `UserId`: identificador del usuario apuntado.
* `JoinedAtUtc`: fecha/hora en la que el usuario quedó inscrito.
* `User`: navegación EF Core al usuario para facilitar consultas y proyecciones de lectura.

## Reglas de dominio de `GameSessionParticipant`

* una partida no puede contener dos participantes con el mismo `UserId`,
* la participación solo existe dentro del agregado `GameSession`,
* la creación de `GameSessionParticipant` debe estar controlada por `GameSession`.

---

# 19. Decisión de modelado del agregado `GameSession`

El agregado `GameSession` **no** usará una colección `List<User>` para representar participantes.
La participación se modela explícitamente mediante `GameSessionParticipant`.

Por tanto:

* el creador de la partida se representa con `CreatedByUserId`,
* la relación de participación se representa con `GameSessionParticipant`,
* `GameSessionParticipant` puede tener navegación a `User` para facilitar lecturas,
* las reglas del dominio se apoyan en IDs y en la colección de participaciones, no en depender de que `User` esté cargado.

---

# 20. Invariantes oficiales del agregado `GameSession`

El agregado `GameSession` protege las siguientes invariantes:

1. una partida debe tener `Title`,
2. una partida debe tener `ScheduledAtUtc` futura al crearse,
3. `MaxPlayers` debe ser mayor que cero,
4. el creador debe quedar apuntado automáticamente,
5. un usuario no puede estar apuntado dos veces,
6. no puede haber más participantes que `MaxPlayers`,
7. el creador no puede ejecutar la baja sobre su propia partida,
8. no se puede reducir el aforo por debajo de los participantes ya inscritos.

Estas invariantes deben protegerse en el dominio, no solo en validadores o controllers.

---

# 21. Excepciones de dominio oficiales

Las reglas de negocio del dominio no se representan con `Exception` genérica, sino con excepciones específicas del dominio.

## Ubicación

`HSoft.Boardgame.Api/Domain/Exceptions`

## Excepciones actualmente existentes

* `DomainException`
* `GameSessionFullException`
* `UserAlreadyJoinedGameSessionException`
* `CreatorCannotLeaveOwnGameSessionException`

## Uso previsto de cada una

### `DomainException`

Excepción base del dominio.
Sirve como excepción común para representar errores de negocio cuando no se usa una excepción más específica.

### `GameSessionFullException`

Se lanza cuando se intenta añadir un participante a una partida cuyo aforo ya está completo.

### `UserAlreadyJoinedGameSessionException`

Se lanza cuando se intenta apuntar a una partida a un usuario que ya está inscrito.

### `CreatorCannotLeaveOwnGameSessionException`

Se lanza cuando el creador intenta desapuntarse de su propia partida.

## Regla de diseño

Los métodos del agregado `GameSession` deben lanzar estas excepciones de dominio cuando se incumpla una regla de negocio, en lugar de lanzar `Exception` genérica.

---

# 22. Persistencia oficial

La persistencia del backend se implementa con:

* **Entity Framework Core** 10.0.9
* **SQLite** (archivo `HSoft.Boardgame.db`)
* `AppDbContext` dentro de `HSoft.Boardgame.Api/Persistence/`

## Tablas de base de datos

La base de datos tiene estas tablas:

* `Users`
* `GameSessions`
* `GameSessionParticipants`
* `RefreshTokens`

---

# 23. Configuración de base de datos

## Motor

* **SQLite**

## ORM

* **Entity Framework Core**

## Provider

* **Microsoft.EntityFrameworkCore.Sqlite**

## Contexto principal

* `AppDbContext`

## Ubicación

`HSoft.Boardgame.Api/Infrastructure/Persistence/AppDbContext.cs`

---

# 24. Configuración de persistencia de `User`

La entidad `User` se persistirá en la tabla `Users`.

## Restricciones

* `Id` como clave primaria.
* `GoogleSubjectId` obligatorio.
* `GoogleSubjectId` único.
* `Email` obligatorio.
* `Nick` nullable.
* `DisplayName` nullable.
* `PhotoUrl` nullable.

---

# 25. Configuración de persistencia de `GameSession`

La entidad `GameSession` se persistirá en la tabla `GameSessions`.

## Restricciones

* `Id` como clave primaria.
* `Title` obligatorio.
* `ScheduledAtUtc` obligatorio.
* `MaxPlayers` obligatorio.
* `CreatedByUserId` obligatorio.
* relación many-to-one con `User` mediante `CreatedByUserId`.

---

# 26. Configuración de persistencia de `GameSessionParticipant`

La entidad `GameSessionParticipant` se persistirá en la tabla `GameSessionParticipants`.

## Clave

La decisión oficial es usar **clave compuesta**:

* `GameSessionId`
* `UserId`

## Restricciones adicionales

* `JoinedAtUtc` obligatorio.
* índice único implícito por la clave compuesta.
* relación con `GameSession`.
* relación con `User`.

---

# 27. Configuración EF Core oficial

El proyecto implementará estas configuraciones de entidades dentro de:

`HSoft.Boardgame.Api/Infrastructure/Persistence/Configurations`

## Archivos

* `UserConfiguration.cs`
* `GameSessionConfiguration.cs`
* `GameSessionParticipantConfiguration.cs`

---

# 28. Modelo de `AppDbContext`

El contexto principal del backend tiene estos `DbSet`:

```csharp
public DbSet<User> Users => Set<User>();
public DbSet<GameSession> GameSessions => Set<GameSession>();
public DbSet<GameSessionParticipant> GameSessionParticipants => Set<GameSessionParticipant>();
public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
```

Las configuraciones EF Core se definen inline en `AppDbContext.OnModelCreating()` mediante métodos privados `ConfigureUser()`, `ConfigureGameSession()`, `ConfigureGameSessionParticipant()` y `ConfigureRefreshToken()`. No se usan archivos de configuración separados.`

La eliminación de partidas será **física**.

## Implicaciones

* no existirá `IsDeleted` en `GameSession`,
* no existirá `DeletedAtUtc`,
* al eliminar una partida se eliminarán también sus participaciones asociadas.

La relación entre `GameSession` y `GameSessionParticipant` debe configurarse para permitir esa eliminación coherente.

---

# 30. Diseño de la capa Application

La carpeta `Application` dentro de `HSoft.Boardgame.Api` contiene los casos de uso de la aplicación.

## Responsabilidades de `Application`

* definir Commands y Queries con `IRequest<TResponse>` del paquete `Mediator.Abstractions`,
* definir Handlers con `IRequestHandler<TRequest, TResponse>`,
* definir Validators con FluentValidation (`AbstractValidator<T>`),
* todos los handlers devuelven `Result<T>` o `Result` de `CSharpFunctionalExtensions`,
* inyectar repositorios y servicios mediante constructor,
* orquestar acceso a dominio y persistencia,
* mapear entidades a contratos de `HSoft.Boardgame.Models`.

## Pipeline de Mediator

El pipeline de Mediator está compuesto por dos behaviors, aplicados a todas las requests:

1. **LoggingBehavior** → loguea request, response y duración.
2. **ValidationBehavior** → ejecuta todos los `IValidator<TRequest>` registrados para la request. Si fallan, lanza `FluentValidation.ValidationException`, que es capturado por `GlobalExceptionHandler` y devuelto como `400 Bad Request` con errores estructurados.

---

# 31. Casos de uso implementados

## Auth

| Command | Handler | Validator |
|---|---|---|
| `ProcessGoogleLoginCommand` | `ProcessGoogleLoginCommandHandler` | `ProcessGoogleLoginCommandValidator` |
| `CreateTokenFromRefreshTokenCommand` | `CreateTokenFromRefreshTokenCommandHandler` | `CreateTokenFromRefreshTokenCommandValidator` |

## Users

| Command | Handler | Validator |
|---|---|---|
| `UpdateDisplayNameCommand` | `UpdateDisplayNameCommandHandler` | `UpdateDisplayNameCommandValidator` |

## GameSessions

| Command | Handler | Validator |
|---|---|---|
| `CreateGameSessionCommand` | `CreateGameSessionCommandHandler` | `CreateGameSessionCommandValidator` |
| `UpdateGameSessionCommand` | `UpdateGameSessionCommandHandler` | `UpdateGameSessionCommandValidator` |
| `DeleteGameSessionCommand` | `DeleteGameSessionCommandHandler` | `DeleteGameSessionCommandValidator` |

## Management

| Command | Handler | Validator |
|---|---|---|
| `MigrationCommand` | `MigrationCommandHandler` | — |

## Request model validators

| Validator | Model |
|---|---|
| `CreateGameSessionRequestValidator` | `CreateGameSessionRequest` |
| `UpdateGameSessionRequestValidator` | `UpdateGameSessionRequest` |
| `UpdateDisplayNameRequestValidator` | `UpdateDisplayNameRequest` |
| `RefreshTokenRequestValidator` | `RefreshTokenRequest` |
| `DeleteGameSessionCommandValidator` | `DeleteGameSessionCommand` |

---

# 32. Organización oficial de `Application`

```text
Application
│
├─ Abstractions
│  ├─ Authentication
│  │  ├─ IGoogleTokenValidator.cs
│  │  └─ IJwtTokenGenerator.cs
│  │
│  ├─ CurrentUser
│  │  └─ ICurrentUserService.cs
│  │
│  ├─ Clock
│  │  └─ IClock.cs
│  │
│  └─ Persistence
│     ├─ IUserRepository.cs
│     └─ IGameSessionRepository.cs
│
├─ Behaviors
│  └─ ValidationBehavior.cs
│
├─ Auth
│  └─ GoogleLogin
│     ├─ GoogleLoginCommand.cs
│     ├─ GoogleLoginCommandHandler.cs
│     └─ GoogleLoginCommandValidator.cs
│
├─ Users
│  └─ UpdateMyProfile
│     ├─ UpdateMyProfileCommand.cs
│     ├─ UpdateMyProfileCommandHandler.cs
│     └─ UpdateMyProfileCommandValidator.cs
│
└─ GameSessions
   ├─ CreateGameSession
   │  ├─ CreateGameSessionCommand.cs
   │  ├─ CreateGameSessionCommandHandler.cs
   │  └─ CreateGameSessionCommandValidator.cs
   │
   ├─ UpdateGameSession
   │  ├─ UpdateGameSessionCommand.cs
   │  ├─ UpdateGameSessionCommandHandler.cs
   │  └─ UpdateGameSessionCommandValidator.cs
   │
   ├─ DeleteGameSession
   │  ├─ DeleteGameSessionCommand.cs
   │  └─ DeleteGameSessionCommandHandler.cs
   │
   ├─ JoinGameSession
   │  ├─ JoinGameSessionCommand.cs
   │  └─ JoinGameSessionCommandHandler.cs
   │
   ├─ LeaveGameSession
   │  ├─ LeaveGameSessionCommand.cs
   │  └─ LeaveGameSessionCommandHandler.cs
   │
   ├─ SearchGameSessions
   │  ├─ SearchGameSessionsQuery.cs
   │  ├─ SearchGameSessionsQueryHandler.cs
   │  └─ SearchGameSessionsQueryValidator.cs
   │
   └─ GetGameSessionDetail
      ├─ GetGameSessionDetailQuery.cs
      └─ GetGameSessionDetailQueryHandler.cs
```

---

# 33. Uso obligatorio de Mediator

Todos los casos de uso del backend se implementan con **Mediator** (paquete `Mediator.SourceGenerator` + `Mediator.Abstractions` v3.0.2 de martinothamar).

Los comandos usan `IRequest<TResponse>` (donde `TResponse` es `Result<T>` de `CSharpFunctionalExtensions`) y los handlers implementan `IRequestHandler<TRequest, TResponse>`.

## Regla

Los controllers no contienen lógica de negocio.
Su responsabilidad es:

1. recibir la request HTTP,
2. extraer el `UserId` del JWT mediante `User.GetUserId()` (helper en `Infrastructure.Extensions`),
3. construir o mapear el command/query,
4. enviar la petición a `IMediator.Send()`,
5. mapear `Result<T>` a respuesta HTTP (`Ok(result.Value)` si éxito, `BadRequest(result.Error)` si fallo).

---

# 34. Uso obligatorio de FluentValidation

Toda request de entrada tiene su correspondiente validador en `Application/Validators`.

## Dos niveles de validación

El sistema implementa **dos niveles** de validación FluentValidation:

### Nivel 1: Request model (via FluentValidationFilter)

Los modelos que llegan como `[FromBody]` son validados por `FluentValidationFilter` (un `IAsyncActionFilter` registrado globalmente). Este filtro resuelve `IValidator<T>` del DI para cada argumento del action y, si falla, devuelve `400` inmediatamente sin llegar al handler.

Los request model validators se encuentran en `Application/Validators/Request/`.

### Nivel 2: Command (via ValidationBehavior)

Los comandos que fluyen por Mediator son validados por `ValidationBehavior<TRequest, TResponse>` en el pipeline. Este behavior resuelve `IEnumerable<IValidator<TRequest>>` del DI y ejecuta todos los validadores registrados para el tipo de comando. Si falla, lanza `FluentValidation.ValidationException` que es capturado por `GlobalExceptionHandler`.

Los command validators se encuentran en `Application/Validators/Commands/`.

## Reglas de validación

| Qué validar | Dónde |
|---|---|
| Campos obligatorios, longitudes, formatos, rangos | FluentValidation (request y/o command) |
| Existencia de entidad en BD | Command validator (via `MustAsync` con repositorio inyectado) |
| Permisos de usuario (creador) | Command validator (via `MustAsync` con repositorio inyectado) |
| Reglas invariantes del dominio (aforo, participantes duplicados, etc.) | Entidad de dominio (`GameSession`) |
| Flujo completo (orquestación) | Handler |

---

# 35. Servicios de Application

## `IJwtTokenService` / `JwtTokenService`

Genera tokens JWT de acceso y refresh tokens.

### Métodos

```csharp
public interface IJwtTokenService
{
    string GenerateToken(Guid userId, string email);
    RefreshTokenGenerationResult GenerateRefreshToken();
}
```

- `GenerateToken` → JWT con claims `sub` (UserId), `email`, `jti` (JWT ID), firmado con HMAC-SHA256.
- `GenerateRefreshToken` → string aleatorio de 64 bytes en Base64, con fecha de creación y expiración configurable.

---

# 36. Repositorios

## Interfaces (en `Application/Repositories/`)

| Interfaz | Métodos |
|---|---|
| `IUserRepository` | `GetByIdAsync`, `GetByGoogleSubjectIdAsync`, `ExistsByGoogleSubjectIdAsync`, `AddAsync`, `Update`, `Delete`, `SaveChangesAsync` |
| `IGameSessionRepository` | `GetByIdAsync` (incluye Participants y User), `AddAsync`, `Update`, `Delete`, `SaveChangesAsync` |
| `IRefreshTokenRepository` | `AddAsync`, `GetByTokenAsync` (incluye User), `UpdateAsync`, `SaveChangesAsync` |

## Implementaciones (en `Persistence/Repositories/`)

| Implementación | Proyecto |
|---|---|
| `UserRepository` | Persistence |
| `GameSessionRepository` | Persistence |
| `RefreshTokenRepository` | Persistence |

---

# 37. Endpoints implementados

| Método | Ruta | Autenticación | Controller |
|---|---|---|---|
| `GET` | `/auth/google/login` | No | `AuthController` |
| `GET` | `/auth/google/callback` | `[Authorize]` (Google cookie) | `AuthController` |
| `POST` | `/api/auth/refresh` | No | `AuthController` |
| `POST` | `/api/gamesessions` | JWT | `GameSessionsController` |
| `PUT` | `/api/gamesessions/{id:guid}` | JWT | `GameSessionsController` |
| `DELETE` | `/api/gamesessions/{id:guid}` | JWT | `GameSessionsController` |
| `PUT` | `/api/user/me/displayname` | JWT | `UserController` |
| `POST` | `/api/management/migrations/apply` | JWT | `ManagementController` |

---

# 38. Flujo de autenticación

## Login con Google

1. App MAUI obtiene `IdToken` de Google.
2. App llama a `POST /api/auth/refresh` con `RefreshTokenRequest { IdToken }`.
3. Backend valida el token con Google via middleware de ASP.NET Core (cookies externas).
4. Backend busca usuario por `GoogleSubjectId`.
5. Si no existe, lo crea con `User.Create(...)`.
6. Actualiza `LastLoginAtUtc`.
7. Genera JWT de acceso (60 min) + Refresh Token (30 días).
8. Persiste el Refresh Token en BD.
9. Devuelve `AuthenticatedResponse` con access token, refresh token, expiración y datos del usuario.

## Refresh Token rotation

1. Cliente envía `RefreshTokenRequest { RefreshToken }` a `POST /api/auth/refresh`.
2. Backend busca el refresh token en BD.
3. Valida que exista y esté activo (`IsActive`).
4. Revoca el token anterior (`RevokedAtUtc`, `ReplacedByToken`).
5. Genera nuevo par: access token + refresh token.
6. Persiste el nuevo refresh token.
7. Devuelve `AuthenticatedResponse`.

## Claims del JWT

| Claim | Valor |
|---|---|
| `sub` | `Guid` del usuario (sistema interno) |
| `email` | Email del usuario |
| `jti` | Identificador único del token |

---

# 39. DI Container

## Application (`ApplicationServiceExtensions.RegisterMediator`)

* `services.AddMediator(...)` con `PipelineBehaviors: [LoggingBehavior<,>, ValidationBehavior<,>]`
* `services.AddValidators()` — escanea el assembly en busca de `IValidator<T>`
* `services.AddScoped<IJwtTokenService, JwtTokenService>()`

## Infrastructure (`ServiceCollectionExtensions`)

* `AddConfiguredControllers` — añade controllers con `AuthorizeFilter` global y `FluentValidationFilter`
* `AddAuthentication` — configura Google OAuth + JWT Bearer

## Persistence (`PersistenceServiceCollection.RegisterRepositories`)

* `services.AddScoped<IUserRepository, UserRepository>()`
* `services.AddScoped<IGameSessionRepository, GameSessionRepository>()`
* `services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>()`

## Program.cs

* `builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(...))`
* `builder.Host.UseSerilog(...)`
* `builder.Services.Configure<ApplicationOptions>(builder.Configuration)`

## Program.cs

* `builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(...))`
* `builder.Host.UseSerilog(...)`
* `builder.Services.Configure<ApplicationOptions>(builder.Configuration)`

---

# 40. Configuración (appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=HSoft.Boardgame.db"
  },
  "GoogleAuthOptions": {
    "ClientId": "...",
    "ClientSecret": "...",
    "CallbackPath": "/signin-google",
    "Scopes": ["openid", "email", "profile"]
  },
  "JwtOptions": {
    "Issuer": "HSoft.Boardgame.Api",
    "Audience": "HSoft.Boardgame.Mobile",
    "SecretKey": "...",
    "ExpirationMinutes": 60
  },
  "RefreshTokenOptions": {
    "ExpirationDays": 30,
    "TokenSizeInBytes": 64
  }
}
```

---

# 41. GlobalExceptionHandler

Middleware que captura excepciones no controladas y las transforma en `ProblemDetails` (RFC 9457).

| Excepción | HTTP Status |
|---|---|
| `FluentValidation.ValidationException` | 400 Bad Request |
| Cualquier otra | 500 Internal Server Error |

En desarrollo se incluye `debugInfo` (mensaje, stack trace, tipo, inner exception).

---

# 42. Pendientes de implementación

| Caso de uso | Estado |
|---|---|
| `JoinGameSessionCommand` | Pendiente |
| `LeaveGameSessionCommand` | Pendiente |
| `SearchGameSessionsQuery` | Pendiente |
| `GetGameSessionDetailQuery` | Pendiente |
| Pantallas MAUI | Pendiente |

## `Infrastructure/Persistence`

Contendrá:

* `AppDbContext`
* configuraciones EF Core
* repositorios
* migraciones

## `Infrastructure/Authentication`

Contendrá:

* `GoogleTokenValidator`
* `JwtTokenGenerator`
* `CurrentUserService`

---

# 37. Autenticación oficial

## Flujo

1. `HSoft.Boardgame.Mobile` inicia login con Google.
2. obtiene un `IdToken`.
3. llama a `POST /api/auth/google`.
4. `HSoft.Boardgame.Api` valida el token.
5. busca o crea al usuario.
6. genera un JWT propio.
7. devuelve JWT e información del usuario.
8. la app guarda el JWT y lo usa en llamadas posteriores.

---

# 38. Claims del JWT

El JWT emitido por el backend contendrá como mínimo:

* `sub` → Id interno del usuario
* `email`
* `nick` si existe
* `name` si se decide incluir

El claim principal para identificar al usuario autenticado será `sub`.

---

# 39. Contratos compartidos de `HSoft.Boardgame.Models`

La librería `HSoft.Boardgame.Models` contendrá exclusivamente:

* requests,
* responses,
* contratos de error,
* posibles enums de contrato si en el futuro fueran necesarios.

No contendrá:

* entidades de dominio,
* repositorios,
* lógica de negocio,
* EF Core,
* servicios de infraestructura.

---

# 40. Modelos de autenticación

## `GoogleLoginRequest`

```csharp
namespace HSoft.Boardgame.Models.Auth.Requests;

public class GoogleLoginRequest
{
    public string IdToken { get; set; } = string.Empty;
}
```

## `AuthUserResponse`

```csharp
namespace HSoft.Boardgame.Models.Auth.Responses;

public class AuthUserResponse
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Nick { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsNewUser { get; set; }
}
```

## `LoginResponse`

```csharp
namespace HSoft.Boardgame.Models.Auth.Responses;

public class LoginResponse
{
    public string JwtToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public AuthUserResponse User { get; set; } = new();
}
```

---

# 41. Modelos de usuario

## `UpdateProfileRequest`

```csharp
namespace HSoft.Boardgame.Models.Users.Requests;

public class UpdateProfileRequest
{
    public string Nick { get; set; } = string.Empty;
}
```

## `UserSummaryResponse`

```csharp
namespace HSoft.Boardgame.Models.Users.Responses;

public class UserSummaryResponse
{
    public Guid Id { get; set; }
    public string? Nick { get; set; }
    public string? DisplayName { get; set; }
    public string? PhotoUrl { get; set; }
}
```

---

# 42. Modelos de partidas

## `CreateGameSessionRequest`

```csharp
namespace HSoft.Boardgame.Models.GameSessions.Requests;

public class CreateGameSessionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public int MaxPlayers { get; set; }
}
```

## `UpdateGameSessionRequest`

```csharp
namespace HSoft.Boardgame.Models.GameSessions.Requests;

public class UpdateGameSessionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public int MaxPlayers { get; set; }
}
```

## `GetGameSessionsRequest`

```csharp
namespace HSoft.Boardgame.Models.GameSessions.Requests;

public class GetGameSessionsRequest
{
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
}
```

## `CreateGameSessionResponse`

```csharp
namespace HSoft.Boardgame.Models.GameSessions.Responses;

public class CreateGameSessionResponse
{
    public Guid Id { get; set; }
}
```

## `GameSessionSummaryResponse`

```csharp
namespace HSoft.Boardgame.Models.GameSessions.Responses;

using HSoft.Boardgame.Models.Users.Responses;

public class GameSessionSummaryResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime ScheduledAtUtc { get; set; }
    public int MaxPlayers { get; set; }
    public int CurrentPlayers { get; set; }
    public bool IsFull { get; set; }
    public UserSummaryResponse CreatedBy { get; set; } = new();
    public bool UserIsJoined { get; set; }
    public bool UserIsCreator { get; set; }
}
```

## `GameSessionDetailResponse`

```csharp
namespace HSoft.Boardgame.Models.GameSessions.Responses;

using HSoft.Boardgame.Models.Users.Responses;

public class GameSessionDetailResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public int MaxPlayers { get; set; }
    public int CurrentPlayers { get; set; }
    public bool IsFull { get; set; }
    public UserSummaryResponse CreatedBy { get; set; } = new();
    public List<UserSummaryResponse> Participants { get; set; } = new();
    public bool UserIsJoined { get; set; }
    public bool UserIsCreator { get; set; }
}
```

---

# 43. Modelo común de error

## `ApiErrorResponse`

```csharp
namespace HSoft.Boardgame.Models.Common;

public class ApiErrorResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public List<string>? Details { get; set; }
}
```

---

# 44. Endpoints oficiales de la API

## Auth

* `POST /api/auth/google`

## Users

* `PUT /api/users/me/profile`

## GameSessions

* `POST /api/gamesessions`
* `PUT /api/gamesessions/{gameSessionId}`
* `DELETE /api/gamesessions/{gameSessionId}`
* `POST /api/gamesessions/{gameSessionId}/join`
* `POST /api/gamesessions/{gameSessionId}/leave`
* `POST /api/gamesessions/search`
* `GET /api/gamesessions/{gameSessionId}`

---

# 45. Definición oficial de endpoints

## 45.1. `POST /api/auth/google`

### Descripción

Intercambia el token de Google por un JWT del backend.

### Request

`GoogleLoginRequest`

### Response

`LoginResponse`

### Autenticación

No requiere JWT previo.

---

## 45.2. `PUT /api/users/me/profile`

### Descripción

Actualiza el perfil del usuario autenticado.

### Request

`UpdateProfileRequest`

### Response

`AuthUserResponse`

### Autenticación

Sí.

---

## 45.3. `POST /api/gamesessions`

### Descripción

Crea una nueva partida.

### Request

`CreateGameSessionRequest`

### Response

`CreateGameSessionResponse`

### Autenticación

Sí.

---

## 45.4. `PUT /api/gamesessions/{gameSessionId}`

### Descripción

Actualiza una partida existente.

### Request

`UpdateGameSessionRequest`

### Response

`204 No Content`

### Autenticación

Sí.

---

## 45.5. `DELETE /api/gamesessions/{gameSessionId}`

### Descripción

Elimina una partida.

### Response

`204 No Content`

### Autenticación

Sí.

---

## 45.6. `POST /api/gamesessions/{gameSessionId}/join`

### Descripción

Apunta al usuario autenticado a una partida.

### Response

`204 No Content`

### Autenticación

Sí.

---

## 45.7. `POST /api/gamesessions/{gameSessionId}/leave`

### Descripción

Desapunta al usuario autenticado de una partida.

### Response

`204 No Content`

### Autenticación

Sí.

---

## 45.8. `POST /api/gamesessions/search`

### Descripción

Recupera partidas futuras dentro de un rango de fechas.

### Request

`GetGameSessionsRequest`

### Response

`List<GameSessionSummaryResponse>`

### Autenticación

Sí.

---

## 45.9. `GET /api/gamesessions/{gameSessionId}`

### Descripción

Obtiene el detalle de una partida.

### Response

`GameSessionDetailResponse`

### Autenticación

Sí.

---

# 46. Casos de uso y comportamiento esperado

## 46.1. `GoogleLoginCommand`

1. validar request,
2. validar token de Google,
3. buscar usuario por `GoogleSubjectId`,
4. crearlo si no existe,
5. registrar login,
6. generar JWT,
7. devolver `LoginResponse`.

---

## 46.2. `UpdateMyProfileCommand`

1. obtener usuario autenticado,
2. cargar entidad `User`,
3. actualizar `Nick`,
4. guardar cambios,
5. devolver perfil actualizado.

---

## 46.3. `CreateGameSessionCommand`

1. obtener usuario autenticado,
2. crear `GameSession`,
3. añadir automáticamente al creador como participante dentro del agregado,
4. persistir,
5. devolver `CreateGameSessionResponse`.

---

## 46.4. `UpdateGameSessionCommand`

1. obtener usuario autenticado,
2. cargar partida,
3. verificar que el usuario es el creador,
4. ejecutar `Update(...)`,
5. guardar cambios.

---

## 46.5. `DeleteGameSessionCommand`

1. obtener usuario autenticado,
2. cargar partida,
3. verificar que el usuario es el creador,
4. eliminar físicamente la partida,
5. guardar cambios.

---

## 46.6. `JoinGameSessionCommand`

1. obtener usuario autenticado,
2. cargar partida,
3. ejecutar `AddParticipant(...)`,
4. guardar cambios.

---

## 46.7. `LeaveGameSessionCommand`

1. obtener usuario autenticado,
2. cargar partida,
3. ejecutar `RemoveParticipant(...)`,
4. guardar cambios.

---

## 46.8. `SearchGameSessionsQuery`

1. validar rango,
2. recuperar partidas futuras dentro del rango,
3. mapear a `GameSessionSummaryResponse`,
4. devolver lista.

---

## 46.9. `GetGameSessionDetailQuery`

1. cargar partida,
2. incluir creador y participantes,
3. construir `GameSessionDetailResponse`,
4. devolver resultado.

---

# 47. Validadores oficiales de Application

## `GoogleLoginCommandValidator`

* `IdToken` obligatorio.

## `UpdateMyProfileCommandValidator`

* `Nick` obligatorio.
* longitud mínima y máxima definidas por la aplicación.

## `CreateGameSessionCommandValidator`

* `Title` obligatorio.
* `ScheduledAtUtc` obligatorio.
* `MaxPlayers > 0`.

## `UpdateGameSessionCommandValidator`

* `Title` obligatorio.
* `ScheduledAtUtc` obligatorio.
* `MaxPlayers > 0`.

## `SearchGameSessionsQueryValidator`

* `StartDateUtc <= EndDateUtc`

---

# 48. Qué valida cada capa

## FluentValidation

* formato,
* obligatoriedad,
* rangos básicos,
* longitud de textos.

## Application / Handlers

* existencia de entidades,
* acceso al usuario actual,
* coordinación entre repositorios y dominio,
* autorización funcional del caso de uso.

## Domain

* aforo,
* duplicidad de participantes,
* creador inscrito,
* creador no puede desapuntarse,
* restricciones de edición,
* invariantes del agregado.

---

# 49. Excepciones de aplicación previstas

Además de las excepciones de dominio, la capa Application podrá usar excepciones de aplicación para representar errores de caso de uso o acceso a recursos.

## Excepciones previstas

* `UserNotFoundException`
* `GameSessionNotFoundException`
* `ForbiddenOperationException`

Estas excepciones no pertenecen al dominio, sino al flujo de aplicación y a la resolución de recursos.

---

# 50. Mapeo HTTP de errores

## 400 Bad Request

Errores de validación o request inválida.

## 401 Unauthorized

JWT inválido o ausencia de autenticación.

## 403 Forbidden

Usuario autenticado sin permiso para la operación.

## 404 Not Found

Usuario o partida no encontrada.

## 409 Conflict

Conflictos de negocio:

* partida llena,
* usuario ya apuntado,
* creador intentando desapuntarse,
* reducción de aforo inválida.

## 500 Internal Server Error

Errores técnicos no previstos.

---

# 51. Middleware global de errores

La API tendrá un middleware global de errores que:

* capture excepciones de dominio y aplicación,
* las traduzca a `ApiErrorResponse`,
* devuelva el código HTTP adecuado,
* centralice el tratamiento de errores.

## Comportamiento esperado del middleware

* `GameSessionFullException` → `409 Conflict`
* `UserAlreadyJoinedGameSessionException` → `409 Conflict`
* `CreatorCannotLeaveOwnGameSessionException` → `409 Conflict`
* `GameSessionNotFoundException` → `404 Not Found`
* `UserNotFoundException` → `404 Not Found`
* `ForbiddenOperationException` → `403 Forbidden`
* errores de validación → `400 Bad Request`
* errores no controlados → `500 Internal Server Error`

---

# 52. Pipeline de validación de MediatR

La solución implementará un `ValidationBehavior<TRequest, TResponse>` que:

1. busque los validators de la request,
2. ejecute las validaciones,
3. lance excepción de validación si hay errores,
4. evite llegar al handler cuando la request sea inválida.

---

# 53. Controllers oficiales

## `AuthController`

* `POST /api/auth/google`

## `UsersController`

* `PUT /api/users/me/profile`

## `GameSessionsController`

* `POST /api/gamesessions`
* `PUT /api/gamesessions/{id}`
* `DELETE /api/gamesessions/{id}`
* `POST /api/gamesessions/{id}/join`
* `POST /api/gamesessions/{id}/leave`
* `POST /api/gamesessions/search`
* `GET /api/gamesessions/{id}`

---

# 54. Reglas de autorización por endpoint

| Endpoint                            | Requiere login | Restricción                           |
| ----------------------------------- | -------------: | ------------------------------------- |
| `POST /api/auth/google`             |             No | ninguna                               |
| `PUT /api/users/me/profile`         |             Sí | solo usuario autenticado              |
| `POST /api/gamesessions`            |             Sí | ninguna                               |
| `PUT /api/gamesessions/{id}`        |             Sí | solo creador                          |
| `DELETE /api/gamesessions/{id}`     |             Sí | solo creador                          |
| `POST /api/gamesessions/{id}/join`  |             Sí | no estar ya apuntado y no estar llena |
| `POST /api/gamesessions/{id}/leave` |             Sí | estar apuntado y no ser el creador    |
| `POST /api/gamesessions/search`     |             Sí | ninguna                               |
| `GET /api/gamesessions/{id}`        |             Sí | ninguna                               |

---

# 55. Diseño oficial de `HSoft.Boardgame.Mobile`

La app móvil tendrá estas pantallas mínimas para el MVP:

1. Splash / Startup
2. Login
3. Onboarding / Perfil
4. Listado o calendario de partidas
5. Detalle de partida
6. Crear / editar partida
7. Perfil

---

# 56. Responsabilidades oficiales de MAUI

La app móvil será responsable de:

* iniciar sesión con Google,
* llamar al endpoint de login,
* almacenar el JWT,
* adjuntar el JWT en las llamadas,
* listar partidas futuras,
* mostrar detalle de partida,
* crear, editar y eliminar partidas,
* apuntar y desapuntar usuarios,
* actualizar el nick del usuario.

---

# 57. Servicios de aplicación móvil

La app MAUI tendrá como mínimo los siguientes servicios:

* `IAuthService`
* `ITokenStorageService`
* `IApiClient`
* `IGameSessionApiService`
* `IUserApiService`
* `INavigationService`

---

# 58. Flujo de arranque de MAUI

1. la app arranca,
2. comprueba si existe JWT guardado,
3. si no existe, navega a Login,
4. si existe, navega al listado principal,
5. si el usuario es nuevo o no tiene nick, se podrá dirigir al flujo de perfil inicial.

---

# 59. Comportamiento esperado de la pantalla de detalle

La pantalla de detalle de partida mostrará:

* título,
* descripción,
* fecha/hora,
* creador,
* participantes,
* aforo,
* si está llena,
* si el usuario está apuntado,
* si el usuario es el creador.

## Acciones de UI

* si el usuario es creador:

  * mostrar botón de editar,
  * mostrar botón de eliminar.
* si el usuario no está apuntado y hay plazas:

  * mostrar botón de apuntarse.
* si el usuario está apuntado y no es creador:

  * mostrar botón de desapuntarse.

---

# 60. Historias de usuario del MVP

## HU-01

Como usuario del club, quiero iniciar sesión con Google para acceder a la aplicación sin gestionar una contraseña propia.

## HU-02

Como usuario, quiero configurar mi nick para que otros jugadores me identifiquen.

## HU-03

Como usuario, quiero crear una partida indicando título, descripción, fecha/hora y aforo.

## HU-04

Como creador, quiero editar una partida que he creado.

## HU-05

Como creador, quiero eliminar una partida que ya no se celebrará.

## HU-06

Como usuario, quiero ver las partidas futuras del club.

## HU-07

Como usuario, quiero abrir una partida y ver su detalle y participantes.

## HU-08

Como usuario, quiero apuntarme a una partida con plazas disponibles.

## HU-09

Como usuario, quiero desapuntarme si finalmente no puedo asistir.

---

# 61. Alcance del MVP

## Incluido

* login con Google
* JWT propio del backend
* actualización de nick
* crear partida
* editar partida
* eliminar partida
* listar partidas futuras por rango
* ver detalle de partida
* apuntarse
* desapuntarse

## Fuera de alcance inicial

* notificaciones push
* comentarios
* lista de espera
* histórico de partidas pasadas
* roles de administrador
* estadísticas
* chat
* invitaciones externas

---

# 62. Orden oficial de implementación

## Fase 1 — `HSoft.Boardgame.Models`

1. crear todos los request/response,
2. crear `ApiErrorResponse`.

## Fase 2 — base de `HSoft.Boardgame.Api`

1. configurar el proyecto,
2. registrar MediatR,
3. registrar FluentValidation,
4. añadir `ValidationBehavior`,
5. añadir middleware global de errores,
6. configurar JWT,
7. configurar SQLite + EF Core.

## Fase 3 — dominio

1. implementar `User`,
2. implementar `GameSession`,
3. implementar `GameSessionParticipant`,
4. implementar y usar las excepciones de dominio,
5. cerrar las invariantes del agregado `GameSession`.

## Fase 4 — infraestructura

1. implementar `AppDbContext`,
2. implementar configuraciones EF Core,
3. implementar repositorios,
4. implementar `GoogleTokenValidator`,
5. implementar `JwtTokenGenerator`,
6. implementar `CurrentUserService`.

## Fase 5 — Application

1. `GoogleLoginCommand`
2. `UpdateMyProfileCommand`
3. `CreateGameSessionCommand`
4. `SearchGameSessionsQuery`
5. `GetGameSessionDetailQuery`
6. `JoinGameSessionCommand`
7. `LeaveGameSessionCommand`
8. `UpdateGameSessionCommand`
9. `DeleteGameSessionCommand`

## Fase 6 — MAUI

1. login,
2. almacenamiento del token,
3. listado de partidas,
4. detalle de partida,
5. crear / editar,
6. join / leave,
7. perfil.

---

# 63. Reglas obligatorias para futuras generaciones de código

Cualquier código generado para esta solución deberá respetar estas reglas:

## Backend

* usar el proyecto `HSoft.Boardgame.Api`,
* mantener `Domain` y `Application` como carpetas internas del mismo proyecto,
* usar MediatR para los casos de uso,
* usar FluentValidation para validación,
* usar SQLite con Entity Framework Core SQLite,
* usar UTC en toda la API,
* usar borrado físico para partidas,
* proteger reglas de negocio en el dominio,
* usar excepciones de dominio específicas para errores de negocio del agregado `GameSession`,
* mantener controllers finos.

## Models

* usar `HSoft.Boardgame.Models`,
* no incluir entidades de dominio,
* usar contratos coherentes con la API.

## Mobile

* usar `HSoft.Boardgame.Mobile`,
* consumir únicamente contratos de `HSoft.Boardgame.Models`,
* gestionar JWT y navegación en función de la sesión.

---

# 64. Prompt de contexto reutilizable para futuras tareas

> Estoy desarrollando una solución llamada **HSoft.Boardgame** con tres proyectos:
>
> * `HSoft.Boardgame.Api` como backend ASP.NET Core Web API
> * `HSoft.Boardgame.Mobile` como app .NET MAUI
> * `HSoft.Boardgame.Models` como librería compartida de requests/responses
>
> El proyecto `HSoft.Boardgame.Api` **no se divide en proyectos separados** de Application/Domain/Infrastructure, pero sí contiene carpetas internas con esos nombres.
>
> El backend usa:
>
> * MediatR
> * FluentValidation
> * JWT
> * login con Google
> * Entity Framework Core con **SQLite**
>
> El dominio se modela con:
>
> * `User`
> * `GameSession`
> * `GameSessionParticipant`
>
> `GameSession` es un agregado raíz y `GameSessionParticipant` es una entidad interna del agregado.
>
> `GameSession` ya tiene métodos de dominio como:
>
> * `Create(...)`
> * `Update(...)`
> * `AddParticipant(...)`
> * `RemoveParticipant(...)`
> * `EnsureCreatedBy(...)`
> * `HasParticipant(...)`
> * `IsFull()`
>
> Existen estas excepciones de dominio en `Domain/Exceptions`:
>
> * `DomainException`
> * `GameSessionFullException`
> * `UserAlreadyJoinedGameSessionException`
> * `CreatorCannotLeaveOwnGameSessionException`
>
> Reglas de negocio:
>
> * el creador queda apuntado automáticamente,
> * solo el creador puede editar o eliminar,
> * el creador no puede desapuntarse,
> * no se muestran partidas pasadas,
> * no se puede apuntar dos veces un usuario,
> * no se puede apuntar a una partida llena,
> * toda la API usa UTC,
> * la eliminación de partidas es física.
>
> Quiero que el código siga esta arquitectura y que `HSoft.Boardgame.Models` contenga únicamente contratos compartidos, no entidades de dominio.

---

# 65. Resumen ejecutivo final

La solución **HSoft.Boardgame** queda definida así:

* **`HSoft.Boardgame.Api`**: backend ASP.NET Core Web API con carpetas internas `Domain`, `Application`, `Infrastructure` y `Controllers`, usando MediatR, FluentValidation, JWT, Google login y SQLite con EF Core.
* **`HSoft.Boardgame.Mobile`**: app .NET MAUI orientada inicialmente a Android.
* **`HSoft.Boardgame.Models`**: librería compartida con todos los contratos request/response.

El dominio gira alrededor de:

* `User`
* `GameSession`
* `GameSessionParticipant`

Las reglas clave del MVP son:

* el creador queda apuntado automáticamente al crear la partida,
* solo el creador puede editar o eliminar,
* el creador no puede desapuntarse,
* no se muestran partidas pasadas en los listados estándar,
* no se puede superar el aforo,
* toda la API trabaja en UTC,
* el borrado de partidas es físico.

Además, el dominio ya contempla excepciones propias para errores de negocio, incluyendo:

* `DomainException`
* `GameSessionFullException`
* `UserAlreadyJoinedGameSessionException`
* `CreatorCannotLeaveOwnGameSessionException`

Este documento debe considerarse la **definición oficial del MVP** y la base de cualquier implementación futura del proyecto.
