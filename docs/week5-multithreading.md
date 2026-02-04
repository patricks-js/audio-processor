# Week 5 - Multithreading na compressao e sumarizacao

Este documento descreve a implementacao de multithreading aplicada ao fluxo de upload, com foco em reduzir o tempo total da requisicao ao paralelizar a compressao e a sumarizacao.

## Objetivo
- Executar **compressao** e **sumarizacao** em paralelo.
- Sincronizar o retorno para garantir consistencia dos dados enviados ao cliente.

## Onde foi aplicado
Arquivo: `UseCases/UploadAudioFile.cs`

### Antes
- A compressao era executada primeiro.
- A sumarizacao era executada em paralelo apenas com o **upload** do arquivo ja comprimido.

### Depois
- **Compressao e sumarizacao** iniciam juntas (em paralelo).
- O upload do arquivo comprimido so inicia **apos a compressao** concluir.
- O retorno para o cliente aguarda **sumarizacao + upload** finalizarem.

## Fluxo atual (alto nivel)
1) Recebe o arquivo e salva o original em disco temporario.  
2) Inicia em paralelo:
   - **Sumarizacao** usando o arquivo original (`inputPath`).
   - **Compressao** usando o arquivo original (`inputPath`).
3) Aguarda a compressao terminar para obter o arquivo `.m4a`.  
4) Faz upload do arquivo comprimido.  
5) Aguarda **sumarizacao + upload** com `Task.WhenAll`.  
6) Retorna `url`, `key` e `summary`.  
7) Remove arquivos temporarios no `finally`.

## Sincronizacao
- A sincronizacao principal ocorre via `Task.WhenAll(summaryTask, uploadTask)`.
- O upload depende do termino da compressao (por isso `await compressTask` antes de iniciar o upload).
- **Nao foi necessario lock explicito**, pois:
  - Compressao e sumarizacao apenas **leem** o arquivo original.
  - Cada requisicao usa caminhos temporarios unicos.

## Por que funciona
- Compressao e sumarizacao sao tarefas I/O bound e independentes.  
- Executa-las em paralelo reduz o tempo total para aproximadamente `max(compressao, sumarizacao)`.
- Mantem o upload no fluxo correto, ja que depende do arquivo comprimido.

## Impacto esperado
- Menor latencia por requisicao.
- Melhor throughput sob concorrencia, principalmente com arquivos maiores.

## Observacoes
- A sumarizacao agora usa o **arquivo original** (`.wav/.mp3`).
- O arquivo retornado para download continua sendo o **comprimido** (`.m4a`).

## Testes
Os testes foram executados com sucesso apos a mudanca (6 testes passaram).  
Ainda existem warnings de conflito de versoes do `Microsoft.EntityFrameworkCore.Relational`, mas nao afetam a execucao dos testes.
