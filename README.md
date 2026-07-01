# Audio Transcriber RAG

Audio Transcriber RAG is a self-hosted audio/video transcription and retrieval-augmented chat stack. It combines a .NET 10 backend, a Blazor WebAssembly client, PostgreSQL with pgvector, and inference services for speech-to-text, chat, and embeddings.

## What it does

- Upload audio or video files and create transcripts.
- Store transcripts and bullet points in PostgreSQL.
- Ask questions about a transcript through a chat-style RAG workflow.
- Download the original uploaded media when needed.
- Run the full stack locally with Docker Compose.

## Architecture

The repository is organized around one current production stack:

- [backend/Backend](backend/Backend) contains the ASP.NET Core app, API endpoints, services, database context, migrations, and server-side rendering entry point.
- [backend/Backend.Client](backend/Backend.Client) contains the Blazor WebAssembly client that is hosted by the backend.
- [compose.yml](compose.yml) defines the runtime stack for PostgreSQL, the backend, Whisper, LLM, and embedding services.
- [backend/db_init](backend/db_init) contains database bootstrap scripts that initialize pgvector and the development database.

The app runs as a single web application backed by API endpoints under `/api/v1`.

## Main Components

### Backend

The backend is an ASP.NET Core 10 application with:

- Entity Framework Core and PostgreSQL.
- pgvector support for vector search.
- FluentValidation request validation.
- Swagger/OpenAPI in development.
- MudBlazor for UI services.
- Hosted background processing for transcript jobs.

### Client

The client is a Blazor WebAssembly app hosted by the backend.

It uses MudBlazor and talks to the backend through the same origin.

### Inference Services

The Compose stack includes separate containers for:

- `whisper` for speech-to-text.
- `llm` for transcript chat / answer generation.
- `embedding` for embedding generation.

These services are wired into the backend through environment variables.

## API Surface

The backend exposes these main endpoint groups:

- `/api/v1/transcripts`
- `/api/v1/bulletpoints`

Transcript operations include listing, retrieving, creating, updating, deleting, chat over a transcript, downloading the transcript media file, and retrieving download metadata.

Bullet point operations include listing, retrieving, creating, updating, and deleting bullet points.

In development, Swagger UI is available at `/api/docs`.

## How It Works

### Transcription and Chat Flow

```mermaid
flowchart TD
 A[User uploads audio/video] --> B[POST /api/v1/transcripts]
 B --> C[Transcript row created with Pending status]
 C --> D[Transcript id is enqueued]
 D --> E[TranscriptProcessingWorker dequeues job]
 E --> F[Load transcript and mark as Processing]
 F --> G[MediaProcessor extracts audio chunks]
 G --> H[Whisper transcribes each chunk]
 H --> I[Raw transcript text is assembled]
 I --> J[LLM cleans transcript text]
 J --> K[LLM creates semantic chunks]
 K --> L[Embeddings are generated for each chunk]
 J --> M[LLM generates summary and description]
 J --> N[LLM extracts bullet points]
 L --> O[Transcript chunks saved]
 M --> O
 N --> O
 O --> P[Transcript marked Completed]

 Q[User asks a question] --> R["POST /api/v1/transcripts/{id}/chat"]
 R --> S[Backend validates the question]
 S --> T[Transcript service retrieves transcript context]
 T --> U[LLM generates the answer]
 U --> V[Chat response returned]

 E --> W[If processing fails]
 W --> X[Transcript marked Failed]
```

### Database Tables

```mermaid
erDiagram
 TRANSCRIPT {
  uuid Id PK
  string Title
  string FileName
  string Language
  string Description
  string Content
  string ContentRaw
  string Summary
  string Status
  datetime CreatedAt
  datetime UpdatedAt
  datetime DeletedAt
 }

 BULLETPOINT {
  uuid Id PK
  string Title
  string Content
  int Position
  datetime CreatedAt
  datetime UpdatedAt
  datetime DeletedAt
  uuid TranscriptId FK
 }

 TRANSCRIPTCHUNK {
  uuid Id PK
  uuid TranscriptId FK
  int ChunkIndex
  string Content
  vector Embedding
  datetime CreatedAt
  datetime UpdatedAt
 }

 TRANSCRIPT ||--o{ BULLETPOINT : contains
 TRANSCRIPT ||--o{ TRANSCRIPTCHUNK : contains
```

## Prerequisites

To run the full stack locally you need:

- Linux
- 16GB VRAM GPU (e.g., Radeon RX 9070 XT GPU) for accelerated inference
- Docker and Docker Compose.
- Model files mounted in `models/`.

