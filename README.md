# Mini Smart Parking Management System — Software Architecture & UML Design

A simple, practical, university-ready software architecture for a **Mini Smart Parking Management System** built on **.NET 10**, **Blazor WebAssembly**, **ASP.NET Core Web API**, **Entity Framework Core**, **SQLite**, **Docker**, **Docker Compose**, and **Docker Desktop Kubernetes**.

---

## 1. Technology Stack

| Layer | Technology | Role |
| :--- | :--- | :--- |
| **Language** | C# (.NET 10) | Shared language across frontend, backend, models, and DTOs |
| **Frontend** | Blazor WebAssembly (`SmartParking.Client`) | Razor components (`Login`, `Register`, `Parking`, `Reservations`) + `ApiService` |
| **Backend** | ASP.NET Core Web API (`SmartParking.Server`) | REST API, JWT authentication, business logic, static hosting of Blazor WASM |
| **Data Access** | Entity Framework Core | ORM, LINQ queries, transactional `SaveChangesAsync()`, SQLite configuration |
| **Database** | SQLite | Embedded file-based relational database (`smartparking.db`) |
| **Containerization** | Docker & Docker Compose | Single application container + persistent Docker volume |
| **Orchestration** | Docker Desktop Kubernetes | Minimal single-replica `Deployment`, `Service`, `PVC`/`PV`, `ConfigMap`, `Secret` |

---

## 2. Diagram Explanations

### Diagram 1: Overall System Architecture (`diagrams/01_system_architecture.png` | `puml/01_system_architecture.puml`)
- **Frontend (`SmartParking.Client`)**: Compiled to WebAssembly and served statically from `SmartParking.Server/wwwroot/`. Runs in the user's browser and communicates exclusively with the backend over HTTP/JSON REST calls via `ApiService`, attaching the JWT Bearer token to protected requests.
- **Backend (`SmartParking.Server`)**: Organized into lightweight **Controllers**, **Services**, **Models**, **DTOs**, and **Data (`AppDbContext`)** using built-in ASP.NET Core constructor dependency injection—no Clean Architecture boilerplate, MediatR, CQRS, or Repository/Unit of Work wrappers.
- **Database (SQLite)**: Embedded inside the ASP.NET Core process, reading and writing `smartparking.db` on a mounted persistent volume.

### Diagram 2: UML Class Diagram (`diagrams/02_class_diagram.png` | `puml/02_class_diagram.puml`)
- Shows the domain entities (`User`, `ParkingSlot`, `Reservation`), enums (`ParkingSlotStatus`, `ReservationStatus`), EF Core `AppDbContext`, backend controllers (`AuthController`, `ParkingSlotsController`, `ReservationsController`), services (`AuthService`, `ParkingSlotService`, `ReservationService`), DTOs (`RegisterDto`, `LoginDto`, `CreateReservationDto`, `ReservationResponseDto`), and Blazor frontend components (`Login`, `Register`, `Parking`, `Reservations`, `ApiService`).
- Enforces multiplicities: one `User` places `0..*` `Reservation`s; one `ParkingSlot` has `0..*` `Reservation`s over time (with at most one `Active` reservation at any moment).

### Diagram 3: UML Use Case Diagram (`diagrams/03_use_case_diagram.png` | `puml/03_use_case_diagram.puml`)
- Defines the single actor (**Registered User**) and all 7 core use cases: **Register**, **Login**, **View All Parking Slots**, **View Available Parking Slots**, **Reserve Parking Slot** (includes viewing available slots), **View My Reservations**, and **Release Reservation** (includes viewing user reservations).

### Diagram 4A: Reservation Sequence Diagram (`diagrams/04a_sequence_reservation.png` | `puml/04a_sequence_reservation.puml`)
- Traces `User → Blazor Frontend → ReservationsController → ReservationService → AppDbContext → SQLite`.
- **Success path**: Validates JWT, starts an immediate SQLite transaction, confirms the slot exists and is `Available`, inserts an `Active` `Reservation`, updates `ParkingSlot.Status` to `Occupied`, commits, and returns `201 Created`.
- **Failure paths**: Returns `404 Not Found` if the slot does not exist, or `409 Conflict` if the slot is already `Occupied` or a concurrent request triggers the SQLite partial unique index constraint.

### Diagram 4B: Release Sequence Diagram (`diagrams/04b_sequence_release.png` | `puml/04b_sequence_release.puml`)
- Traces `User → Blazor Frontend → ReservationsController → ReservationService → AppDbContext → SQLite`.
- **Success path**: Validates JWT, starts an immediate transaction, loads the reservation and slot, verifies ownership (`Reservation.UserId == userId`) and `Active` status, sets `Status = Completed` and `ReleasedAt = DateTime.UtcNow`, sets `ParkingSlot.Status = Available`, commits, and returns `200 OK`.
- **Failure paths**: Returns `404 Not Found` if missing, `403 Forbidden` if owned by another user, or `400 Bad Request` if already `Completed`.

