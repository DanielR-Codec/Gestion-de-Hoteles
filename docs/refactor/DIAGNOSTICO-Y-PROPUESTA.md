# Refactorización: separación del dominio y la persistencia

Sistema de Gestión de Reservas de Hoteles (SGRH) · Rama `refactor/dominio-persistencia`

## 1. Diagnóstico

### Pregunta guía

> Si cambiara la forma en que el sistema guarda las reservas, ¿qué partes del código se verían afectadas y por qué?

Antes del refactor se verían afectadas **todas las capas**. El negocio dependía directamente del proyecto de persistencia (`HotelApp.DAL`), que a su vez depende de Entity Framework Core y SQL Server. Cualquier cambio en la forma de guardar obligaba a tocar los modelos, las constantes, las validaciones, los servicios de negocio y también la Web y la API.

### Dependencias antes del refactor

```mermaid
flowchart LR
    Web[HotelApp.Web] --> BL[HotelApp.BL]
    Web --> DAL
    API[HotelApp.API] --> BL
    API --> DAL
    BL --> DAL[HotelApp.DAL<br/>entidades · constantes · interfaces · EF Core]
    DAL --> EF[(EF Core / SQL Server)]
```

### Ejemplos concretos del acoplamiento

| # | Dónde estaba | Problema |
|---|---|---|
| 1 | `HotelApp.DAL/Models/dbo/Reservation.cs` | La entidad de negocio vivía dentro del proyecto de persistencia y mezclaba atributos de mapeo con la regla **RN-003** (no hay reservas de 0 noches) en `Validate()`. |
| 2 | `HotelApp.DAL/Constants/ReservationStatus.cs`, `RoomStatus.cs`, `UserRole.cs` | Conceptos del dominio (estados y roles) estaban definidos en la DAL, así que el negocio no podía usarlos sin depender de ella. |
| 3 | `HotelApp.DAL/Interfaces/IReservationRepository.cs`, `IUnitOfWork.cs` | Los contratos que necesita el negocio los definía la persistencia. `IUnitOfWork` además exponía `System.Data.IsolationLevel`, un concepto propio de SQL Server. |
| 4 | `HotelApp.BL/HotelApp.BL.csproj` | La capa de negocio referenciaba `HotelApp.DAL` y, por transitividad, EF Core y el proveedor de SQL Server. |
| 5 | `HotelApp.BL/Services/ReservationService.cs` (`CreateAsync`, `CancelAsync`, `CheckInAsync`…) | Las reglas **RN-002, RN-004, RN-005, RN-006, RN-008, RN-011, RN-012** y el cálculo del total (**RF-006**) estaban mezclados con consultas a 9 repositorios dentro de una transacción. Para probar una regla había que tener la base de datos. |
| 6 | Solución completa | No existía ningún proyecto de pruebas. |

### Consecuencias

- **Mantenimiento:** un cambio en la persistencia se propagaba a todo el sistema.
- **Pruebas:** era imposible verificar una regla de negocio sin una base de datos SQL Server levantada.
- **Claridad:** no había un lugar único donde leer las reglas de reservas.

## 2. Alternativas consideradas

| Alternativa | Ventajas | Desventajas | Decisión |
|---|---|---|---|
| A. Dejar la estructura y probar con *mocks* | Cambio mínimo | BL sigue dependiendo de la DAL y de EF Core. Las reglas siguen en los atributos de las entidades. No resuelve el acoplamiento. | Descartada |
| B. Probar con EF InMemory o SQLite | Pruebas rápidas | Sigue siendo una base de datos y se comporta distinto a SQL Server (transacciones, índices filtrados). No cumple el requisito. | Descartada |
| C. Clean Architecture completa (CQRS, MediatR, 4+ capas) | Muy desacoplada | Demasiado grande para el alcance. Cambia todo el flujo y aumenta el riesgo de romper el comportamiento actual. | Descartada |
| **D. Proyecto `Domain` + inversión de dependencias** | Resuelve el acoplamiento con un cambio acotado. Las reglas se prueban sin base de datos. El esquema no cambia. | Hay que mover archivos y actualizar *namespaces*. | **Elegida** |

## 3. Solución implementada

### Dependencias después del refactor

```mermaid
flowchart LR
    Web[HotelApp.Web] --> BL
    Web --> DAL
    API[HotelApp.API] --> BL
    API --> DAL
    DAL[HotelApp.DAL<br/>repositorios EF · HotelContext · migraciones] --> BL
    DAL --> Domain
    DAL --> EF[(EF Core / SQL Server)]
    BL[HotelApp.BL<br/>servicios · Abstractions] --> Domain[HotelApp.Domain<br/>entidades · constantes · reglas]
    Tests[HotelApp.Tests] --> BL
    Tests --> Domain
    ITests[HotelApp.IntegrationTests] --> DAL
```

La flecha **BL → DAL desaparece**. Ahora es la DAL la que depende de los contratos que define el negocio.

### Organización del código

