# LocalMind

LocalMind is a self-hosted, privacy-first AI assistant for personal documents.

The project currently includes a working full-stack MVP:
- document upload for `PDF`, `TXT`, and `MD`
- local file storage
- extraction, chunking, embeddings, and Qdrant indexing
- semantic search
- citation-aware RAG chat
- AI settings management
- document reindex and delete workflows
- minimal web UI for `Documents`, `Chat`, `Search`, and `Settings`

## Stack

- `.NET 10`
- ASP.NET Core Web API
- PostgreSQL
- Qdrant
- Ollama
- React
- TypeScript
- Vite
- Docker Compose

## Quick Start

Start the full local stack:

```powershell
docker compose up -d --build
```

Main URLs:
- Web UI: `http://localhost:3000`
- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`
- Qdrant: `http://localhost:6333`
- Ollama: `http://localhost:11434`

Default local model baseline:
- embedding: `nomic-embed-text`
- chat: `qwen2.5:7b-instruct`

If the Ollama models are not present yet:

```powershell
docker exec ollama-localmind-dev ollama pull nomic-embed-text
docker exec ollama-localmind-dev ollama pull qwen2.5:7b-instruct
```

## Local Development

Backend:

```powershell
docker compose up -d postgres qdrant ollama
dotnet ef database update --project src\LocalMind.Infrastructure\LocalMind.Infrastructure.csproj --startup-project src\LocalMind.Api\LocalMind.Api.csproj
dotnet run --project src\LocalMind.Api\LocalMind.Api.csproj --launch-profile http
```

Frontend:

```powershell
cd src\LocalMind.Web
npm install
npm run dev
```

Default local URLs:
- Web dev server: `http://localhost:5173`
- Local API: `http://localhost:5281`

If you want the frontend dev server to target the Dockerized API instead:

```powershell
$env:LOCALMIND_API_URL='http://localhost:8080'
npm run dev
```