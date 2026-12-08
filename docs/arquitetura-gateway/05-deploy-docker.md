# Fase 5 - Infraestrutura, Docker e Produção

## Objetivo

Implementar toda a infraestrutura operacional da solução GatewayYarp.

Esta fase deve ser baseada integralmente nas decisões aprovadas em:

- 01-decisao-tecnologica.md
- 02-estrutura-solution.md
- 03-seguranca-multi-tenancy.md
- 04-implementacao.md

Nenhuma decisão arquitetural dessas fases deve ser alterada.

---

# Requisitos Gerais

O Gateway deve funcionar nos seguintes cenários:

### Desenvolvimento Local

Gateway executando localmente:

```text
localhost
```

consumindo:

```text
Identity.API em Docker
```

e futuramente:

```text
Condominio.API em Docker
```

---

### Docker

Gateway executando em container Docker.

---

### Docker Swarm

Gateway executando em cluster Docker Swarm.

---

### Produção

Gateway preparado para ambiente produtivo.

---

# Fase 5.1 - Configuração de Ambientes

Implementar:

- appsettings.json
- appsettings.Development.json
- appsettings.Production.json

Definir:

- rotas locais
- rotas Docker
- rotas Swarm
- rate limits
- CORS
- OpenTelemetry
- JWT

Entregar:

Arquivos completos.

Parar ao final da etapa.

---

# Fase 5.2 - Dockerfile

Implementar:

- Dockerfile otimizado
- multi-stage build
- imagem segura
- usuário não-root
- redução de tamanho
- healthchecks

Requisitos:

- .NET 11
- Produção
- Segurança

Entregar:

Dockerfile completo.

Parar ao final da etapa.

---

# Fase 5.3 - Docker Compose

Implementar:

- docker-compose.yml

Configurar:

- Gateway
- Rede compartilhada
- Variáveis de ambiente
- Docker Secrets
- Health Checks

Entregar:

arquivo completo.

Parar ao final da etapa.

---

# Fase 5.4 - Docker Swarm

Implementar stack para produção.

Configurar:

- deploy
- replicas
- restart policy
- rolling update
- rollback
- resources
- health checks

Definir:

- estratégia de escalabilidade
- estratégia de atualização
- estratégia de recuperação

Entregar:

stack completa.

Parar ao final da etapa.

---

# Fase 5.5 - Docker Secrets

Definir:

- `jwt_private_key`: secret exclusivo do IdentityService, usado para assinar tokens RS256;
- `jwt_public_key`: disponibilizado aos validadores (Gateway e microsserviços); pode ser distribuído como configuração íntegra, mas usar Docker Secret mantém o padrão operacional inicial;
- caminhos dos arquivos de chave como configuração não secreta (`Jwt:PrivateKeyFile` apenas no IdentityService e `Jwt:PublicKeyFile` nos validadores);
- demais configurações que devem ou não ser Secret.

A BaseInfrastructure provisiona somente os secrets de SQL Server e RabbitMQ em `BaseInfrastructure/BaseSecretsTxt`. Cada solution mantém seus valores locais em sua própria pasta `SecretsTxt`; os valores reais `.txt` são ignorados pelo Git. O repositório contém apenas modelos `*.txt.example` com placeholders, que devem ser copiados para os nomes `.txt` correspondentes e preenchidos localmente. Nunca versionar credenciais reais.

O par JWT pertence ao IdentityService. A geração cria os PEMs em `IdentityService/SecretsTxt/JwtKeys` (ignorado pelo Git); o setup da Identity provisiona `jwt_private_key` e a chave pública compartilhada `jwt_public_key`. O cleanup da Identity remove sua chave privada e seus próprios secrets, mas preserva `jwt_public_key` enquanto outros validadores puderem usá-la.

Copie cada `*.txt.example` para o nome correspondente sem `.example` e substitua os placeholders por valores locais antes de executar os scripts. Os arquivos `.txt` reais permanecem ignorados pelo Git.

Com PowerShell 7.1 ou superior, execute a sequência a partir da raiz do repositório:

```powershell
pwsh -File .\BaseInfrastructure\1-Criar-Secrets-Base.ps1
pwsh -File .\BaseInfrastructure\2-Criar-Infrastructure-Base.ps1
pwsh -File .\IdentityService\1-Criar-Chaves-Jwt-Rs256.ps1
pwsh -File .\IdentityService\2-Criar-Secrets-Identity.ps1
```

O script de chaves recusa sobrescrever arquivos existentes. Compose local e stack Swarm declaram Docker Secrets externos; provisionar os recursos compartilhados antes das aplicações. A chave privada nunca deve ser montada no Gateway ou em outro microsserviço. Nenhuma chave PEM deve ser colocada em appsettings, logs ou repositório; não reutilizar nem manter em uso o antigo secret compartilhado `jwt_key`.

O IdentityService processa `X-Forwarded-For` apenas quando a conexão vem de uma rede explicitamente confiável. Os manifestos do Gateway e do IdentityService conectam ambos à rede externa `gateway_identity_net`, além da rede compartilhada de infraestrutura. Crie essa rede overlay com subnet exclusiva antes do deploy (use uma faixa CIDR não sobreposta), conecte somente Gateway e Identity e configure `GATEWAY_TRUSTED_NETWORK` com o CIDR dessa subnet. Não confie na rede compartilhada com outros serviços. Em desenvolvimento com o Gateway no host e Identity em Docker, configure apenas o endereço/rede de origem do Gateway local. A rota de login do Gateway substitui o valor fornecido pelo cliente antes de encaminhá-lo. A configuração de produção falha na inicialização se o CIDR não for definido ou for inválido.

Não há proxy TLS externo configurado neste repositório. A stack Swarm não publica uma porta HTTP do Gateway; o serviço só é alcançável por redes overlay. Antes de expor a API, implante um reverse proxy TLS (por exemplo, Traefik, Nginx ou HAProxy) conectado à `infra_net`, publique nele apenas HTTPS/443 e encaminhe internamente para `gateway:8080`. Restrinja por firewall qualquer caminho alternativo até o serviço e não publique 8080. Sem esse proxy e sua terminação TLS, não coloque o Gateway em produção. Exemplo de criação da rede Gateway–Identity (ajuste o CIDR para uma faixa livre no Swarm): `docker network create --driver overlay --attachable --internal --subnet 10.250.0.0/24 gateway_identity_net`.

## Estratégia de health checks para produção

### Achados e severidade

| Severidade | Problema encontrado | Risco | Correção aplicada |
|---|---|---|---|
| Alta | Os endpoints de health do Gateway herdavam a política fallback de autenticação. | Probes sem JWT recebiam 401 e podiam interpretar o serviço como indisponível. | `/health`, `/health/live` e `/health/ready` permitem acesso anônimo e ignoram rate limiting. |
| Média | Os healthchecks de contêiner usavam `/health`, que agrega dependências; o Gateway verificava o endpoint genérico do Identity. | Uma falha downstream contaminava a saúde do processo do Gateway e podia gerar indisponibilidade em cascata ou sinalização operacional falsa. | Containers verificam `/health/live`; o Gateway consulta explicitamente `/health/ready` do Identity. |
| Média | O Identity não separava liveness/readiness e não verificava RabbitMQ. | Falha de dependência podia ser confundida com falha do processo; problemas nos fluxos assíncronos não apareciam na readiness. | Liveness independente; readiness limitada a SQL Server e RabbitMQ, com timeout de 3 s por dependência. |