| Proyecto | Contenido | Depende de |
|---|---|---|
| `HotelApp.Domain` | `Entities/` (Hotel, Room, Reservation…), `Constants/` (estados, roles, `ErrorCodes`, `HotelRules`), `Exceptions/` (`HotelAppException`, `BusinessRuleException`, `EntityValidationException`, `DataAccessException`) y `Rules/ReservationRules.cs` | Nada (solo .NET) |
| `HotelApp.BL` | Servicios y `Abstractions/` (interfaces de repositorio, `IUnitOfWork`, `TransactionIsolation`) | Domain |
| `HotelApp.DAL` | `HotelContext` (incluida toda la configuración de columnas), repositorios EF, `UnitOfWork` y migraciones | BL (contratos), Domain, EF Core |
| `HotelApp.Web` / `HotelApp.API` | Presentación. Registran la DAL solo para la inyección de dependencias. | BL, DAL |
| `HotelApp.Tests` | Pruebas unitarias con repositorios falsos en memoria | BL, Domain |
| `HotelApp.IntegrationTests` | Flujo de reservas contra SQL Server real | BL, DAL, Domain |

### Cambios principales

1. **`ReservationRules` (dominio puro).** Reúne las reglas de reservas como funciones sin acceso a datos:
   - `ValidateStayDates` (RN-003), `EnsurePrimaryGuestIsAdult` (RN-002), `EnsureDiscountAllowed` (RN-012)
   - `EnsureRoomsCanBeBooked` (RN-011), `EnsureCapacity` (RN-005), `InitialStatus` (RN-004)
   - `UnitPrice`/`Total` (RF-006), `CancellationPenalty` (RN-008), `EnsureCanCheckIn` (RN-004/RN-006), `IsLateCheckOut` (RN-007), `IsNoShow` (RN-009)
2. **`ReservationService` como orquestador.** Consulta los datos, delega las decisiones a `ReservationRules` y guarda. Los mensajes, los códigos de error y el orden de las validaciones se conservan, así que el comportamiento observable no cambia.
3. **`IUnitOfWork` sin SQL.** Usa el enum `TransactionIsolation` del negocio. La traducción a `IsolationLevel.Serializable` ocurre dentro de `UnitOfWork` (DAL), así que la reserva sigue usando una transacción serializable contra la doble reserva.
4. **Entidades sin detalles de base de datos.** Los atributos `[Key]` y `[Column(TypeName = "decimal(18,2)")]` salieron de las entidades. Las claves se resuelven por convención y los tipos decimales se configuran en `HotelContext`.
5. **La presentación no conoce la persistencia.** `EntityValidationException` y `DataAccessException` pasaron a `HotelApp.Domain/Exceptions`. Los controladores de la Web y el manejador de errores de la API ya no usan nada de `HotelApp.DAL`; solo `Program.cs` la registra para la inyección de dependencias.
6. **El esquema no se tocó.** Las tablas, columnas, tipos y longitudes son los mismos. Solo cambió dónde se declaran.

## 4. Verificación

Las salidas completas están en `docs/refactor/evidencias/`.

| Evidencia | Resultado | Archivo |
|---|---|---|
| Compilación de toda la solución | 0 errores, 0 advertencias | `compilacion.txt` |
| Pruebas unitarias (sin base de datos) | 32 de 32 correctas | `pruebas-unitarias.txt` |
| Las pruebas no cargan EF ni SQL Server | La salida solo contiene `HotelApp.Domain.dll`, `HotelApp.BL.dll` y `HotelApp.Tests.dll` | `pruebas-sin-base-de-datos.txt` |
| Esquema compatible | `dotnet ef migrations add VerifySchema` genera una migración **vacía** | `migracion-verificacion.txt` |
| Reserva exitosa y rechazada contra SQL Server | `RES-…` Confirmada, total RD$ 7,600.00; segunda reserva rechazada con **RN-001** | `pruebas-integracion.txt` |

### Cómo se comprobó que las reglas se prueban sin base de datos

- `HotelApp.Tests` solo referencia `HotelApp.BL` y `HotelApp.Domain`. Ninguno de los dos referencia la DAL ni EF Core, así que el proyecto **no puede** abrir una conexión aunque quisiera.
- `ReservationRulesTests` prueba las reglas como funciones puras.
- `ReservationServiceTests` ejecuta el servicio real con repositorios en memoria (`Fakes/`):
  - una reserva exitosa (estado, total, detalle, auditoría y transacción serializable)
  - rechazos por RN-001, RN-002, RN-005, RN-011, RN-012 y RN-013

### Cómo se comprobó la compatibilidad con el esquema actual

1. **Migración vacía:** al comparar el modelo refactorizado con la última migración, EF Core no detecta ningún cambio de tablas, columnas ni índices.
2. **Prueba de integración:**
   - crea una base aparte (`HotelAppDB_IntegrationTests`) aplicando las migraciones existentes
   - ejecuta el flujo real `ReservationService → DAL → SQL Server`
   - guarda una reserva y la lee de vuelta, y comprueba que una segunda reserva sobre la misma habitación se rechaza
   - al terminar borra esa base
3. **Aplicación real:** la API refactorizada respondió 200 en todos los listados contra `HotelAppDB`, y 422 (RN-003) en la búsqueda con fechas inválidas.

### Comandos para reproducir

```bash
dotnet build HotelApp.Web.slnx
dotnet test HotelApp.Tests
dotnet test HotelApp.IntegrationTests
dotnet ef migrations add VerifySchema --project HotelApp.DAL --startup-project HotelApp.Web
dotnet ef migrations remove --project HotelApp.DAL --startup-project HotelApp.Web
```

`dotnet test HotelApp.Tests` funciona con SQL Server apagado. `HotelApp.IntegrationTests` necesita SQL Server local.
