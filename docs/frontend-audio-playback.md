# Reprodução de áudio no front-end (React)

O arquivo de áudio fica armazenado no MinIO e é acessível diretamente pelo browser via `publicUrl` retornado pela API. O servidor não participa da reprodução — o browser faz streaming direto do MinIO.

## Pré-requisito: CORS no MinIO

O MinIO precisa permitir requisições do origin do seu front-end. No painel do MinIO (porta 9001), vá em **Configuration → CORS** e adicione uma política para o bucket, ou configure via `mc`:

```bash
mc anonymous set-json - myminio/audio-processor << 'EOF'
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Effect": "Allow",
      "Principal": { "AWS": ["*"] },
      "Action": ["s3:GetObject"],
      "Resource": ["arn:aws:s3:::audio-processor/*"]
    }
  ]
}
EOF
```

Sem isso o browser bloqueará a requisição com erro de CORS.

---

## Endpoints relevantes

| Método | Rota | Descrição |
|---|---|---|
| `GET` | `/audio/files` | Lista todos os arquivos (original + filtrado) |
| `GET` | `/audio/files/{id}` | Busca um arquivo por ID |
| `POST` | `/audio/files/{id}/filter` | Aplica filtro e retorna novo arquivo |

---

## Tipos TypeScript

```ts
export type AudioFile = {
  id: number
  fileStoreUuid: string
  url: string
  publicUrl: string
  extension: string
  originalFileName: string
  summary: string
  createdAt: string
}
```

---

## Componente de player simples

```tsx
import { useRef, useState } from 'react'

type AudioPlayerProps = {
  file: AudioFile
}

export function AudioPlayer({ file }: AudioPlayerProps) {
  return (
    <div>
      <p>{file.originalFileName}</p>
      <audio controls src={file.publicUrl} preload="metadata" />
    </div>
  )
}
```

O atributo `preload="metadata"` faz o browser buscar apenas a duração e dimensões sem baixar o arquivo inteiro.

---

## Buscar e aplicar filtro

```ts
const API_BASE = 'http://localhost:5000'

export async function getAudioFile(id: number): Promise<AudioFile> {
  const res = await fetch(`${API_BASE}/audio/files/${id}`)
  if (!res.ok) throw new Error('Audio not found')
  return res.json()
}

export async function applyFilter(id: number): Promise<AudioFile> {
  const res = await fetch(`${API_BASE}/audio/files/${id}/filter`, {
    method: 'POST',
  })
  if (!res.ok) throw new Error('Failed to apply filter')
  return res.json()
}
```

---

## Exemplo completo: original + filtrado lado a lado

```tsx
import { useState } from 'react'
import { getAudioFile, applyFilter } from './api'

type Props = {
  file: AudioFile
}

export function AudioFileCard({ file }: Props) {
  const [filtered, setFiltered] = useState<AudioFile | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function handleFilter() {
    setLoading(true)
    setError(null)
    try {
      const result = await applyFilter(file.id)
      setFiltered(result)
    } catch (e) {
      setError('Falha ao aplicar filtro.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div>
      <h3>{file.originalFileName}</h3>
      <p>{file.summary}</p>

      <section>
        <strong>Original</strong>
        <audio controls src={file.publicUrl} preload="metadata" />
      </section>

      {filtered ? (
        <section>
          <strong>Filtrado</strong>
          <audio controls src={filtered.publicUrl} preload="metadata" />
        </section>
      ) : (
        <button onClick={handleFilter} disabled={loading}>
          {loading ? 'Processando...' : 'Aplicar filtro'}
        </button>
      )}

      {error && <p style={{ color: 'red' }}>{error}</p>}
    </div>
  )
}
```

---

## Observações

- O arquivo filtrado tem `originalFileName` prefixado com `filtered_` (ex: `filtered_gravacao.wav`) — útil para distinguir na UI.
- `summary` é o mesmo do arquivo original, preservado no filtrado.
- `createdAt` está em **UTC** nos dois.
- O filtro cria um **novo registro** no banco — o original não é modificado.
