# IdentityService

## Objetivo

Serviço de identidade e autenticação multi-tenant: autentica usuários, emite access tokens RS256, mantém/rotaciona refresh tokens, administra tenants e publica notificações assíncronas por outbox.

## Arquitetura

- `Identity.API`: endpoints HTTP, autenticação/autorização, health checks, Data Protection, outbox dispatcher e migração/seed no startup.
- `Identity.Application`: casos de uso, validações e contratos.
- `Identity.Domain`: entidades, regras e interfaces.
- `Identity.Infrastructure`: SQL Server/EF Core, repositórios, migrations, JWT e publicação RabbitMQ.
- `Identity.*.Tests`: testes de domínio, aplicação e integração.
- `IdentityService.slnx`: solution .NET.

## Dependências

- .NET SDK/runtime 11; `global.json` também define o runner Microsoft Testing Platform.
- SQL Server (`Identity_Db`) e RabbitMQ (exchange/fila configuradas; e-mail usa `email.send`).
- Serviço SMTP para entrega de e-mail e MessagingService para consulta interna de configuração SMTP.
- Docker para composição local/deploy. A API consome secrets de SQL, RabbitMQ, JWT, administrador e SMTP.

## Configuração

As opções são lidas de configuração ASP.NET Core e variáveis de ambiente, com Docker Secret files (`Nome__File`) nos manifests. Chaves importantes incluem `SqlServer:Host/Database/UserName/Password`, `RabbitMq:*`, `Jwt:*`, `Messaging:ApiKey`, `OwnerCompany:*`, `AdminSettings:*` e `ForwardedHeaders:KnownNetworks`. Para desenvolvimento, use User Secrets ou variáveis de ambiente; não versione credenciais.

O script de provisionamento de segredos/chaves e as regras de distribuição de `jwt_private_key`/`jwt_public_key` estão em `docs/arquitetura-gateway/05-deploy-docker.md`. A chave privada só deve chegar ao IdentityService. O Gateway e outros validadores recebem somente a pública.

## Execução local

Disponibilize SQL Server, RabbitMQ e MessagingService com as credenciais de desenvolvimento configuradas localmente; a API aplica migrations e seed no startup:

```powershell
dotnet run --project IdentityService\Identity.API\Identity.API.csproj
```

A API documenta endpoints em `/swagger` no ambiente apropriado. Migrações e inicialização de banco precisam de acesso SQL válido; falhas são reportadas no log e impedem a inicialização após as tentativas configuradas.

## Docker

O Dockerfile está em `Identity.API/Dockerfile` e espera build context `IdentityService`:

```powershell
docker build -f IdentityService\Identity.API\Dockerfile -t identity-api:local IdentityService
```

`docker-compose.yml` descreve o serviço API e suas dependências externas: secrets e redes devem existir antes do start. Valide primeiro:

```powershell
docker compose -f IdentityService\docker-compose.yml config
```

O manifest monta persistência local para o key ring Data Protection. Mantenha esse armazenamento durável, restrito e com backup; perda/incompatibilidade de chaves impede decifrar senhas SMTP e mensagens outbox existentes.

## Docker Swarm

O Compose de Identity usa `deploy`, secrets externos e redes `infra_net`/`gateway_identity_net`, podendo servir de base para `docker stack deploy` após publicar a imagem e provisionar os recursos. Ele publica HTTP `5004:8081`; não exponha diretamente na Internet. Coloque proxy TLS confiável à frente, restrinja acesso por firewall e configure `ForwardedHeaders:KnownNetworks` somente com o CIDR exclusivo do Gateway. Não há `docker-stack.yml` dedicado nem política completa de rollout/capacidade para Identity neste repositório; antes de produção, criar e validar essa stack de forma explícita.

## Health Checks

- `/health/live`: processo HTTP, sem dependências.
- `/health/ready`: SQL Server e RabbitMQ (timeout de 3 s por dependência).
- `/health`: agregado para diagnóstico/compatibilidade.

Docker liveness deve usar `/health/live`; readiness do orquestrador deve usar `/health/ready`. Liveness não deve reiniciar em falha de dependência. O startup aplica migrations/seed; múltiplas réplicas tentando migrar ao mesmo tempo não são estratégia segura de rollout.

## Segurança

