# GatewayYarp

## Objetivo

API Gateway HTTP com YARP para encaminhar chamadas ao IdentityService, validar tokens JWT RS256, aplicar políticas de autorização, propagar contexto de tenant e centralizar controles de borda. O Gateway não emite tokens nem acessa banco de dados.

## Arquitetura

- `GatewayYarp.API`: aplicação ASP.NET Core, rotas YARP, autenticação/autorização, segurança, health checks e telemetria.
- `GatewayYarp.Tests`: testes unitários, middleware e integração Gateway → Identity.
- `GatewayYarp.slnx`: solution .NET.

**Decisão sobre `GatewayYarp.Infrastructure` e `GatewayYarp.Shared`: removidos.** Ambos eram projetos class library sem código ou responsabilidade própria; só eram referenciados pelo API, testes, solution e Dockerfile. Não existiam consumidores, abstrações, persistência ou código compartilhado que justificasse as fronteiras. Essas referências adicionavam acoplamento de build sem isolamento arquitetural. O código do Gateway permanece no projeto API. Reintroduza projetos apenas quando houver uma responsabilidade concreta e dependências que justifiquem a separação.

## Dependências

- .NET SDK/runtime 11 e YARP 2.3.
- IdentityService acessível pela URL de destino configurada.
- Chave pública RSA correspondente à chave privada exclusiva do IdentityService.
- Opcional: endpoint OTLP/Collector para traces e métricas.
- Docker Compose/Swarm requerem as redes e Docker Secrets externos definidos nos manifests.

## Configuração

A configuração comum está em `GatewayYarp.API/appsettings.json`; perfis `Development`, `Docker`, `Staging`, `Production` e `Swarm` ajustam destinations e observabilidade. Valores específicos de implantação são fornecidos por variáveis de ambiente (ex.: `ReverseProxy__Clusters__identity__Destinations__identity-api__Address`, `Observability__OtlpEndpoint`, CORS e `Gateway__PublicBaseUrl`). Consulte os arquivos `appsettings.*.json` e os manifests para as chaves suportadas.

A chave pública é fornecida pelo Docker Secret `jwt_public_key` ou pelo caminho de chave configurado para a execução local. Nunca copie a chave privada do Identity para o Gateway, nem grave chaves, JWTs ou credenciais em appsettings versionados.

### Auditoria de rotas e destinos YARP

Todas as rotas abaixo usam o cluster `identity`, que contém o destino `identity-api`. Todas sobrescrevem os headers `X-Forwarded-*` com os valores calculados pelo Gateway.

| RouteId | Match | ClusterId | AuthorizationPolicy |
|---|---|---|---|
| `identity-auth-login` | `/Auth/login` | `identity` | `Anonymous` |
| `identity-auth-refresh` | `/Auth/refresh` | `identity` | `Anonymous` |
| `identity-auth-logout` | `/Auth/logout` | `identity` | `GatewayAuthenticated` |
| `identity-auth-password-change` | `/Auth/definir-senha-permanente` | `identity` | `GatewayPasswordChange` |
| `identity-auth-exact` | `/Auth` | `identity` | `GatewayTenancyAdmin` |
| `identity-auth-catch-all` | `/Auth/{**catch-all}` | `identity` | `GatewayTenancyAdmin` |
| `identity-tenancy-exact` | `/Tenancy` | `identity` | `GatewayTenancyAdmin` |
| `identity-tenancy-catch-all` | `/Tenancy/{**catch-all}` | `identity` | `GatewayTenancyAdmin` |

O pipeline aplicado às rotas é: exception handler; HSTS fora de Development; `GatewaySecurityMiddleware`; CORS; rate limiter; autenticação; autorização; `TenantContextMiddleware`; `GatewayObservabilityMiddleware`; e, por fim, `MapReverseProxy`. Endpoints de health são anônimos e desabilitam rate limit.

| Ambiente / origem de configuração | Destino Identity | Observação |
|---|---|---|
| Base e Development | `http://localhost:5004` | Correto para Gateway executado no host local. Variáveis de ambiente ainda podem sobrescrever. |
| Docker Compose | `http://api:8081` | DNS do serviço `api` do IdentityService na rede externa compartilhada `gateway_identity_net`; `IDENTITY_API_URL` sobrescreve o padrão. |
| Production | `http://identity_api:8081` | Requer DNS/rede com o alias de serviço esperado ou override de ambiente. |
| Swarm | `http://identity_api:8081` | `IDENTITY_API_URL` sobrescreve o padrão da stack. |
| Staging | Obrigatório via `ReverseProxy__Clusters__identity__Destinations__identity-api__Address` | Configuração vazia intencional: sem URL implantada, o Gateway falha no startup em vez de usar `localhost`. |
| Test | Stub loopback injetado nos fixtures | A execução de testes não depende do destino local da configuração base. |

