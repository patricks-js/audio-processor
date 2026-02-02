# Endpoint para listagem de áudios (front-end)

Este documento descreve o endpoint criado para listar os áudios carregados, com link de download do arquivo comprimido.

## Endpoint
`GET /audio/files?limit=20&offset=0`

### Resposta 200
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
      "createdAt": "2026-01-26T12:34:56.789Z"
    }
  ]
}
```

## Observações para o front-end
- **Download link**: usar `publicUrl` como link direto do arquivo comprimido.
- Ordenação: o backend retorna por **data de criação desc** (mais recente primeiro).
- Campo `createdAt` está em **UTC**.
- Paginação via `limit` (1–100) e `offset` (>= 0). O backend retorna `total`, `limit` e `offset`.

## Uso sugerido no front-end
```ts
export type AudioFileItem = {
  id: number
  fileStoreUuid: string
  url: string
  publicUrl: string
  extension: string
  originalFileName: string
  createdAt: string
}

export type AudioFilesResponse = {
  total: number
  limit: number
  offset: number
  files: AudioFileItem[]
}

export async function listAudioFiles(limit = 20, offset = 0): Promise<AudioFilesResponse> {
  const params = new URLSearchParams({
    limit: String(limit),
    offset: String(offset),
  })
  const res = await fetch(`${API_BASE}/audio/files?${params}`)
  if (!res.ok) throw new Error("Failed to load files")
  return res.json()
}
```

## UI sugerida
- Lista com:
  - **Nome** (usar `originalFileName`)
  - **Data** formatada
  - **Botão Download** apontando para `publicUrl`
- Mostrar estado vazio quando `files.length === 0`.