- Senhas de usuário são hash BCrypt; refresh token é armazenado como hash; senha SMTP e payload do outbox são protegidos via ASP.NET Core Data Protection.
- Data Protection depende de key ring persistente e protegido. Para múltiplas réplicas, compartilhar o key ring com controles de acesso/backup, mantendo `ApplicationName` consistente.
- Revisão SQL: os connection builders atuais definem `Encrypt=false` e `TrustServerCertificate=true` tanto aqui quanto no MessagingService. Isso não oferece confidencialidade/verificação TLS adequadas para produção; configurar TLS SQL válido, habilitar criptografia e validar certificado (`TrustServerCertificate=false`) antes de produção.
- Os manifests usam credenciais `sql_sa_*`; substituir por login SQL exclusivo da aplicação, permissões mínimas e acesso restrito ao banco.
- Nunca logar senhas, tokens JWT/refresh, API keys, connection strings, conteúdo SMTP ou payload outbox.
- Não publicar SQL/RabbitMQ ou a porta HTTP da API diretamente. Rate limit local de login é 10 requisições/minuto/IP; não é limite distribuído.

## SQL Server, migrations e índices

Migrations EF Core versionadas estão em `Identity.Infrastructure/Migrations`. O modelo possui índices únicos de `AuthUsers.UserName` e `RefreshTokens.TokenHash`, índices de tenant, primeiro acesso, família/usuário de refresh e busca de outbox; FKs e tamanhos de coluna são mapeados nas configurações.

A rotação de refresh usa atualização condicional (`ExecuteUpdate`) dentro de transação, evitando duas rotações concorrentes do mesmo token. Outbox reclama uma mensagem com `UPDLOCK, READPAST, ROWLOCK` e lease. Isso é coordenação SQL específica do provider e deve ser retestado em SQL Server real, sob carga. A entrega é efetivamente ao menos uma vez: pode haver duplicata se o publish ocorrer e o processo falhar antes do commit de `ProcessedAtUtc`; consumidores devem ser idempotentes.

Recomendações da auditoria: aplicar migrations com uma etapa única de deploy (não por todas as réplicas), avaliar `rowversion`/tokens de concorrência em entidades mutáveis que possam sofrer escrita concorrente e revisar planos/Query Store e seletividade dos índices com dados de produção. `OutboxMessages` não possui política de expurgo documentada; definir retenção/arquivo e monitorar backlog. Avaliar limites de coluna em campos livres (por exemplo `Bairro` está `nvarchar(max)`) conforme regras do domínio.

## Observabilidade

Logs estruturados registram eventos de migrations, health, autenticação e outbox; health checks separam processo de dependências. Correlation/trace devem ser propagados nas chamadas HTTP. Métricas do outbox (idade do mais antigo, tentativas, backlog/dead letters), SQL latency e falhas Rabbit/SMTP devem ser acompanhadas. Sanitizar logs e não incluir dados pessoais, payloads, segredos ou exceções SMTP completas em produção.

## Testes

```powershell
dotnet test IdentityService\IdentityService.slnx
```

A solution inclui testes de domínio, aplicação e integração; os testes de integração substituem dependências de infraestrutura e não provam comportamento de locking/migrations SQL Server. Adicionar testes de integração com SQL Server real para migrations, índices, retry e concorrência/outbox antes de tratar essas garantias como validadas em produção.

## Fluxos principais

1. Login: usuário/tenant → comparação BCrypt → validação do estado atual → emissão JWT RS256 e refresh token cujo hash é persistido.
2. Rotação: atualização condicional do token antigo e inserção do substituto em transação.
3. Evento de e-mail: transação de negócio grava payload protegido no outbox → dispatcher adquire lease SQL → publica RabbitMQ → MessagingService busca configurações SMTP via API interna e processa e-mail.
4. Health de dependências: readiness do Identity depende de SQL Server e RabbitMQ; Gateway pode consultar essa readiness para rotear tráfego.

## Troubleshooting

- **Falha de startup/migration:** verifique SQL DNS/porta, database, credenciais/permissões e migrações pendentes; não habilite execução concorrente de migrations por réplicas.
- **Falha ao decifrar SMTP/outbox:** confirme key ring persistido, `ApplicationName` e acesso ao diretório; não regenere chaves sem plano de recuperação.
- **Readiness 503:** confira SQL e RabbitMQ separadamente; liveness pode continuar 200.
- **401 ou validação de JWT falha:** confira chave pública/privada, issuer, audience, relógio e versão/estado do usuário.
- **Forwarded headers rejeitados/configuração de produção falha:** informar CIDR válido e exclusivo do Gateway; não confiar na rede compartilhada inteira.
- **Evento repetido:** validar idempotência por `MessageId` no consumidor e revisar lease, confirmação RabbitMQ e commit da outbox.
