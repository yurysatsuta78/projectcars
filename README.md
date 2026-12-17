# ProjectCars — Microservices Auto Classifieds Platform

Full-stack automotive classifieds marketplace built with **.NET 10** (Clean Architecture, Minimal APIs, CQRS with MediatR + FluentValidation), **React 19 + TypeScript** (Vite, Tailwind CSS v4, TanStack Query, Zod, Motion), and **Docker Compose**.

## Architecture

### Frontend (`frontend/`)
- **React 19 + TypeScript (strict)** with feature-based modular architecture (`src/features/{auth,catalog,listings,favourites,profile,admin}` + `src/shared/ui`).
- **Dark Obsidian / Orange / Gold theme** powered by **Tailwind CSS v4** and **Motion (`motion/react`)** with `<MotionConfig reducedMotion="user">`.
- **Server state & validation**: **TanStack Query**, **React Hook Form + Zod**, automatic single-flight JWT refresh on `401`, and **USD / BYN / RUB** currency switcher.
- **Nginx Reverse Proxy** (`http://localhost:3000`) serving the production SPA and proxying `/api/*` same-origin to `api-gateway:8080`.

### Backend (`src/`)
- **ApiGateway (`ProjectCars.ApiGateway`)** — YARP Reverse Proxy, CORS, Rate Limiting (`http://localhost:5000`).
- **Identity Service** — Registration, Login (JWT + Refresh Tokens in `HttpOnly` cookies), Profile management, Password change, Role-based authorization (`User`, `Admin`).
- **Catalog Service** — Brands, Models, Generations, Regions, Cities with **Redis** caching, **MinIO (S3)** image storage, and **RabbitMQ** integration events.
- **Listings Service** — Car listings lifecycle (`Active`, `Hidden`, `Sold`), multi-filter search with sorting & pagination, image management via **MinIO**, user favourites (including `GET /api/v1/favourites/ids`), and **MassTransit** consumers maintaining local read replicas.
- **BuildingBlocks** — Shared `Result`/`Error` pattern, `ValidationBehavior`, integration event contracts, `MinioFileStorageService` (SkiaSharp), `RedisCacheService`, and JWT/ProblemDetails web extensions.

## Quick Start (Docker)

1. Copy the environment template and fill in your own secrets:
   ```bash
   cp .env.example .env
   ```
   > Never commit `.env` to Git.

2. Start all infrastructure, microservices, and the production frontend:
   ```bash
   docker compose up --build -d
   ```

3. *(Optional)* Run the frontend in **dev mode with Vite HMR** (`http://localhost:5173`) connected to the Docker backend:
   ```bash
   docker compose -f docker-compose.yml -f docker-compose.dev.yml up frontend
   ```

4. Endpoints & Consoles:
   - **Frontend (Production / Nginx)**: `http://localhost:3000`
   - **Frontend (Dev / Vite HMR)**: `http://localhost:5173`
   - **Swagger UI (all microservices)**: `http://localhost:5000/swagger`
   - **API Gateway**: `http://localhost:5000`
   - **RabbitMQ Management**: `http://localhost:15672`
   - **MinIO Console**: `http://localhost:9001`
   - **PostgreSQL**: `localhost:5432` (`identity_db`, `catalog_db`, `listings_db`)
   - **Redis**: `localhost:6379`
