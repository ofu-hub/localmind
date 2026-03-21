# LocalMind

LocalMind is a self-hosted, privacy-first AI assistant for personal documents.

It runs fully locally with Docker, indexes your files into a retrieval pipeline, and lets you search or chat over them with citations. The current project is a full-stack MVP built to demonstrate senior-level backend architecture, local AI integration, and production-style engineering decisions.

## What It Does

- Upload local `PDF`, `TXT`, and `MD` documents
- Store files locally and keep metadata in PostgreSQL
- Extract text, split it into chunks, and generate embeddings
- Store vectors in Qdrant for semantic retrieval
- Run citation-aware RAG chat over indexed content
- Persist chat sessions and messages
- Manage active local AI settings
- Reindex and delete documents with cleanup across stores
- Run fully in Docker with a web UI and backend API

## Product Snapshot

**Documents**

![Documents screen](assets/documents.jpeg)

**Document Details**

![Document details](assets/documents-details.jpeg)

**Chat Workspace**

![Chat workspace](assets/chat.jpeg)

**Search Inspection**

![Search screen](assets/search.jpeg)

**AI Settings**

![Settings screen](assets/settings.jpeg)

## Architecture At A Glance

LocalMind is designed as a modular monolith with a clean separation between product workflows and infrastructure concerns.

- `Documents`: upload, file lifecycle, metadata
- `Indexing`: extraction, chunking, background processing, progress tracking
- `Search`: query embeddings and semantic retrieval
- `Chat`: sessions, messages, RAG orchestration, citations
- `Settings`: active provider/model configuration
- `AI Providers`: Ollama-backed chat and embeddings behind abstractions

Persistence split:

- `PostgreSQL`: system of record for documents, chunks, indexing jobs, chat sessions, messages, settings
- `Qdrant`: vector store for semantic retrieval
- local storage: original uploaded files

## Tech Stack

### Backend

- `.NET 10`
- `ASP.NET Core Web API`
- `EF Core`
- `PostgreSQL`
- background worker for indexing

### AI

- `Ollama`
- `Qdrant`
- default embedding model: `nomic-embed-text`
- default chat model: `qwen2.5:7b-instruct`

### Frontend

- `React`
- `TypeScript`
- `Vite`

### Infrastructure

- `Docker Compose`
- GPU-enabled Ollama runtime when supported by the host

## Core Behaviors

### Local-first RAG

The core pipeline is:

1. Upload a document
2. Persist the file locally
3. Extract text
4. Split into chunks
5. Generate embeddings through Ollama
6. Store vectors in Qdrant
7. Search relevant chunks
8. Build a grounded chat prompt
9. Return an answer with citations

### Large Document Handling

The current local baseline supports uploads up to `25 MB`.

Large-document indexing is hardened with:

- bounded embedding batches
- persisted indexing stages and progress
- chunk-size metrics for operator visibility
- longer timeouts for long-running local AI requests

### Language-aware Chat

Chat is expected to answer in the same language as the user's latest question.

- Russian question -> Russian answer
- English question -> English answer

## Quick Start

Start the full stack:

```powershell
docker compose up -d --build
```

Main URLs:

- Web UI: `http://localhost:3000`
- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`
- Qdrant: `http://localhost:6333`
- Ollama: `http://localhost:11434`

If Ollama models are not present yet:

```powershell
docker exec ollama-localmind-dev ollama pull nomic-embed-text
docker exec ollama-localmind-dev ollama pull qwen2.5:7b-instruct
```

## Using The App

### Documents

- Open `Documents`
- Upload a `PDF`, `TXT`, or `MD` file
- Wait until the document reaches `Available`
- Inspect indexing progress and details from the side panel

### Search

- Open `Search`
- Scope retrieval to specific documents or search globally
- Inspect semantic matches and their source snippets

### Chat

- Open `Chat`
- Create a session
- Optionally scope the conversation to selected documents
- Ask a question and review the returned citations

### Settings

- Open `Settings`
- Review the active chat and embedding models
- Save new settings when needed
- Reindex affected documents after embedding model changes

## Local Development

### Backend

```powershell
docker compose up -d postgres qdrant ollama
dotnet ef database update --project src\LocalMind.Infrastructure\LocalMind.Infrastructure.csproj --startup-project src\LocalMind.Api\LocalMind.Api.csproj
dotnet run --project src\LocalMind.Api\LocalMind.Api.csproj --launch-profile http
```

Local backend URLs:

- API: `http://localhost:5281`
- Swagger: `http://localhost:5281/swagger`

### Frontend

```powershell
cd src\LocalMind.Web
npm install
npm run dev
```

Local frontend URL:

- Vite dev server: `http://localhost:5173`

To target the Dockerized API from the frontend dev server:

```powershell
$env:LOCALMIND_API_URL='http://localhost:8080'
npm run dev
```

## Supported Inputs

- `.pdf`
- `.txt`
- `.md`

Current upload baseline:

- up to `25 MB` through both the API and the Dockerized web entry point

## Project Structure

```text
src/
  LocalMind.Api/
  LocalMind.Infrastructure/
  LocalMind.SharedKernel/
  LocalMind.Web/
  Modules/
tests/
  LocalMind.ArchitectureTests/
  LocalMind.IntegrationTests/
compose.yaml
```

## Why This Project Exists

LocalMind is intentionally positioned as a portfolio-grade pet project rather than a toy demo.

It demonstrates:

- modular monolith architecture
- practical clean architecture boundaries
- local AI integration with Ollama
- vector search with Qdrant
- asynchronous document indexing
- operational controls and observability
- a coherent full-stack developer workflow

## Current Status

The current repository includes a working full-stack MVP with:

- document upload and local storage
- extraction, chunking, embeddings, and indexing
- semantic search
- citation-aware chat
- AI settings management
- reindex and delete workflows
- minimal operator UI for `Documents`, `Chat`, `Search`, and `Settings`
- Dockerized runtime for the full stack

## License

This project is distributed under the terms of the repository license.
