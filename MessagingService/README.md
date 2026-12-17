# MessagingService

## Objetivo

Worker assíncrono que consome mensagens de e-mail do RabbitMQ, obtém configuração SMTP do IdentityService, envia a mensagem e registra resultado/idempotência em SQL Server.

## Arquitetura

- `MessagingService.Worker`: host, consumer RabbitMQ, configuração de Docker Secrets e inicialização de banco.
- `MessagingService.Application`: validação/caso de uso de envio de e-mail.
- `MessagingService.Domain`: modelo e contratos de notificação.
- `MessagingService.Infrastructure`: RabbitMQ, SQL Server/EF Core, repositórios e cliente interno Identity.
- `MessagingService.slnx`: solution .NET.

O serviço é Worker sem API HTTP própria. Mantém fronteiras por responsabilidades atuais e não compartilha banco/tabelas com Identity; cada serviço possui seu próprio database e migrations.

## Dependências

- .NET SDK/runtime 11.
- RabbitMQ e fila durable `email.send`, dead-letter exchange `email.exchange` e fila `email.send_erro`.
- SQL Server (`Messaging_Db`).
- IdentityService disponível para `/health` no startup e endpoint interno de obtenção de configurações SMTP, protegido por API key.
- SMTP e Docker Secrets para credenciais.

## Configuração

Variáveis suportadas incluem `SqlServer:Host/Database/UserName/Password`, `RabbitMq:Host/Port/UserName/Password/QueueName/DeadLetterExchange/DeadLetterQueue/PrefetchCount`, `IdentityService:BaseUrl` e `IdentityService:ApiKey`. Compose lê secrets de arquivos usando `__File`; em execução local, use User Secrets ou variáveis de ambiente. Não grave credenciais em `appsettings.json`.

## Execução local

Inicie primeiro SQL Server, RabbitMQ e IdentityService e forneça configuração segura para as chaves requeridas:

```powershell
dotnet run --project MessagingService\MessagingService.Worker\MessagingService.Worker.csproj
```

O worker aguarda o endpoint `/health` do Identity e aplica as migrations de Messaging antes de iniciar o consumer. A topologia RabbitMQ é declarada pelo consumer. Encerramento usa cancelamento do host.

## Docker

O Dockerfile multi-stage está em `MessagingService.Worker/Dockerfile` e espera o diretório `MessagingService` como contexto:

```powershell
docker build -f MessagingService\MessagingService.Worker\Dockerfile -t messaging-worker:local MessagingService
docker compose -f MessagingService\docker-compose.yml config
```

O Compose declara secrets/redes externos e imagem `worker:latest`; construa/tagueie a imagem conforme o ambiente e valide os recursos externos antes de subir. A configuração atual usa `PrefetchCount: 1` para limitar mensagens não confirmadas por consumer.

## Docker Swarm

O repositório não contém `docker-stack.yml` dedicado; `docker-compose.yml` tem `deploy` e pode ser base de `docker stack deploy` depois de publicar imagem em registry e criar secrets externos/rede `infra_net`. Em Swarm, não dependa de `build:` local: `image` deve apontar para tag imutável acessível a todos os nós. Planeje restart/update/rollback e limites de recursos explicitamente e não escale sem testar idempotência e capacidade de SQL/Rabbit/SMTP.

## Health Checks

O Worker não expõe endpoint HTTP de liveness/readiness nem healthcheck de container no Dockerfile/Compose. O startup falha após tentativas limitadas se Identity não ficar saudável ou migrations não forem aplicadas; isso não substitui health contínuo do processo e da conexão RabbitMQ. Recomendação: implementar health/readiness de Worker (conexão Rabbit, estado do consumer e capacidade de DB) ou um healthcheck local apropriado antes de usá-lo como gate de Swarm/Kubernetes. Não use somente estado do processo como garantia de consumo.

## Segurança

- Use TLS e certificado validado para SQL em produção. Os connection builders atuais definem `Encrypt=false` e `TrustServerCertificate=true`, inadequado como configuração de produção; configurar criptografia SQL e validação (`TrustServerCertificate=false`) com certificado confiável.
- Os manifests usam credenciais SQL compartilhadas do conjunto de infraestrutura; prefira login exclusivo com privilégio mínimo para `Messaging_Db`.
- Armazene passwords/API key/SMTP somente em secret manager; restringir a API interna de consulta SMTP por rede e API key.
- Payloads e logs podem conter endereço, assunto e conteúdo de e-mail. Evite registrar mensagens e respostas SMTP com informação sensível; proteja retenção/acesso de logs e banco.
- Mensagens são ack após tratamento; falha não recuperável recebe NACK sem requeue e vai à dead-letter queue. O consumo pode repetir em falhas/transporte; handlers precisam ser idempotentes.

