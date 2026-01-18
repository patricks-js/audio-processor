# Week 2 - Analise de compressao e threading

## O que medir
- Tempo de compressao em ms por arquivo (logado em AudioCompressService).
- p50/p95 do tempo e impacto no tempo total da requisicao.
- Volume/concorrencia: quantas compressoes simultaneas acontecem.

## Quando NAO faz sentido adicionar threading
- Tempo de compressao baixo e estavel (ex: p95 < 300 ms para arquivos pequenos).
- A compressao nao domina o tempo total da requisicao.
- Baixa concorrencia e pouca fila de requisicoes.

## Quando passa a fazer sentido
- Tempo de compressao alto ou variavel (ex: p95 > 1s para arquivos pequenos ou > 2s para arquivos comuns).
- A compressao representa a maior parte do tempo da requisicao.
- Aumentar concorrencia gera filas e timeouts.

## Direcao sugerida
- Mover compressao para processamento em background com fila.
- Limitar concorrencia (thread pool/worker) para evitar sobrecarga.
- Registrar tempo na fila vs. tempo de execucao para validar o ganho.
