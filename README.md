# Audio Processor API

This is a .NET 10 Web API project designed to handle audio file uploads and processing, utilizing Cloudflare R2 for storage and PostgreSQL for metadata persistence.

## Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/products/docker-desktop) & Docker Compose
- A [Cloudflare R2](https://www.cloudflare.com/developer-platform/r2/) bucket

## Getting Started

### 1. Configuration

1.  Clone the repository.
2.  Duplicate the `.env.example` file and rename it to `.env`:
    ```bash
    cp .env.example .env
    ```
3.  Open `.env` and fill in your Cloudflare R2 credentials:
    *   `R2_ACCESS_KEY`
    *   `R2_SECRET_KEY`
    *   `R2_ACCOUNT_ID`
    *   `R2_BUCKET_NAME` (Default: `audio-processor`)

### 2. Infrastructure (Database)

Start the PostgreSQL database using Docker Compose:

```bash
docker-compose up -d
```

This will start a Postgres instance on port **5434** (mapped from internal 5432) with the following default credentials:
*   User: `docker`
*   Password: `docker`
*   Database: `audio_processor_db`

### 3. Database Migrations

Before running the application for the first time, apply the Entity Framework Core migrations to create the database schema:

```bash
dotnet ef database update
```

### 4. Running the Application

Run the application using the .NET CLI:

```bash
dotnet run
```

The application will start (usually on `http://localhost:5018` or similar, check the console output).

## API Documentation

When running in the **Development** environment, you can access the interactive API documentation (Scalar) at:

*   **URL:** `http://localhost:<port>/openapi`

## Features

*   **Upload Audio:** Uploads `.mp3` or `.wav` files to Cloudflare R2.
*   **Storage:** Saves file metadata (UUID, URL, Extension) in PostgreSQL.
*   **Health Checks:** `/health` endpoint to verify Database and R2 connectivity.
