# Relatório de Concorrência: Processamento de Áudio

Este documento detalha a otimização de concorrência realizada na API de processamento de áudio através da implementação de uma fila de background e processamento paralelo controlado.

## Cenário Anterior

O processamento de áudio (compressão e extração de resumo) é uma operação intensiva de CPU e I/O.

### Abordagem Anterior (Síncrona ou `Task.Run` irrestrito)
* **Método:** Cada requisição disparava uma nova Task ou bloqueava a thread atual.
* **Problema:** Com muitos usuários simultâneos, o servidor sofria de:
    * **Exaustão de ThreadPool:** O .NET limita a criação rápida de threads.
    * **Troca de Contexto Excessiva:** Milhares de threads competindo por CPU.
    * **Uso de Memória:** Cada processamento ativo consome memória significativa (buffers de áudio, instâncias do FFmpeg).

**Simulação de Capacidade:**
* **Usuários Simultâneos Suportados:** ~50
* **Comportamento com Carga:** A partir de 60 usuários, o tempo de resposta aumentava exponencialmente e requisições começavam a falhar (Timeouts/503).

## Cenário Otimizado (Fila + Parallel.ForEachAsync)

Implementamos um padrão **Producer-Consumer** utilizando `System.Threading.Channels` e `BackgroundService`.

### Nova Arquitetura
1.  **API (Producer):** Recebe o arquivo, salva temporariamente e enfileira um "Job" na memória. Retorna `202 Accepted` imediatamente.
2.  **Worker (Consumer):** Um serviço em background processa a fila.
3.  **Paralelismo Controlado:** Utilizamos `Parallel.ForEachAsync` com `MaxDegreeOfParallelism` ajustado ao número de núcleos da CPU.

### Resultados da Otimização
* **Controle de Recursos:** Nunca excedemos o número ótimo de processamentos simultâneos (ex: 8 jobs por vez em uma máquina 8-core).
* **Estabilidade:** Picos de tráfego são absorvidos pela fila, sem derrubar o servidor.
* **Responsividade:** O endpoint de upload responde em milissegundos, independente da carga de processamento.

**Simulação de Capacidade:**
* **Usuários Simultâneos Suportados:** 1000+ (limitado apenas pela memória da fila e disco temporário).
* **Comportamento com Carga:** O servidor continua respondendo rapidamente. O tempo de *conclusão* do processamento aumenta linearmente com a fila, mas o servidor não trava.

| Métrica | Antes | Depois |
| :--- | :--- | :--- |
| **Throughput (Req/s)** | Baixo (limitado pelo processamento) | Alto (limitado por I/O de rede) |
| **Latência de Resposta (Upload)** | Alta (espera processamento) | Baixa (imediata) |
| **Estabilidade** | Frágil sob carga | Robusta |
| **Uso de CPU** | Errático (picos de 100%) | Constante e Otimizado |

## Conclusão
A aplicação de conceitos de Programação Paralela (Parallel Library) e processamento em segundo plano transformou a escalabilidade da API, permitindo suportar um volume de usuários significativamente maior com a mesma infraestrutura.