| Serviço / endpoint | Semântica | Verificações | Uso recomendado |
|---|---|---|---|
| Gateway `/health/live` | Liveness | O processo HTTP do Gateway responde; não chama Identity nem outros serviços. | Docker HEALTHCHECK, Compose, Swarm e Kubernetes liveness probe. |
| Gateway `/health/ready` | Readiness | A readiness do IdentityService responde dentro de `HealthChecks:IdentityService:TimeoutSeconds` (3 s por padrão). | Kubernetes readiness probe e retirada temporária do tráfego de entrada. |
| Gateway `/health` | Compatibilidade / agregado de readiness | Inclui o check local e o IdentityService; dependência indisponível resulta em 503. | Diagnóstico e compatibilidade; não usar como liveness de contêiner. |
| IdentityService `/health/live` | Liveness | O processo HTTP responde; não consulta SQL Server ou RabbitMQ. | Docker HEALTHCHECK, Compose, Swarm e Kubernetes liveness probe. |
| IdentityService `/health/ready` | Readiness | Conectividade SQL Server e conexão RabbitMQ, cada um com tag `ready` e timeout de 3 s. | Kubernetes readiness probe e retirada temporária do tráfego. |
| IdentityService `/health` | Compatibilidade / agregado | Agrega liveness e as dependências críticas de readiness. | Diagnóstico; não usar como liveness de contêiner. |

**Decisões arquiteturais:** liveness mede se o processo pode continuar; dependências nunca fazem o processo parecer morto, evitando reinícios em cascata. Readiness mede se o serviço pode cumprir suas funções: SQL Server é essencial ao Identity e RabbitMQ é necessário para entregar os fluxos assíncronos de e-mail/token por meio do outbox. Ambos os checks do Identity têm timeout máximo de 3 s. Como os destinos do Gateway neste repositório encaminham ao IdentityService, a readiness do Gateway depende da readiness do Identity; isso não afeta sua liveness. O probe RabbitMQ abre uma conexão de verificação, sem reutilizar nem alterar a conexão de publicação do outbox.

Docker HEALTHCHECK só registra o estado de saúde do contêiner; não substitui uma readiness probe do orquestrador nem garante por si só que o tráfego deixe de chegar. Os Dockerfiles, Compose e stack Swarm usam `/health/live`. Não há manifesto Kubernetes neste repositório: configurar `livenessProbe` como `/health/live` e `readinessProbe` como `/health/ready`; não configure a readiness como liveness. `/health` permanece como endpoint agregado para consumidores existentes e diagnóstico. OpenTelemetry/Collector não é dependência de saúde: falhas de exportação de traces/métricas não devem tornar o serviço não pronto nem provocar restart; devem ser observadas e corrigidas operacionalmente.

## Decisões operacionais dos achados médios