The backend targets .NET 10. If you want to run it outside Docker, install the .NET 10 SDK.

## Linux

Both Whisper and LLM default models are downloaded from Hugging Face into `models/` directory.

You can also provide your own models in the `models/` directory. In this case you must modify the [llm/Dockerfile](./llm/Dockerfile) and [whisper/Dockerfile](./whisper/Dockerfile) to point to your model files.

By default the target GPU is set to `AMDGPU_TARGETS=gfx1201`, which is the Radeon RX 9070 XT. Change it to your GPU in the [llm/Dockerfile](./llm/Dockerfile) if needed.

## Windows & Mac

The inference services are not supported on Windows or Mac. You can run the backend and PostgreSQL on Windows or Mac, but you must provide external inference services for Whisper, LLM, and embedding.

Point the backend to your inference services by setting the `WHISPER_URL`, `LLM_URL`, and `EMBEDDING_URL` environment variables in the `.env` file.

Comment out or remove the `whisper`, `llm`, and `embedding` services in the [compose.yml](compose.yml) file.

## Local Development

### 1. Configure environment variables

The Compose file expects a `.env` file or equivalent shell environment variables for values such as:

- `POSTGRES_USER`
- `POSTGRES_PASSWORD`
- `POSTGRES_DB`
- `POSTGRES_PORT`
- `BACKEND_PORT`
- `WHISPER_PORT`
- `LLM_PORT`
- `EMBEDDING_PORT`
- `ENVIRONMENT`
- `CONNECTION_STRING`
- `CONNECTION_STRING_DEV`
- `UPLOADS_DIR_NAME`
- `WHISPER_URL`
- `LLM_URL`
- `EMBEDDING_URL`

The [appsettings.Development.json](/backend/Backend/appsettings.Development.json) file shows the default local service layout:

- Whisper: `http://localhost:8081/inference`
- LLM: `http://localhost:8082/v1/chat/completions`
- Embedding: `http://localhost:8083/embeddings`
- PostgreSQL database: `ragdb_dev`
- PostgreSQL user: `raguser_dev`

### 2. Start the stack

Run Compose from the repository root:

```bash
docker compose up --build -d
```

This starts:

- `db` on the configured PostgreSQL port.
- `backend` on the configured backend port.
- `whisper`, `llm`, and `embedding` on their configured ports.

### 3. Open the app

Once the containers are healthy, open the backend URL exposed by Compose. The backend hosts both the API and the Blazor client.

In development, you can also open the Swagger UI at `/api/docs`.

## Running Without Docker

You can run the backend directly if you provide a PostgreSQL instance and the inference service URLs.

1. Set the `AppEnvironment` configuration values used by the backend.
2. Point `ConnectionString` at your PostgreSQL database.
3. Point `WhisperUrl`, `LlmUrl`, and `EmbeddingUrl` at the inference services.
4. Run the backend project from [backend/Backend](backend/Backend).

The backend listens on port `8080` in development.

## Database Setup

The PostgreSQL container uses the scripts in [backend/db_init](backend/db_init) to initialize:

- pgvector support.
- The development database schema and seed data.

The backend also applies Entity Framework migrations at startup.

## Storage

Uploaded media is stored under the uploads directory configured by `AppEnvironment__UploadsDirName`.

The Compose stack also persists:

- PostgreSQL data in the `rag_postgres_data` volume.
- ASP.NET Core data protection keys in the `rag_dataprotection_keys` volume.
- Hugging Face cache data in the `rag_hf_cache` volume.

## Repository Layout

- [backend/Backend](backend/Backend) - ASP.NET Core backend, API endpoints, services, migrations, and server host.
- [backend/Backend.Client](backend/Backend.Client) - Blazor WebAssembly client.
- [backend/db_init](backend/db_init) - PostgreSQL bootstrap scripts.
- [compose.yml](compose.yml) - Full Docker Compose stack.
- [models](models) - Local model files mounted into the inference containers.
- [whisper](whisper) - Whisper inference service container.
- [llm](llm) - LLM inference service container.
- [embedding](embedding) - Embedding service container.

## Notes

- The current repository is the .NET and containerized stack.
- The backend enables interactive server and WebAssembly components in the same host application.
- Validation is enforced through FluentValidation filters on create and update endpoints.

## Troubleshooting

- If the database does not start, confirm that your PostgreSQL credentials and port values are present in the environment.
- If transcript uploads fail, check that the uploads directory exists and that the backend container can write to it.
- If chat or transcription requests fail, verify that the Whisper, LLM, and embedding service URLs match the running containers.
- If Swagger does not appear, confirm that the backend is running in Development mode.
