# Audio Processor API

.NET 10 Web API para upload de audio, compressao com FFmpeg (AAC/M4A), resumo com AssemblyAI e persistencia de metadados no PostgreSQL. Os arquivos ficam em storage S3-compatível (MinIO por padrão).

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

> Nota: o CORS esta liberado para todas as origens enquanto desenvolve localmente.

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

Resposta `200`:
```json
{
  "key": "audio/<uuid>.m4a",
  "url": "http://<endpoint>/<bucket>/audio/<uuid>.m4a",
  "summary": "..."
}
```

### `POST /audio/upload/async`

Envia o arquivo e devolve um `jobId` para acompanhar o processamento via SSE.

Resposta `202`:
```json
{
  "jobId": "<guid>"
}
```

### `GET /audio/upload/{jobId}/events`

SSE com eventos de progresso do processamento.

Stages mais comuns:
- `queued`
- `processing_started`
- `compressing_started` / `compressing_completed`
- `summarizing_started` / `summarizing_completed`
- `uploading_started` / `uploading_completed`
- `saving_started` / `saving_completed`
- `completed`
- `failed`

Exemplo (curl):
```bash
curl -N http://localhost:<port>/audio/upload/<jobId>/events
```

> Observacao: o job e mantido em memoria. Se o servidor reiniciar, o historico do job e perdido.

### `GET /audio/buckets`

Lists buckets from the configured S3-compatible store.

### `GET /audio/files?limit=20&offset=0`

Lista arquivos com metadados. Inclui `summary` e `originalFileName`.

Resposta `200`:
```json
{
  "total": 42,
  "limit": 20,
  "offset": 0,
  "files": [
    {
      "id": 1,
      "fileStoreUuid": "00000000-0000-0000-0000-000000000000",
      "url": "http://<endpoint>/<bucket>/audio/<uuid>.m4a",
      "publicUrl": "http://<endpoint>/<bucket>/audio/<uuid>.m4a",
      "extension": ".m4a",
      "originalFileName": "gravacao.wav",
      "summary": "...",
      "createdAt": "2026-02-04T10:20:30.000Z"
    }
  ]
}
```

### `GET /audio/files/{id}`

Retorna os metadados de um arquivo (inclui `summary`).

### `DELETE /audio/files/{id}`

Remove o arquivo do bucket e apaga o registro no banco.

## Tests

```bash
dotnet test tests/AudioProcessor.Tests/AudioProcessor.Tests.csproj
```

## Notes

- The app loads `.env` automatically via `DotNetEnv`.
- `ffmpeg` must be installed and reachable in `PATH`.
- Audio summaries are trimmed to 50 characters.