`ReverseProxy:Clusters:identity:Destinations:identity-api:Address` é validado no startup como URL HTTP(S) absoluta sem credenciais. A validação não substitui readiness/rede: um hostname válido, porém não resolvível ou indisponível, resulta em 502 no proxy e 503 em `/health/ready`.

## Execução local

A partir da raiz do repositório, com o IdentityService disponível:

```powershell
dotnet run --project GatewayYarp\GatewayYarp.API\GatewayYarp.API.csproj
```

Para executar usando o perfil `Docker`, a URL do Identity precisa resolver a partir do host ou da rede Docker apropriada:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Docker'
dotnet run --project GatewayYarp\GatewayYarp.API\GatewayYarp.API.csproj
```

## Docker

O `GatewayYarp/Dockerfile` publica somente o projeto API, usa imagem multi-stage e usuário não-root. O Compose publica `5005:8080` e requer as redes externas `infra_net` e `gateway_identity_net`, além do secret público JWT:

```powershell
docker compose -f GatewayYarp\docker-compose.yml config
docker compose -f GatewayYarp\docker-compose.yml up --build
```

Crie/provisione previamente os recursos externos e valores locais seguindo `docs/arquitetura-gateway/05-deploy-docker.md`. O Compose local não substitui TLS de produção.

## Docker Swarm

`docker-stack.yml` exige imagem versionada em registry (`GATEWAY_IMAGE`), URL pública, origem CORS, endpoint OTLP opcional, secret `jwt_public_key` e redes externas `infra_net` e `gateway_identity_net`. Ele configura 2 réplicas, limites/reservas de recursos, atualização start-first e rollback. Exemplo após provisionar secrets/redes e publicar a imagem:

```powershell
docker stack deploy -c GatewayYarp\docker-stack.yml gatewayyarp
```

A stack não publica HTTP/8080. Antes de tráfego externo, implante um reverse proxy com TLS/HTTPS e restrinja acesso direto ao serviço; os detalhes de CIDRs confiáveis, secrets e comandos de provisionamento estão no guia de deploy.

## Health Checks

- `/health/live`: liveness do processo, sem chamadas downstream; use quando se quer reiniciar apenas por falha do processo.
- `/health/ready`: readiness, condicionada ao endpoint `/health/ready` do IdentityService; é usado como healthcheck de imagem, Compose e Swarm.
- `/health`: agregado/compatibilidade; pode retornar 503 quando o Identity está indisponível.

Probes são anônimos e ignoram o rate limit. O status de container ficará `unhealthy` quando Identity estiver indisponível; operadores devem distinguir essa condição de liveness para evitar reinícios em cascata. O Collector OTLP não é dependência de saúde.

## Segurança

- Validar issuer, audience, assinatura RS256 e validade; Gateway recebe somente a chave pública.
- Aplicar autorização e contexto multi-tenant; não confiar em headers de tenant enviados pelo cliente.
- CORS, rate limiting por IP e middleware de segurança são controles adicionais, não uma quota global distribuída nem proteção DDoS.
- O Gateway não processa `X-Forwarded-For` para particionar rate limit. Atrás de proxy, o endereço observado pode ser o do proxy; restringir redes e não confiar em headers encaminhados sem uma cadeia confiável.
- Encerrar TLS na borda antes de expor tráfego externo. Não publicar a porta interna 8080 diretamente em produção.
- Nunca registrar Authorization/JWT, cookies, secrets ou payloads sensíveis.

## Observabilidade

A configuração é centralizada em `Observability` e pode ser sobrescrita por variáveis de ambiente (`Observability__Enabled`, `Observability__OtlpEndpoint`, `Observability__Protocol`, `Observability__SamplingRatio` e `Observability__ExportTimeoutMilliseconds`). Com `Enabled=false`, nenhum provider/exporter OpenTelemetry é registrado e nenhuma conexão OTLP é tentada; console logging e o pipeline HTTP do Gateway continuam funcionando. Com `Enabled=true`, traces, métricas e logs estruturados são exportados via OTLP. Exportações usam timeout configurável (5 s por padrão); falhas do Collector são assíncronas e não fazem parte da readiness/liveness.

Configuração recomendada por ambiente:

- **Development/local:** `Enabled=false` (default e `appsettings.Development.json`); não precisa Collector. Para testar com Collector, defina `Observability__Enabled=true` e `Observability__OtlpEndpoint` no ambiente.
- **Test:** `Enabled=false`; os testes de integração também usam um endpoint inválido para garantir que uma opção desabilitada não tente conectar nem bloqueie o startup.
- **Staging:** não há `appsettings.Staging.json`; mantenha o default desabilitado até provisionar Collector e, então, configure explicitamente `Observability__Enabled=true`, endpoint e sampling por variável de ambiente.
- **Docker/Compose:** default `false`; ative somente quando Collector estiver na rede (`GATEWAY_OBSERVABILITY_ENABLED=true`). `OTEL_EXPORTER_OTLP_ENDPOINT` define o endpoint (default `http://otel-collector:4317`).
- **Production:** `appsettings.Production.json` ativa OTLP com sampling 0.1 e timeout 5 s; sobrescreva endpoint/flag no ambiente quando necessário.
- **Docker Swarm:** `appsettings.Swarm.json` e a stack ativam OTLP por padrão; `GATEWAY_OBSERVABILITY_ENABLED=false` é o fallback operacional se o Collector não estiver provisionado. Endpoint vem de `OTEL_EXPORTER_OTLP_ENDPOINT`.

