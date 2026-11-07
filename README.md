# Maskan AI - Real Estate Platform Backend

Backend service powering the Maskan AI smart real estate ecosystem in Egypt. Built with ASP.NET Core 10 Web API, Entity Framework Core, SQL Server, and machine learning property valuation integration.

[![Build Status](https://img.shields.io/badge/build-passing-brightgreen?style=flat-square)](https://github.com/Mahmoud-Megahed1/Maskan-Backend)
[![Runtime](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![ORM](https://img.shields.io/badge/EF%20Core-10.0-green?style=flat-square)](https://learn.microsoft.com/ef/core)
[![Database](https://img.shields.io/badge/MS%20SQL%20Server-2022-CC292B?style=flat-square&logo=microsoftsqlserver)](https://www.microsoft.com/sql-server)
[![Security](https://img.shields.io/badge/Auth-Identity%20%2B%20JWT-blue?style=flat-square)](https://jwt.io/)

---

## Architecture & System Context

```mermaid
flowchart LR
    Client([React Native Expo Mobile Client]) -->|HTTPS / Bearer JWT| API[Maskan.API]
    API -->|3NF Relational Mapping| DB[(MS SQL Server / MaskanDb)]
    API -->|Inference Request| AI[Python Valuation Engine]
    API -->|Media Storage| Storage[Local Static Files / Blob Storage]
```

### Technology Matrix

| Layer / Concern | Technology | Version | Architectural Responsibility |
| :--- | :--- | :--- | :--- |
| **Runtime & Host** | ASP.NET Core Web API | 10.0 | High-performance HTTP request processing |
| **Object Relational Mapper** | Entity Framework Core | 10.0 | Code-First migrations, 3NF schema mapping |
| **Database Engine** | Microsoft SQL Server | 2022 | Persistent transactional data store |
| **Authentication & AuthZ** | ASP.NET Core Identity + JWT | 10.0 | Role-based stateless bearer authentication |
| **API Documentation** | OpenAPI Specification | 10.0 | Interactive API contract and schema discovery |

---

## Domain Model & Schema Design

The relational schema strictly enforces Third Normal Form (3NF) to eliminate insertion, update, and deletion anomalies:

- **Identity Bounded Context:** `ApplicationUser`, `IdentityRole`, Claims, and User Tokens.
- **Geographic Bounded Context:** `City` and `District` (covering 6 Egyptian governorates and 68+ granular micro-districts and major compounds).
- **Property Bounded Context:** `Property`, `PropertyImage`, `Amenity`, and `PropertyAmenity` (composite many-to-many relationship).
- **Interaction Bounded Context:** `Favorite` (enforcing unique indexing on UserId + PropertyId), `Inquery` (scheduled site visits), and `Message` (in-app direct messaging).

---

## Getting Started

### Prerequisites
- .NET 10.0 SDK
- Microsoft SQL Server (LocalDB, Express, or Developer Edition)
- Visual Studio 2022 (v17.12+) or Visual Studio Code with C# Dev Kit

### Local Setup & Execution

1. Clone repository:
```bash
git clone https://github.com/Mahmoud-Megahed1/Maskan-Backend.git
cd Maskan-Backend
```

2. Configure database connection:
Update `Maskan.API/appsettings.json` with your local SQL Server instance:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=MaskanDb;Trusted_Connection=true;TrustServerCertificate=true;MultipleActiveResultSets=true"
}
```

3. Run the application:
```bash
dotnet run --project Maskan.API/Maskan.API.csproj
```
On startup, `DbInitializer.cs` automatically executes pending migrations and populates default roles, the system administrator account, amenities, and Egyptian geographic districts.

---

## Project Structure

```text
Maskan.API/
├── Controllers/       RESTful API endpoints (Auth, Properties, Favorites, Chats)
├── Data/              DbContext, Fluent API entity configurations, seed routines
├── DTOs/              Strongly-typed data contracts decoupled from domain entities
├── Entities/          3NF relational domain models
├── Migrations/        EF Core migration timeline
└── Program.cs         Middleware configuration and dependency injection pipeline
```

---

## Author & Engineering Lead

- **Mahmoud Megahed** - Backend Lead & Database Architect
- Faculty of Computers and Information, Damietta University (IS Department)
