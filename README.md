# Audio Processor API

.NET 10 Web API for uploading audio files, compressing them with FFmpeg (AAC/M4A), generating summaries with AssemblyAI, and persisting metadata in PostgreSQL. Files are stored in an S3-compatible object store (MinIO by default).

## Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/products/docker-desktop) & Docker Compose (for Postgres + MinIO)
- [FFmpeg](https://ffmpeg.org/download.html) available in your `PATH`
- AssemblyAI API key

## Getting Started

### 1. Configuration

1. Clone the repository.
2. Duplicate the `.env.example` file and rename it to `.env`:
   ```bash
   cp .env.example .env
   ```
3. Fill in the environment variables:

| Variable | Description |
| --- | --- |
| `S3_ACCESS_KEY` | S3/MinIO access key |
| `S3_SECRET_KEY` | S3/MinIO secret key |
| `S3_ENDPOINT` | S3/MinIO endpoint (`host:port` for local MinIO) |
| `S3_BUCKET_NAME` | Bucket name (default `audio-processor`) |
| `DATABASE_URL` | Postgres connection string |
| `ASSEMBLYAI_API_KEY` | AssemblyAI API key |
| `ASSEMBLYAI_BASE_URL` | AssemblyAI base URL (default `https://api.assemblyai.com`) |

### 2. Infrastructure (Database + File Store)

Start PostgreSQL and MinIO using Docker Compose:

```bash
docker-compose up -d
```

Postgres will be available on port **5434** with:
- User: `docker`
- Password: `docker`
- Database: `audio_processor_db`

MinIO will be available on:
- API: `http://localhost:9000`
- Console: `http://localhost:9001` (login with `minioadmin` / `minioadmin`)

Create the bucket configured in `S3_BUCKET_NAME` (default: `audio-processor`) in the MinIO console before running the API.

### 3. Database Migrations

Apply the Entity Framework Core migrations:

```bash
dotnet ef database update
```

If you don’t have the tool installed:

```bash
dotnet tool install --global dotnet-ef
```

### 4. Running the Application

```bash
dotnet run
```

The API will start on `http://localhost:<port>` (check the console output).

## API Documentation

In **Development**, the OpenAPI/Scalar UI is available at:

- `http://localhost:<port>/openapi`

## Endpoints

### `POST /audio/upload`

Uploads an audio file, compresses it to AAC, generates a summary, stores the file, and persists metadata.

- Content-Type: `multipart/form-data`
- Field name: `file`
- Allowed extensions: `.mp3`, `.wav`
- Max size: 10 MB

Example:

```bash
curl -F "file=@/path/to/audio.wav" http://localhost:<port>/audio/upload
```

### `GET /audio/buckets`

Lists buckets from the configured S3-compatible store.

## Tests

```bash
dotnet test tests/AudioProcessor.Tests/AudioProcessor.Tests.csproj
```

## Notes

- The app loads `.env` automatically via `DotNetEnv`.
- `ffmpeg` must be installed and reachable in `PATH`.
- Audio summaries are trimmed to 50 characters.