Para Production/Staging/Swarm, configure Collector disponível, sampling adequado e alertas de falha de exportação; os registros continuam disponíveis em stdout/stderr do container. Não associe Collector à readiness/liveness.

TenantId permanece em scopes/logs e traces para investigação, mas não é uma dimensão de métricas para evitar cardinalidade alta. Nunca registre Authorization/JWT, cookies, secrets ou payloads sensíveis.

### Resultado da auditoria

| Severidade | Problema identificado | Impacto | Correção aplicada |
|---|---|---|---|
| Médio | OTLP estava habilitado no `appsettings.json` comum, inclusive em execução local sem Collector. | Não impedia por si só o startup, mas causava exportações desnecessárias para `localhost:4317`, possíveis logs de falha e consumo de recursos por uma dependência opcional. | Flag padrão desativada; habilitação explícita em Production/Swarm e opt-in no Docker Compose. |
| Médio | Não havia timeout de exportação explicitamente definido pelo projeto. | O comportamento dependia dos defaults da versão/protocolo do SDK em caso de rede degradada, tornando latência e drenagem de filas menos previsíveis. | Timeout configurável, padrão 5 s; endpoints e protocolo validados quando a flag está ativa. |
| Médio | Traces e métricas eram exportados, mas logs só iam para console. | O Collector não recebia logs estruturados, apesar de a configuração de observabilidade parecer habilitar a telemetria integral. | Provider de logs OpenTelemetry/OTLP registrado sob a mesma flag; stdout/stderr continua disponível. |
| Médio | Exceções escapando do middleware eram excluídas das métricas customizadas e não marcavam o span como erro. | Falhas do request podiam ficar subcontadas ou sem status de erro na telemetria. | Métricas são registradas em `finally`, falha recebe status 500 quando a resposta ainda não começou, e o span é marcado como erro. |
| Baixo | Middleware emitia dois logs `Information` por request; também criava outro span `Server` apesar da instrumentação ASP.NET Core já criar o span HTTP de entrada. | Ruído de logs e spans de servidor duplicados, com maior volume/custo de telemetria. | Removidos logs por request; o span de contexto do Gateway é `Internal`, sem alterar respostas já iniciadas. |
| Baixo | Docker Compose e Swarm não tinham uma variável clara e consistente para ativar/desativar telemetria. | Configuração dependia implicitamente do `appsettings` e divergia entre ambientes. | `GATEWAY_OBSERVABILITY_ENABLED` exposto nos dois manifests, com defaults adequados a cada ambiente. |

Não há retry customizado ou loop de conexão implementado pela aplicação. O SDK/exporter OpenTelemetry faz a exportação em background e usa filas/batching internos; os limites de retry dependem da versão/protocolo do exporter. Uma falha do Collector não é um health check e não bloqueia chamadas do Gateway; monitorar falhas de exportação sem incluir OTLP na readiness. Instrumentação customizada registra contagem, duração e status HTTP inclusive em exceções; os tags de métrica têm cardinalidade limitada a método e status.

## Testes

```powershell
dotnet test GatewayYarp\GatewayYarp.Tests\GatewayYarp.Tests.csproj
```

A suite abrange roteamento, JWT/autorização, multi-tenancy, rate limiting, middleware, health checks e observabilidade. Os critérios de cobertura e execução em CI estão em `GatewayYarp.Tests/README.md`.

## Fluxos principais

1. Cliente → proxy TLS → Gateway; validação de token e política, extração/propagação do contexto tenant e encaminhamento YARP.
2. Gateway → IdentityService usando destino conforme ambiente; readiness do Gateway acompanha a readiness do Identity.
3. Falhas e traces recebem correlation/trace context para diagnóstico; métricas evitam dimensão por tenant.

## Troubleshooting

- **401/403:** confira chave pública, issuer/audience, expiração e claims/policy; compare contrato com Identity.
- **Readiness 503:** verifique `/health/ready` do Identity, URL/DNS e connectivity da rede; liveness pode continuar saudável.
- **Compose não inicia:** confira secrets e redes externas e execute `docker compose ... config`.
- **Swarm sem tráfego:** valide `GATEWAY_IMAGE`, secrets, redes, CORS e proxy TLS; a stack intencionalmente não publica 8080.
- **Sem telemetria:** valide endpoint OTLP e conectividade; isso não deve causar falha de liveness/readiness.