- **Métricas e TenantId:** TenantId permanece em logs estruturados e no span de trace para investigação seletiva, mas foi removido das dimensões de métricas `gateway.http.server.requests` e `gateway.http.server.request.duration`. Dimensões por tenant criariam uma série temporal por tenant e por combinação de método/status, elevando cardinalidade e custo em Prometheus/Collector; traces e logs permitem procurar um tenant específico sem multiplicar séries de métricas. Traces/logs ainda devem ter retenção, acesso e amostragem apropriados.
- **Rate limit do Gateway:** a configuração é fixed-window, 100 requisições por 60 segundos, sem fila, particionada por `HttpContext.Connection.RemoteIpAddress`. O limiter e seus contadores são locais à memória de cada processo: não há estado compartilhado entre réplicas, e reiniciar uma réplica descarta seus contadores. Com acesso direto e N réplicas, o limite agregado para uma mesma chave pode chegar aproximadamente a N × 100 por janela se o balanceador distribuir as requisições entre elas; não é uma quota global, e janelas fixas também permitem rajadas na transição entre janelas.
- **IP e balanceamento:** o Gateway não executa `UseForwardedHeaders`; portanto, não confia nem converte `X-Forwarded-For` para definir a partição. Diretamente conectado, a chave é o IP do peer observado pela conexão. Atrás do reverse proxy previsto para Swarm, a chave tende a ser o IP do proxy, não o IP individual do cliente: vários clientes podem compartilhar o mesmo bucket em cada réplica. O balanceador escolhe a réplica e cada réplica mantém seu próprio bucket, então o limite percebido depende do caminho de tráfego; não se deve anunciar o valor como quota garantida por cliente. Não habilitar confiança em headers encaminhados sem restringir proxies/redes confiáveis e impedir acesso que os contorne.
- **Proteção de login:** o Identity limita login a 10 requisições/minuto por IP depois de processar forwarded headers. Esse limiter também é local ao processo; se Identity tiver várias réplicas, o limite agregado pode crescer com elas. É uma defesa adicional do endpoint de login, não um rate limit global do Gateway nem proteção DDoS.
- **Alternativas e decisão:** manter o limiter em memória tem custo operacional e complexidade mínimos, e é suficiente como controle local/coarse para o estágio atual. Um limiter distribuído com Redis compartilharia contadores entre réplicas e tornaria possível uma quota agregada, mas exigiria estado atômico, integração/testes, alta disponibilidade, monitoramento, segurança e tratamento da indisponibilidade/latência do Redis; adiciona custo de infraestrutura e um caminho crítico de rede. Um proxy/WAF na borda pode bloquear abuso antes do Gateway e oferecer limites por IP, com baixo impacto no código, mas exige operar/configurar esse componente e confiar corretamente na cadeia de proxies; não substitui quotas de negócio por usuário/tenant. Afinidade de sessão não compartilha contadores, reduz a qualidade do balanceamento e não fornece garantia global.
- **Conclusão:** não há requisito registrado de quota global rígida nem evidência de abuso sustentado que justifique Redis agora. Mantemos o limiter local e documentamos sua semântica; o proxy/WAF de borda deve fornecer proteção volumétrica quando implantado. Reavaliar Redis ou quotas distribuídas quando houver requisito mensurável de limite agregado por cliente/usuário/tenant, incidentes que o limite local não contenha ou métricas de operação que demonstrem esse ganho. Uma quota por cliente atrás do proxy também requer resolver primeiro a identidade do IP de forma confiável; Redis sozinho não corrige uma chave de partição inadequada.
- **Destino Identity:** há um único destination YARP apontando para o endereço do serviço Identity. YARP não tem destinos alternativos configurados; no Swarm, o nome estável do serviço pode ser uma VIP que distribui tráfego entre tasks se o Identity for escalado. Com uma task, não há redundância de aplicação e a recuperação depende de substituição/restart pelo Swarm. Mantemos a configuração simples; escalar requer validar capacidade e dependências compartilhadas do Identity.
- **Version claim:** o Gateway valida que `token_version` exista e seja numérica, mas não consulta estado atual. O Identity valida a versão e status/tenant/role no banco durante autenticação; como os destinos protegidos configurados pertencem ao Identity, é essa validação que efetiva revogação por troca de senha, bloqueio ou alteração de estado. A checagem local do Gateway serve como filtro de formato/política, não como mecanismo de revogação. Evita duplicar acesso ao banco no Gateway. Qualquer novo backend que confie apenas nos claims encaminhados precisa validar a revogação/estado por conta própria ou usar um contrato de confiança explícito.

Para limpeza, execute `MessagingService/0-Cleanup-Local-Secrets.ps1`, `GatewayYarp/0-Cleanup-GatewayYarp.ps1` e `IdentityService/0-Cleanup-Identity.ps1`, nessa ordem, e só depois `BaseInfrastructure/0-Cleanup-Base.ps1`. A ordem evita remover secrets ainda utilizados por outros serviços. O cleanup Base remove os volumes de SQL Server e RabbitMQ (apagando os dados persistidos) e não remove serviços de aplicação. O cleanup do Gateway aceita `-StackName` caso a stack tenha sido implantada com nome diferente de `gatewayyarp`; ele preserva o secret público JWT compartilhado.

Entregar:

- código completo;
- configuração de Compose/Swarm e scripts compatíveis com o ADR 07;
- evidência de que somente o IdentityService recebe `jwt_private_key`.

Parar ao final da etapa.

---

# Fase 5.6 - Observabilidade em Produção

Implementar:

- OpenTelemetry
- Logs Estruturados
- CorrelationId
- Tracing

Definir:

- o que registrar
- o que NÃO registrar

Proibir:

- JWT
- Senhas
- Secrets
- Connection Strings
- Tokens

Entregar:

configuração completa.

Parar ao final da etapa.

---

# Fase 5.7 - Revisão Operacional

Validar:

- Desenvolvimento Local
- Docker
- Docker Swarm
- Produção

Gerar:

Checklist final de produção.

Entregar:

Relatório completo de readiness para produção.

Parar ao final da implementação.