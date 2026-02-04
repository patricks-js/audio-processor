# Front-end: SSE de upload/processing

Este documento descreve como consumir o endpoint de **Server-Sent Events (SSE)** para receber progresso do processamento de audio (compressao + sumarizacao + persistencia).

## Endpoints

### 1) Criar job async
`POST /audio/upload/async`

- `Content-Type: multipart/form-data`
- Campo: `file`

Resposta `202 Accepted`:
```json
{
  "jobId": "<guid>"
}
```

### 2) Consumir SSE
`GET /audio/upload/{jobId}/events`

- `Content-Type`: `text/event-stream`
- Cada evento possui:
  - `event`: nome do stage (ex: `compressing_started`)
  - `data`: JSON com `stage`, `message`, `timestamp` e `data`

Exemplo de payload:
```json
{
  "stage": "compressing_started",
  "message": "Starting compression.",
  "data": null,
  "timestamp": "2026-02-03T22:11:12.345Z"
}
```

## Stages esperados
- `queued`
- `processing_started`
- `compressing_started`
- `compressing_completed`
- `summarizing_started`
- `summarizing_completed`
- `uploading_started`
- `uploading_completed`
- `saving_started`
- `saving_completed`
- `completed`
- `failed`

O evento `completed` inclui dados finais:
```json
{
  "stage": "completed",
  "message": "Processing completed.",
  "data": {
    "key": "audio/<uuid>.m4a",
    "url": "http://<endpoint>/<bucket>/audio/<uuid>.m4a",
    "summary": "..."
  },
  "timestamp": "..."
}
```

## Exemplo no React
```tsx
async function startUpload(file: File) {
  const form = new FormData()
  form.append("file", file)

  const res = await fetch(`${API_BASE}/audio/upload/async`, {
    method: "POST",
    body: form,
  })

  if (!res.ok) {
    const text = await res.text()
    throw new Error(text || "Upload failed")
  }

  const { jobId } = await res.json()
  return jobId as string
}

function useAudioProcessing(jobId: string | null) {
  const [events, setEvents] = useState<any[]>([])
  const [status, setStatus] = useState<string | null>(null)

  useEffect(() => {
    if (!jobId) return

    const es = new EventSource(`${API_BASE}/audio/upload/${jobId}/events`)

    es.onmessage = () => {
      // eventos padrao podem vir sem `event`, se houver fallback
    }

    const handle = (e: MessageEvent) => {
      const payload = JSON.parse(e.data)
      setEvents((prev) => [...prev, payload])
      setStatus(payload.stage)
    }

    es.addEventListener("queued", handle)
    es.addEventListener("processing_started", handle)
    es.addEventListener("compressing_started", handle)
    es.addEventListener("compressing_completed", handle)
    es.addEventListener("summarizing_started", handle)
    es.addEventListener("summarizing_completed", handle)
    es.addEventListener("uploading_started", handle)
    es.addEventListener("uploading_completed", handle)
    es.addEventListener("saving_started", handle)
    es.addEventListener("saving_completed", handle)
    es.addEventListener("completed", handle)
    es.addEventListener("failed", handle)

    return () => {
      es.close()
    }
  }, [jobId])

  return { events, status }
}
```

## Observacoes
- SSE so acompanha **processamento**. Para progresso real de upload, usar `XMLHttpRequest`/`axios` com `onUploadProgress`.
- Se o SSE conectar depois do job finalizar, o backend envia o historico e encerra a conexao.