### Diagram 5: Docker Deployment Diagram (`diagrams/05_docker_deployment.png` | `puml/05_docker_deployment.puml`)
- Uses a **single application container** (`smartparking-app`) running `SmartParking.Server`, which hosts the compiled Blazor WASM static files in `wwwroot/` and embeds SQLite.
- **No separate database container**: SQLite is an embedded in-process library, so a separate DB container is unnecessary and inappropriate.
- **`Dockerfile` responsibilities**: Multi-stage build using the .NET 10 SDK to publish `SmartParking.Server` (including `SmartParking.Client` static assets) into a lightweight ASP.NET Core runtime image.
- **`docker-compose.yml` responsibilities**: Builds/runs `smartparking-app`, maps port `8080:8080`, injects environment variables (`ConnectionStrings__DefaultConnection`, `Jwt__Key`), attaches the `smartparking-net` bridge network, and mounts the named persistent volume `smartparking_data` to `/app/data` so `smartparking.db` survives container restarts.

### Diagram 6: Kubernetes Deployment Diagram (`diagrams/06_kubernetes_deployment.png` | `puml/06_kubernetes_deployment.puml`)
- Minimal Docker Desktop Kubernetes topology inside namespace `smartparking`:
  - `Deployment` (`smartparking-deployment`, **`replicas: 1`**) managing one Pod (`smartparking-pod`).
  - `Service` (`smartparking-service`, `NodePort` / `LoadBalancer`) exposing port `80` to container port `8080`.
  - `ConfigMap` (`smartparking-config`) for non-sensitive environment configuration and `Secret` (`smartparking-secret`) for `Jwt__Key`.
  - `PersistentVolumeClaim` (`sqlite-pvc`, `ReadWriteOnce`) bound to a `PersistentVolume` (`sqlite-pv`) mounted at `/app/data`.
- **Why 1 replica?** SQLite uses file-level locking on a single local database file. Horizontally scaling multiple independent application pods against a shared SQLite file causes write-lock contention (`SQLITE_BUSY`) and risk of file corruption. A single replica with `ReadWriteOnce` storage is the correct, simple design for SQLite.

### Diagram 7: Database ER Diagram (`diagrams/07_database_er_diagram.png` | `puml/07_database_er_diagram.puml`)
- Three tables: `Users`, `ParkingSlots`, and `Reservations`.
- **Double-booking prevention**: Combines EF Core transactional updates (`BEGIN IMMEDIATE`) with a SQLite **partial unique index**:
  ```sql
  CREATE UNIQUE INDEX IX_Reservations_ActiveSlot
  ON Reservations (ParkingSlotId)
  WHERE Status = 'Active';
  ```
  Even under simultaneous requests, SQLite guarantees only one `Active` reservation can exist per `ParkingSlotId`.

---

## 3. REST API Endpoint Documentation

All protected endpoints require `Authorization: Bearer <jwt_token>`.

| Endpoint | Method | Auth | Request Body (DTO) | Success Response | Error Codes |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `/api/auth/register` | `POST` | Public | `RegisterDto` (`FullName`, `Email`, `Password`) | `201 Created` | `400 Bad Request`, `409 Conflict` (email exists) |
| `/api/auth/login` | `POST` | Public | `LoginDto` (`Email`, `Password`) | `200 OK` (`{ token }`) | `401 Unauthorized` |
| `/api/parking-slots` | `GET` | JWT | — | `200 OK` (`List<ParkingSlot>`) | `401 Unauthorized` |
| `/api/parking-slots/available` | `GET` | JWT | — | `200 OK` (`List<ParkingSlot>`) | `401 Unauthorized` |
| `/api/reservations` | `POST` | JWT | `CreateReservationDto` (`ParkingSlotId`) | `201 Created` (`ReservationResponseDto`) | `401`, `404 Not Found`, `409 Conflict` |
| `/api/reservations/my` | `GET` | JWT | — | `200 OK` (`List<ReservationResponseDto>`) | `401 Unauthorized` |
| `/api/reservations/{id}/release` | `POST` | JWT | — | `200 OK` | `400 Bad Request`, `401`, `403 Forbidden`, `404 Not Found` |

---

## 4. Proposed Visual Studio Solution & Project Structure

```text
SmartParking/
│
├── SmartParking.sln
│
├── SmartParking.Client/                  # Blazor WebAssembly Frontend
│   ├── Components/
│   │   ├── Pages/
│   │   │   ├── Login.razor
│   │   │   ├── Register.razor
│   │   │   ├── Parking.razor
│   │   │   └── Reservations.razor
│   │   └── Layout/
│   ├── Services/
│   │   └── ApiService.cs
│   └── wwwroot/
│
├── SmartParking.Server/                  # ASP.NET Core Web API + Static WASM Host
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── ParkingSlotsController.cs
│   │   └── ReservationsController.cs
│   ├── Models/
│   │   ├── User.cs
│   │   ├── ParkingSlot.cs
│   │   └── Reservation.cs
│   ├── DTOs/
│   │   ├── RegisterDto.cs
│   │   ├── LoginDto.cs
│   │   ├── CreateReservationDto.cs
│   │   └── ReservationResponseDto.cs
│   ├── Services/
│   │   ├── AuthService.cs
│   │   ├── ParkingSlotService.cs
│   │   └── ReservationService.cs
│   ├── Data/
│   │   └── AppDbContext.cs
│   ├── wwwroot/                          # Hosts compiled SmartParking.Client files
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Dockerfile
│   └── docker-compose.yml
│
└── README.md
```
