# Benchmarks — AudioProcessor

Este documento descreve como executar os benchmarks de performance do projeto utilizando o [BenchmarkDotNet](https://benchmarkdotnet.org/).

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- `ffmpeg` instalado e disponível no `PATH` (necessário para `AudioCompressServiceBenchmark`)

```bash
# Verificar versão do .NET
dotnet --version

# Verificar se o ffmpeg está disponível
ffmpeg -version
```

## Estrutura do projeto de benchmarks

```
benchmarks/
├── BENCHMARKS.md                          # Este arquivo
└── AudioProcessor.Benchmarks/
    ├── AudioProcessor.Benchmarks.csproj
    ├── Program.cs
    ├── AudioCompressServiceBenchmark.cs   # Compressão FFmpeg (WAV → M4A)
    ├── SummaryTrimmerBenchmark.cs         # Truncamento de string
    ├── ValidateAudioFileBenchmark.cs      # Validação de arquivos de áudio
    └── BackgroundJobQueueBenchmark.cs     # Fila de jobs com Channel<T>
```

## Como executar

> **Importante:** O BenchmarkDotNet exige que o projeto seja compilado em modo **Release**. Executar em modo Debug produz resultados imprecisos e exibe um aviso.

### Executar todos os benchmarks

```bash
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release
```

### Selecionar benchmarks interativamente

Ao executar sem argumentos adicionais, o BenchmarkDotNet exibe um menu para escolher qual benchmark rodar:

```
Available Benchmarks:
  #0 AudioCompressServiceBenchmark
  #1 BackgroundJobQueueBenchmark
  #2 SummaryTrimmerBenchmark
  #3 ValidateAudioFileBenchmark

You should select the target benchmark(s). Please, print a number of a benchmark:
```

Digite o número correspondente ou `*` para rodar todos.

### Executar uma classe específica via linha de comando

```bash
# Somente o benchmark de compressão
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --filter "*AudioCompress*"

# Somente o benchmark de validação
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --filter "*ValidateAudioFile*"

# Somente o benchmark de SummaryTrimmer
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --filter "*SummaryTrimmer*"

# Somente o benchmark de fila de jobs
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --filter "*BackgroundJobQueue*"
```

### Executar um método específico

```bash
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --filter "*CompressFile*"
```

## Benchmarks disponíveis

### `AudioCompressServiceBenchmark`

Mede o tempo e alocação de memória da compressão de áudio via FFmpeg (`WAV → M4A/AAC`).

| Parâmetro | Valores testados |
|-----------|-----------------|
| `DurationSeconds` | `1`, `5`, `10` |

**O que é medido:** tempo de execução do processo `ffmpeg` para comprimir arquivos WAV de diferentes durações.

**Setup:** gera arquivos WAV silenciosos de 1, 5 e 10 segundos em `/tmp` antes dos testes. Os arquivos de saída `.m4a` são deletados entre iterações para que cada execução parta do zero.

---

### `SummaryTrimmerBenchmark`

Mede o custo da lógica de truncamento de strings (`SummaryTrimmer.TrimToMax`).

| Método | Cenário |
|--------|---------|
| `TrimShortSummary` | Texto curto (abaixo do limite) |
| `TrimLongSummary` | Texto longo (acima do limite, requer truncamento) |
| `TrimNullSummary` | Entrada `null` |

---

### `ValidateAudioFileBenchmark`

Mede o custo de validação de arquivos (`ValidateAudioFile.IsAudioFileValid` e `GetFileExtension`).

| Método | Cenário |
|--------|---------|
| `ValidValidMp3` | Arquivo MP3 válido (512 KB) |
| `ValidValidWav` | Arquivo WAV válido (1 MB) |
| `ValidOversizedFile` | Arquivo acima de 10 MB (lança exceção) |
| `ValidInvalidExtension` | Extensão não suportada `.ogg` (lança exceção) |
| `GetExtension` | Apenas extração de extensão |

---

### `BackgroundJobQueueBenchmark`

Mede o throughput da fila de jobs baseada em `System.Threading.Channels`.

| Parâmetro | Valores testados |
|-----------|-----------------|
| `JobCount` | `10`, `100` |

| Método | Cenário |
|--------|---------|
| `EnqueueJobs` | Apenas enfileirar N jobs |
| `EnqueueAndDequeueJobs` | Enfileirar e depois consumir N jobs |

---

## Resultados e relatórios

O BenchmarkDotNet salva os resultados automaticamente na pasta `BenchmarkDotNet.Artifacts/` na raiz de onde o comando foi executado:

```
BenchmarkDotNet.Artifacts/
└── results/
    ├── AudioProcessor.Benchmarks.AudioCompressServiceBenchmark-report.csv
    ├── AudioProcessor.Benchmarks.AudioCompressServiceBenchmark-report.html
    ├── AudioProcessor.Benchmarks.AudioCompressServiceBenchmark-report-github.md
    └── ...
```

O arquivo `.html` oferece uma visão formatada dos resultados com gráficos e tabelas.

## Opções avançadas

### Exportar apenas para Markdown (GitHub)

```bash
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --exporters github
```

### Rodar com menos iterações (mais rápido, menos preciso)

Útil para verificação rápida durante desenvolvimento:

```bash
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --filter "*" --iterationCount 3 --warmupCount 1
```

### Listar todos os benchmarks sem executar

```bash
dotnet run --project benchmarks/AudioProcessor.Benchmarks --configuration Release -- --list flat
```
