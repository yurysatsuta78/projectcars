# ProjectCars — Microservices Auto Classifieds Backend

Backend platform for an automotive classifieds marketplace built with **.NET 10**, **Clean Architecture**, **Minimal APIs**, **CQRS (MediatR + FluentValidation)**, and **Docker Compose**.

## Architecture

- **ApiGateway (`ProjectCars.ApiGateway`)** — YARP Reverse Proxy, CORS, Rate Limiting (`http://localhost:5000`).
- **Identity Service** — Registration, Login (JWT + Refresh Tokens in `HttpOnly` cookies), Profile management, Password change, Role-based authorization (`User`, `Admin`).
- **Catalog Service** — Brands, Models, Generations, Regions, Cities with **Redis** caching, **MinIO (S3)** image storage, and **RabbitMQ** integration events.
- **Listings Service** — Car listings lifecycle (`Active`, `Hidden`, `Sold`), multi-filter search with sorting & pagination, image management via **MinIO**, user favourites, and **MassTransit** consumers maintaining local read replicas.
- **BuildingBlocks** — Shared `Result`/`Error` pattern, `ValidationBehavior`, integration event contracts, `MinioFileStorageService` (SkiaSharp), `RedisCacheService`, and JWT/ProblemDetails web extensions.

## Quick Start (Docker)

1. Copy the environment template and fill in your own secrets:
   ```bash
   cp .env.example .env
   ```
   > Never commit `.env` to Git.

2. Start all infrastructure and microservices:
   ```bash
   docker compose up --build
   ```

3. Endpoints & Consoles:
   - **Swagger UI (all microservices)**: `http://localhost:5000/swagger`
   - **API Gateway**: `http://localhost:5000`
   - **RabbitMQ Management**: `http://localhost:15672`
   - **MinIO Console**: `http://localhost:9001`
   - **PostgreSQL**: `localhost:5432` (`identity_db`, `catalog_db`, `listings_db`)
   - **Redis**: `localhost:6379`