## SQL Server, migrations e índices

EF Core mantém migration em `MessagingService.Infrastructure/Migrations`. `NotificationLogs.MessageId` possui índice único, garantindo um registro por mensagem; índice é uma última linha de proteção contra concorrência/duplicatas. `CreatedAtUtc`/`CompletedAtUtc` usam `datetime2`, e o id tem `NEWSEQUENTIALID()`.

O Worker aplica migrations automaticamente no startup. Em produção, executar migração numa etapa única antes de iniciar/escalar tasks; não assumir que várias réplicas que inicializam ao mesmo tempo são um mecanismo seguro de deploy. O tratamento explícito de conflito por índice único deve ser verificado sob reentrega concorrente.

Recomendações: validar planos e tamanho da tabela, definir retenção/expurgo de logs de notificação, e testar duplicatas/reentrega, perda de conexão e consistência real com SQL Server/RabbitMQ (InMemory não valida locks, índices e migrations do provider). O controle do payload de entrada limita tamanho a 128 KiB; manter contratos/versionamento explícitos.

## Observabilidade

Logs registram início do consumer, delivery tag, MessageId e tentativas; métricas recomendadas incluem mensagens prontas/unacked/dead-letter, falhas de envio, idade do backlog, duração de processamento e latência SQL. Correlacionar por MessageId sem logar conteúdo do e-mail, credenciais, API key ou connection string. A instrumentação/health de RabbitMQ deve distinguir falha transitória de bloqueio permanente.

Adidiconar:
```Plain Text
OpenTelemetry
Health Checks próprios
Metrics
```

## Testes

Ainda não há projeto de testes na solution MessagingService. Para compilar:

```powershell
dotnet build MessagingService\MessagingService.slnx
```

Recomendação prioritária: adicionar testes unitários de validação/handler e testes de integração com RabbitMQ e SQL Server reais ou containers, cobrindo ack/nack, dead-letter, idempotência, payload inválido/limite de tamanho, falhas SMTP e migrations. Um teste isolado sem broker/banco não comprova semântica de reentrega.

### Próximo backlog obrigatório

Criar:
```Plain Text
MessagingService.Tests
```
O projeto MessagingService.Tests já foi criado na solution, mas não contém código de teste.
O projeto deve referenciar `MessagingService.Worker`, `MessagingService.Application`, `MessagingService.Domain` e `MessagingService.Infrastructure` e usar mocks de SMTP/Identity e RabbitMQ/SQL Server reais ou containers.

O Projeto de testes deve incluir unitários e integração, com mocks de SMTP/Identity e RabbitMQ/SQL Server reais ou containers.

e cobrir:
```Plain Text
Outbox
DLQ
Rabbit
Idempotência
Retry
SMTP
```

## Fluxos principais

1. Consumer declara exchange/fila e dead-letter, aplica QoS/prefetch e recebe sem auto-ack.
2. JSON validado → `SendEmailHandler` → consulta segura de dados SMTP no Identity → entrega SMTP → grava status em `NotificationLogs`.
3. Sucesso confirma (ack); falha não recuperável rejeita sem requeue (dead-letter). Reentrega e duplicidade são tratadas com `MessageId` e índice único.

## Troubleshooting

- **Worker não inicia:** conferir URL `/health` do Identity, conectividade SQL, secrets e logs da sequência de retry.
- **Sem mensagens:** conferir exchange/queue/routing key, credenciais e permissões RabbitMQ, bindings e backlog.
- **Mensagens em dead-letter:** verificar payload válido/≤128 KiB, acesso ao Identity, API key, SMTP e código do erro sem expor conteúdo sensível.
- **Duplicatas/conflito de índice:** verificar MessageId do envelope/payload, redelivery e concorrência; manter idempotência no handler.
- **Migrations falham:** conferir database, login, permissões, migration history e executar atualização uma vez, antes das tasks.
