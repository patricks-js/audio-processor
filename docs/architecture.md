# Arquitetura do Audio Processor

Este documento descreve a arquitetura simplificada da aplicação Audio Processor.

```mermaid
graph TD
    Client[Cliente / Frontend]
    
    subgraph "Audio Processor API"
        API[Endpoints da API]
        
        subgraph "Use Cases (Lógica de Negócio)"
            UploadUC[UploadAudioFile]
            SaveUC[SaveAudioFile]
            SummaryUC[ExtractAudioSummary]
            JobStore[AudioJobStore]
        end
        
        subgraph "Gateways / Serviços"
            CompressService[AudioCompressService]
            FileService[FileStoreService]
            AiClient[AssemblyAiClient]
        end
        
        subgraph "Acesso a Dados"
            DbContext[AppDbContext]
        end
    end
    
    subgraph "Infraestrutura Externa"
        DB[(PostgreSQL)]
        Storage[(Object Storage - MinIO/S3)]
        AI_API(AssemblyAI API)
    end

    %% Fluxo Principal
    Client -->|HTTP POST /upload| API
    Client -->|HTTP GET /files| API
    
    API -->|Inicia Processamento| UploadUC
    API -->|Gerencia Jobs Assíncronos| JobStore
    API -->|Consulta Metadados| DbContext
    
    JobStore -.->|Executa em Background| UploadUC
    
    UploadUC -->|Comprime Áudio| CompressService
    UploadUC -->|Extrai Resumo| SummaryUC
    UploadUC -->|Salva Arquivo| FileService
    UploadUC -->|Salva Metadados| SaveUC
    
    SummaryUC -->|Requisita Resumo| AiClient
    
    SaveUC -->|Persiste| DbContext
    
    %% Integrações Externas
    DbContext -->|SQL| DB
    FileService -->|S3 API| Storage
    AiClient -->|HTTPS| AI_API
```
