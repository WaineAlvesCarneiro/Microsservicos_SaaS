# ROADMAP MASTER

## Projeto Microsservicos_SaaS

### Consolidação das auditorias dos PROMPTS 1 a 15 e planejamento dos PROMPTS 16 e 17
Agora vamos organizar tudo com um objetivo muito claro:
```
Construir uma arquitetura SaaS multi-tenant baseada em boas práticas de engenharia de software, priorizando segurança, qualidade, desempenho, resiliência, escalabilidade, testabilidade e facilidade de manutenção.
```
Vou consolidar as recomendações que surgiram nas nossas análises, incluindo problemas corrigidos, implementações pendentes, decisões arquiteturais e melhorias futuras.

Também vou reorganizar os PROMPTS 16 e 17 para evitar que o GitHub Copilot refaça trabalhos anteriores ou introduza regressões.

Uma observação importante: os status abaixo refletem o código e os resultados apresentados nos exports das auditorias. Não representam uma nova validação direta do estado atual do repositório.

# PARTE 1. PRINCIPAIS DECISÕES ARQUITETURAIS

Estas decisões já foram tomadas e devem orientar as próximas implementações.

| ID | Decisão | Status |
|----|---------|--------|
| ARQ-001 | Utilizar .NET 11 | ✅ Adotado |
| ARQ-002 | Gateway baseado em YARP | ✅ Adotado |
| ARQ-003 | IdentityService independente | ✅ Adotado |
| ARQ-004 | MessagingService independente | ✅ Adotado |
| ARQ-005 | SQL Server | ✅ Adotado |
| ARQ-006 | RabbitMQ | ✅ Adotado |
| ARQ-007 | Docker Swarm como orquestrador de produção | ✅ Definido |
| ARQ-008 | Traefik como reverse proxy de borda | ✅ Decidido |
| ARQ-009 | HTTPS/TLS na borda pelo Traefik | ✅ Decidido, implementação pendente |
| ARQ-010 | Rede infra_net | ✅ Criada |
| ARQ-011 | Rede gateway_identity_net | ✅ Criada |
| ARQ-012 | Redes overlay com --opt encrypted | ✅ Implementado no script |
| ARQ-013 | JWT com assinatura RS256 | ✅ Implementado |
| ARQ-014 | Gateway recebe somente chave pública JWT | ✅ Implementado |
| ARQ-015 | Validção adicional de JWT no Identity | ✅ Implementado |
| ARQ-016 | Outbox Pattern | ✅ Implementado |
| ARQ-017 | Refresh Token Rotation | ✅ Implementado |
| ARQ-018 | OpenTelemetry opcional | ✅ Implementado |
| ARQ-019 | Redis para rate limiting distribuído | ⏳ Adiado |
| ARQ-020 | IdentityService com múltiplas réplicas | 🔶 Planejado |
| ARQ-021 | Tenancy administrativa real Sistema Syst | ✅ Implementado |

## Decisão importante sobre Multi-Tenancy

A arquitetura antiga usava:

TenancyId = 0

como representação especial da tenancy administrativa.

Você corrigiu isso criando uma tenancy real:

Sistema Syst, do tipo Master, antes da criação do primeiro usuário administrador.

Isso precisa continuar sendo uma regra arquitetural:

- Não utilizar tenant zero como identidade administrativa.
- Não tratar TenancyId = 0 como tenant válido.
- Não permitir consultas globais apenas porque um parâmetro recebeu zero.
- Não conceder privilégios administrativos globais exclusivamente por pertencer à tenancy Master.
- Diferenciar identidade da tenancy e permissões administrativas do usuário.

Status: implementação inicial concluída, mas a remoção completa das convenções legadas ainda precisa ser comprovada.

# PARTE 2. CRITÉRIOS DE PRIORIDADE

Para organizar o trabalho com o Copilot, sugiro quatro níveis.

| Prioridade | Significado |
|------------|-------------|
| 🔴 P0 | Risco crítico ou alto que deve ser resolvido antes de produção |
| 🟠 P1 | Engenharia, segurança e confiabilidade necessárias para produção |
| 🟡 P2 | Melhorias relevantes de robustez, desempenho e manutenção |
| 🔵 P3 | Evoluções que dependem de escala ou requisitos futuros |

Um item P0 não significa necessariamente que a vulnerabilidade foi comprovada. Pode significar que o impacto potencial é alto e a verificação ainda está pendente.

# PARTE 3. BACKLOG COMPLETO POR DOMÍNIO

# A. Multi-Tenancy e isolamento de dados

Este continua sendo o domínio de maior prioridade.

O PROMPT 11 apresentou indícios de acesso cross-tenant, e ainda não consolidamos definitivamente o resultado completo do 11.3.

| ID | Recomendação | Prioridade | Status |
|----|--------------|------------|--------|
| MT-001 | Concluir auditoria do PROMPT 11, incluindo 11.3 | 🔴 P0 | Pendente |
| MT-002 | Reavaliar todas as conclusões usando a tenancy real Sistema Syst | 🔴 P0 | Pendente |
| MT-003 | Eliminar uso legado de TenancyId = 0 como tenancy administrativa | 🔴 P0 | Validar |
| MT-004 | Revisar GetAllAsync(long tenancyId = 0) e métodos equivalentes | 🔴 P0 | Pendente |
| MT-005 | Impedir consultas globais por parâmetros sentinela sem autorização | 🔴 P0 | Pendente |
| MT-006 | Auditar TenancyRepository | 🔴 P0 | Pendente |
| MT-007 | Auditar AuthUserRepository | 🔴 P0 | Pendente |
| MT-008 | Auditar consultas GetByIdAsync sem escopo de tenant | 🔴 P0 | Pendente |
| MT-009 | Auditar GetAllPagedAsync | 🔴 P0 | Pendente |
| MT-010 | Auditar criação de usuários com tenant informado pelo cliente | 🔴 P0 | Pendente |
| MT-011 | Auditar atualização de usuários entre tenants | 🔴 P0 | Pendente |
| MT-012 | Auditar exclusão e desativação de registros | 🔴 P0 | Pendente |
| MT-013 | Validar isolamento nos handlers CQRS | 🔴 P0 | Pendente |
| MT-014 | Validar proteção contra IDOR/BOLA | 🔴 P0 | Pendente |
| MT-015 | Validar operações CRUD de Síndico, Porteiro e Suporte | 🔴 P0 | Pendente |
| MT-016 | Verificar cobertura das políticas administrativas do Identity | 🔴 P0 | Parcial |
| MT-017 | Definir contrato obrigatório de TenantContext na aplicação | 🟠 P1 | Avaliar |
| MT-018 | Avaliar Global Query Filters do EF Core | 🟠 P1 | Avaliar |
| MT-019 | Garantir proteção também em updates/deletes diretos | 🔴 P0 | Pendente |
| MT-020 | Criar testes com dois ou mais tenants reais | 🔴 P0 | Pendente |
| MT-021 | Testar tentativa de leitura cross-tenant | 🔴 P0 | Pendente |
| MT-022 | Testar tentativa de escrita cross-tenant | 🔴 P0 | Pendente |
| MT-023 | Testar criação de usuários em tenant indevido | 🔴 P0 | Pendente |
| MT-024 | Testar autorização global da tenancy Master | 🟠 P1 | Pendente |
| MT-025 | Validar tenant em mensagens e processamento assíncrono | 🟠 P1 | Parcial |
| MT-026 | Documentar regras de isolamento e exceções administrativas | 🟠 P1 | Pendente

## Minha recomendação

Não implementar filtros globais indiscriminadamente.

Primeiro precisamos levantar quais entidades são:

- Globais do sistema.
- Exclusivas de cada tenant.
- Compartilhadas por regras explícitas.
- Administrativas.

Depois disso, escolher a estratégia de isolamento.

Critério de encerramento: nenhum usuário de um tenant pode ler, alterar, excluir ou criar dados em outro tenant sem autorização explícita e auditável.

# B. Autenticação, JWT e sessões

A arquitetura atual é boa. Aqui o foco passa a ser eliminar lacunas e evitar regressões.

| ID | Recomendação | Prioridade | Status |
|----|--------------|------------|--------|
| AUTH-001 | Preservar RS256 e validação completa de JWT | 🔴 P0 | ✅ Implementado |
| AUTH-002 | Preservar chave privada exclusivamente no Identity | 🔴 P0 | ✅ Implementado |
| AUTH-003 | Validar issuer, audience, assinatura e expiração | 🔴 P0 | ✅ Implementado |
| AUTH-004 | Preservar validação de claims obrigatórias | 🔴 P0 | ✅ Implementado |
| AUTH-005 | Preservar Refresh Token Rotation | 🔴 P0 | ✅ Implementado |
| AUTH-006 | Preservar Refresh Reuse Detection | 🔴 P0 | ✅ Implementado |
| AUTH-007 | Auditar concorrência entre solicitações de refresh | 🟠 P1 | Parcial |
| AUTH-008 | Validar revogação em alterações sensíveis | 🟠 P1 | Parcial |
| AUTH-009 | Documentar limites da revogação de access tokens | 🟠 P1 | Pendente |
| AUTH-010 | Definir requisito de logout global | 🔵 P3 | Não implementado |
| AUTH-011 | Implementar logout global se aprovado | 🔵 P3 | Futuro |
| AUTH-012 | Definir estratégia de revogação para futuros microsserviços | 🟠 P1 | Pendente |
| AUTH-013 | Testar acesso com usuário bloqueado | 🔴 P0 | Validar |
| AUTH-014 | Testar acesso com tenancy desativada | 🔴 P0 | Validar |
| AUTH-015 | Testar alteração de role com token antigo | 🔴 P0 | Validar |
| AUTH-016 | Testar troca de senha e TokenVersion | 🔴 P0 | Parcial |
| AUTH-017 | Documentar diferença entre logout e revogação imediata | 🟡 P2 | Pendente |
| AUTH-018 | Definir política de rotação das chaves JWT | 🟠 P1 | Pendente |
| AUTH-019 | Testar indisponibilidade e troca de chave pública | 🟠 P1 | Pendente |

## Atenção ao TokenVersion

O Gateway verifica a validade estrutural do JWT, mas não consulta a versão atual do token no banco.

O Identity realiza essa validação adicional.

Isso é coerente com a arquitetura atual.

Entretanto, quando surgirem novos serviços, eles deverão obedecer ao mesmo contrato de segurança.

Não tratar um JWT criptograficamente válido como prova automática de que a sessão ainda está autorizada.

# C. GatewayYarp e autorização

Aqui entram as pendências do PROMPT 15 e a reformulação do PROMPT 16.

| ID | Recomendação | Prioridade | Status |
|----|--------------|------------|--------|
| GW-001 | Finalizar PROMPT 15 interrompido por falta de créditos | 🟠 P1 | Pendente |
| GW-002 | Revisar regressão dos healthchecks no PROMPT 15 | 🔴 P0 | Pendente |
| GW-003 | Preservar separação entre liveness e readiness | 🔴 P0 | Parcial |
| GW-004 | Testar Fail Fast de destinos YARP inválidos | 🟠 P1 | Incompleto |
| GW-005 | Preservar validação de URL HTTP/HTTPS de destinos | 🟠 P1 | ✅ Implementado |
| GW-006 | Auditar a matriz completa de rotas YARP | 🔴 P0 | Parcial |
| GW-007 | Executar PROMPT 16 atualizado | 🔴 P0 | Não iniciado |
| GW-008 | Validar AuthorizationPolicy de todas as rotas | 🔴 P0 | Parcial |
| GW-009 | Garantir comportamento Secure by Default | 🔴 P0 | Parcial |
| GW-010 | Preservar FallbackPolicy | 🔴 P0 | ✅ Implementado |
| GW-011 | Revisar políticas de /Auth/* | 🔴 P0 | Pendente |
| GW-012 | Revisar políticas de /Tenancy/* | 🔴 P0 | Pendente |
| GW-013 | Garantir 401 para usuários não autenticados | 🔴 P0 | Parcial |
| GW-014 | Garantir 403 para usuários sem permissão | 🔴 P0 | Parcial |
| GW-015 | Garantir que requisições rejeitadas não cheguem ao Identity | 🔴 P0 | Validar |
| GW-016 | Preservar autenticação e autorização no Identity | 🔴 P0 | ✅ Implementado |
| GW-017 | Conferir precedência das rotas específicas e catch-all | 🟠 P1 | Pendente |
| GW-018 | Revisar exposição de endpoints internos pelo Gateway | 🔴 P0 | Pendente |
| GW-019 | Revisar comportamento de rotas desconhecidas | 🟠 P1 | Parcial |
| GW-020 | Auditar resposta e diagnóstico de erros 502 | 🟠 P1 | Parcial |
| GW-021 | Preservar CorrelationId nos erros de proxy | 🟠 P1 | ✅ Parcial |
| GW-022 | Validar propagação de headers entre Traefik, Gateway e Identity | 🔴 P0 | Pendente |
| GW-023 | Revisar IP real do cliente para rate limiting | 🟠 P1 | Pendente |
| GW-024 | Auditar proteção contra header spoofing | 🔴 P0 | Parcial |
| GW-025 | Revisar confiança nos proxies autorizados | 🔴 P0 | Pendente |
| GW-026 | Validar comunicação com Identity via DNS do Swarm | 🟠 P1 | Pendente |
| GW-027 | Criar testes de integração por rota e role | 🔴 P0 | Pendente |
| GW-028 | Criar teste negativo por rota protegida | 🔴 P0 | Pendente |

## Uma correção importante no PROMPT 16 original

Você escreveu:

/Auth/refresh-token

Mas os exports mais recentes mostram a rota:

/Auth/refresh

Inclusive existe um teste que verifica que a rota antiga /Auth/refresh-token não é encaminhada.

#### O PROMPT 16 precisa utilizar as rotas reais da implementação atual.

A documentação oficial do YARP confirma que AuthorizationPolicy pode ser definida por rota e que uma FallbackPolicy também pode proteger rotas sem política explícita.
microsoft

Portanto, não devemos pedir ao Copilot para corrigir um problema que talvez já esteja resolvido.

# D. Health Checks e resiliência

O principal trabalho já foi feito no PROMPT 6, mas houve uma alteração posterior que precisamos reavaliar.

| ID | Recomendação | Prioridade | Status |
|----|--------------|------------|--------|
| HC-001 | Gateway /health/live independente do Identity | 🔴 P0 | ✅ Implementado |
| HC-002 | Gateway /health/ready verificando Identity | 🟠 P1 | ✅ Implementado |
| HC-003 | Identity /health/live independente de SQL/Rabbit | 🔴 P0 | ✅ Implementado |
| HC-004 | Identity /health/ready verificando SQL e Rabbit | 🟠 P1 | ✅ Implementado |
| HC-005 | Preservar /health agregado | 🟡 P2 | ✅ Implementado |
| HC-006 | Corrigir healthcheck de container alterado no PROMPT 15 | 🔴 P0 | Pendente |
| HC-007 | Separar claramente checks de processo e dependências | 🔴 P0 | Parcial |
| HC-008 | Testar Identity indisponível sem reiniciar Gateway desnecessariamente | 🔴 P0 | Pendente |
| HC-009 | Testar recuperação de dependências | 🟠 P1 | Pendente |
| HC-010 | Validar comportamento de saúde no Docker Swarm | 🟠 P1 | Pendente |
| HC-011 | Definir estratégia de health checks no Traefik | 🟠 P1 | Pendente |
| HC-012 | Implementar health operacional do MessagingService | 🟠 P1 | Pendente |
| HC-013 | Diferenciar erro transitório e falha permanente do consumer | 🟠 P1 | Pendente |
| HC-014 | Evitar incluir Collector OTLP na readiness | 🟡 P2 | ✅ Decidido |

## Decisão que eu manteria

Para o Docker HEALTHCHECK do Gateway, recomendo voltar a utilizar /health/live, mantendo /health/ready disponível para consumidores que realmente executem decisões de roteamento baseadas em readiness.

Isso preserva a distinção recomendada pela Microsoft.
microsoft

Importante: o comportamento real do healthcheck no Swarm e sua integração com o Traefik precisam ser validados. Não devemos presumir que todas as plataformas tratam um status unhealthy da mesma forma.

# E. Traefik, TLS e segurança de rede

Traefik foi escolhido, mas ainda não foi implementado.

Este será um dos principais blocos do roadmap.

| ID | Recomendação | Prioridade | Status |
|----|--------------|------------|--------|
| TLS-001 | Implementar Traefik como proxy de borda | 🟠 P1 | Pendente |
| TLS-002 | Configurar HTTPS público | 🔴 P0 | Pendente |
| TLS-003 | Configurar certificados TLS válidos | 🔴 P0 | Pendente |
| TLS-004 | Definir renovação automática dos certificados | 🟠 P1 | Pendente |
| TLS-005 | Configurar redirecionamento HTTP para HTTPS | 🟠 P1 | Pendente |
| TLS-006 | Configurar entrypoints HTTP e HTTPS | 🟠 P1 | Pendente |
| TLS-007 | Definir routers e services do Traefik | 🟠 P1 | Pendente |
| TLS-008 | Definir integração Traefik com Docker Swarm | 🟠 P1 | Pendente |
| TLS-009 | Configurar acesso do Traefik à rede do Gateway | 🔴 P0 | Pendente |
| TLS-010 | Restringir acesso direto ao Gateway | 🔴 P0 | Pendente |
| TLS-011 | Restringir acesso direto ao Identity | 🔴 P0 | Pendente |
| TLS-012 | Restringir exposição de SQL Server | 🔴 P0 | Pendente |
| TLS-013 | Restringir exposição do RabbitMQ | 🔴 P0 | Pendente |
| TLS-014 | Configurar proxies e redes confiáveis | 🔴 P0 | Pendente |
| TLS-015 | Definir encaminhamento seguro de X-Forwarded-For | 🔴 P0 | Pendente |
| TLS-016 | Definir encaminhamento seguro de X-Forwarded-Proto | 🟠 P1 | Pendente |
| TLS-017 | Definir encaminhamento seguro de X-Forwarded-Host | 🟠 P1 | Pendente |
| TLS-018 | Impedir spoofing por headers fornecidos pelo cliente | 🔴 P0 | Parcial |
| TLS-019 | Definir política de HSTS | 🟠 P1 | Parcial |
| TLS-020 | Definir versões e parâmetros TLS aceitos | 🟠 P1 | Pendente |
| TLS-021 | Proteger dashboard administrativo do Traefik | 🔴 P0 | Pendente |
| TLS-022 | Não expor desnecessariamente o Docker Socket | 🔴 P0 | Pendente |
| TLS-023 | Avaliar Docker Socket Proxy ou alternativa de menor privilégio | 🟠 P1 | Pendente |
| TLS-024 | Configurar logs de acesso do Traefik | 🟠 P1 | Pendente |
| TLS-025 | Integrar métricas do Traefik à observabilidade | 🟡 P2 | Pendente |
| TLS-026 | Avaliar rate limiting na borda | 🟠 P1 | Pendente |
| TLS-027 | Definir estratégia de proteção contra tráfego abusivo | 🟠 P1 | Pendente |
| TLS-028 | Testar comunicação HTTPS externa ponta a ponta | 🔴 P0 | Pendente |
| TLS-029 | Definir se haverá TLS também entre serviços internos | 🟠 P1 | Pendente |
| TLS-030 | Documentar arquitetura de confiança Traefik → Gateway → Identity | 🔴 P0 | Pendente |

## Sobre as redes criptografadas

Você já implementou --opt encrypted na criação de:

- infra_net
- gateway_identity_net

Isso foi uma boa decisão.

Entretanto, devemos validar o comportamento real após a implantação.

A documentação oficial do Docker confirma o suporte à criptografia de tráfego de aplicação nas redes overlay com --opt encrypted.

####  Rede overlay criptografada não substitui automaticamente TLS de aplicação, autenticação de serviços ou controle de acesso.

# F. Docker Compose, Swarm e infraestrutura

Este domínio será tratado principalmente pelo PROMPT 17 reorganizado.

| ID	| Recomendação	| Prioridade	| Status
|------|--------------|------------|--------|
| DOC-001 | Executar auditoria Docker/Compose/Swarm | 🟠 P1 | Não iniciada |
| DOC-002 | Validar instalação limpa do projeto | 🟠 P1 | Pendente |
| DOC-003 | Verificar compatibilidade real com Docker Compose | 🟠 P1 | Pendente |
| DOC-004 | Verificar recursos que dependem de Swarm | 🟠 P1 | Pendente |
| DOC-005 | Documentar diferenças Compose x Swarm | 🟡 P2 | Pendente |
| DOC-006 | Validar criação de redes pelo script de infraestrutura | 🟠 P1 | Parcial |
| DOC-007 | Validar redes criptografadas em execução | 🟠 P1 | Pendente |
| DOC-008 | Auditar todos os Docker Secrets | 🔴 P0 | Pendente |
| DOC-009 | Validar provisionamento e nomes dos Secrets | 🟠 P1 | Pendente |
| DOC-010 | Auditar permissões dos Secrets por serviço | 🔴 P0 | Pendente |
| DOC-011 | Centralizar documentação de variáveis de ambiente | 🟡 P2 | Pendente |
| DOC-012 | Validar nomes DNS dos serviços | 🟠 P1 | Pendente |
| DOC-013 | Validar isolamento entre redes | 🔴 P0 | Pendente |
| DOC-014 | Definir estratégia de versionamento das imagens | 🟠 P1 | Pendente |
| DOC-015 | Evitar latest como referência de produção | 🟠 P1 | Pendente |
| DOC-016 | Configurar registry de imagens | 🟠 P1 | Pendente |
| DOC-017 | Definir atualização gradual das tasks | 🟠 P1 | Parcial |
| DOC-018 | Definir rollback de deploy | 🟠 P1 | Parcial |
| DOC-019 | Configurar limites de CPU e memória | 🟠 P1 | Parcial |
| DOC-020 | Configurar reservas de recursos | 🟠 P1 | Parcial |
| DOC-021 | Revisar placement constraints e distribuição dos serviços | 🟠 P1 | Pendente |
| DOC-022 | Validar persistência dos volumes | 🔴 P0 | Pendente |
| DOC-023 | Auditar scripts de cleanup e risco de perda de dados | 🔴 P0 | Pendente |
| DOC-024 | Garantir que cleanup não apague produção acidentalmente | 🔴 P0 | Pendente |
| DOC-025 | Automatizar validação dos manifests | 🟠 P1 | Pendente |
| DOC-026 | Criar procedimento de implantação reproduzível | 🟠 P1 | Pendente |
| DOC-027 | Criar procedimento de recuperação de falhas | 🟠 P1 | Pendente |
| DOC-028 | Revisar estratégia de inicialização dos serviços | 🟠 P1 | Pendente |
| DOC-029 | Simular ausência de SQL, RabbitMQ, Identity e Secrets | 🟠 P1 | Pendente |
| DOC-030 | Documentar restauração integral de ambiente | 🟠 P1 | Pendente |

## Uma observação importante

O projeto utiliza recursos típicos do Swarm, incluindo overlay networks e Docker Secrets externos.

Como o Docker exige um Swarm para criar redes overlay distribuídas, a auditoria precisa distinguir claramente:

- Docker Compose independente do Swarm.
- Docker Compose executado com infraestrutura Swarm previamente provisionada.
- Docker Stack em Swarm.

Não devemos declarar suporte independente a Compose sem comprovar isso.

# G. SQL Server e persistência

O PROMPT 13 documentou vários pontos importantes, mas nem todos foram implementados.

| ID | Recomendação | Prioridade | Status |
|------|--------------|------------|--------|
| SQL-001 | Habilitar criptografia TLS no SQL Server | 🔴 P0 | Pendente |
| SQL-002 | Validar certificado SQL Server | 🔴 P0 | Pendente |
| SQL-003 | Remover Encrypt=false em produção | 🔴 P0 | Pendente |
| SQL-004 | Remover TrustServerCertificate=true em produção | 🔴 P0 | Pendente |
| SQL-005 | Criar login SQL exclusivo para Identity | 🔴 P0 | Pendente |
| SQL-006 | Criar login SQL exclusivo para Messaging | 🔴 P0 | Pendente |
| SQL-007 | Aplicar princípio do menor privilégio | 🔴 P0 | Pendente |
| SQL-008 | Separar credenciais de migration e runtime | 🟠 P1 | Pendente |
| SQL-009 | Retirar migrations automáticas do startup de produção | 🟠 P1 | Pendente |
| SQL-010 | Implementar migrations como etapa de deploy | 🟠 P1 | Pendente |
| SQL-011 | Revisar scripts SQL antes da aplicação | 🟠 P1 | Pendente |
| SQL-012 | Testar migrations com SQL Server real | 🟠 P1 | Pendente |
| SQL-013 | Validar índices das tabelas operacionais | 🟠 P1 | Pendente |
| SQL-014 | Avaliar índices de consultas multi-tenant | 🟠 P1 | Pendente |
| SQL-015 | Avaliar uso de índices compostos por TenantId | 🟠 P1 | Pendente |
| SQL-016 | Validar locking e transações concorrentes | 🟠 P1 | Pendente |
| SQL-017 | Avaliar rowversion em entidades concorridas | 🟡 P2 | Avaliar |
| SQL-018 | Criar política de retenção da Outbox | 🟠 P1 | Pendente |
| SQL-019 | Criar política de retenção de NotificationLogs | 🟠 P1 | Pendente |
| SQL-020 | Criar rotina controlada de expurgo | 🟠 P1 | Pendente |
| SQL-021 | Definir política de backup | 🔴 P0 | Pendente |
| SQL-022 | Testar restauração de backup | 🔴 P0 | Pendente |
| SQL-023 | Definir RPO e RTO | 🟠 P1 | Pendente |
| SQL-024 | Monitorar crescimento das bases | 🟠 P1 | Pendente |
| SQL-025 | Monitorar consultas lentas | 🟠 P1 | Pendente |
| SQL-026 | Validar connection pooling | 🟠 P1 | Pendente |
| SQL-027 | Validar retry de conexões e comandos | 🟠 P1 | Parcial |
| SQL-028 | Definir estratégia de recuperação do SQL Server | 🟠 P1 | Pendente |

A orientação atual do EF Core recomenda escolher a implantação de migrations conforme o ambiente, incluindo migration bundles e scripts SQL revisados. O EF Core moderno também possui mecanismos de bloqueio de migração, portanto não devemos afirmar que toda execução concorrente causará corrupção, mas uma etapa controlada de deploy continua sendo minha recomendação.
microsoft

# H. MessagingService e RabbitMQ

O MessagingService apresentou uma arquitetura inicial boa, mas ainda tem uma lacuna importante de testes.

| ID | Recomendação | Prioridade | Status |
|---------|----------------|------------|--------|
| MSG-001 | Preservar Outbox Pattern | 🔴 P0 | ✅ Implementado |
| MSG-002 | Preservar publicação desacoplada do RabbitMQ | 🟠 P1 | ✅ Implementado |
| MSG-003 | Preservar controle de lease do Outbox Dispatcher | 🟠 P1 | ✅ Implementado |
| MSG-004 | Testar processamento simultâneo por várias instâncias | 🔴 P0 | Pendente |
| MSG-005 | Validar comportamento após expiração de lease | 🟠 P1 | Pendente |
| MSG-006 | Testar reentrega da mesma mensagem | 🔴 P0 | Pendente |
| MSG-007 | Testar consumidor interrompido durante processamento | 🔴 P0 | Pendente |
| MSG-008 | Validar idempotência sob concorrência | 🔴 P0 | Pendente |
| MSG-009 | Validar índice único de MessageId | 🟠 P1 | Parcial |
| MSG-010 | Testar falha de persistência após envio SMTP | 🔴 P0 | Pendente |
| MSG-011 | Testar publicação de mensagem duplicada | 🟠 P1 | Pendente |
| MSG-012 | Validar retry SMTP | 🟠 P1 | Parcial |
| MSG-013 | Diferenciar falhas SMTP transitórias e permanentes | 🟠 P1 | Parcial |
| MSG-014 | Testar DLQ | 🔴 P0 | Pendente |
| MSG-015 | Criar procedimento de reprocessamento da DLQ | 🟠 P1 | Pendente |
| MSG-016 | Definir limite e política de mensagens problemáticas | 🟠 P1 | Pendente |
| MSG-017 | Testar indisponibilidade do RabbitMQ | 🟠 P1 | Pendente |
| MSG-018 | Testar recuperação automática de conexão | 🟠 P1 | Pendente |
| MSG-019 | Validar confirmação de publicação no broker | 🔴 P0 | Pendente |
| MSG-020 | Validar comportamento de ACK/NACK | 🔴 P0 | Pendente |
| MSG-021 | Testar payload inválido | 🟠 P1 | Pendente |
| MSG-022 | Testar limite de tamanho do payload | 🟠 P1 | Pendente |
| MSG-023 | Testar SMTP por tenant | 🔴 P0 | Pendente |
| MSG-024 | Validar isolamento de configurações SMTP | 🔴 P0 | Pendente |
| MSG-025 | Criar MessagingService.Tests | 🔴 P0 | Não implementado |
| MSG-026 | Criar testes de integração RabbitMQ + SQL Server | 🔴 P0 | Não implementado |
| MSG-027 | Implementar health checks próprios do Worker | 🟠 P1 | Pendente |
| MSG-028 | Implementar métricas de processamento | 🟠 P1 | Pendente |
| MSG-029 | Correlacionar mensagens por MessageId e TraceId | 🟠 P1 | Parcial |
| MSG-030 | Criar alertas para crescimento da DLQ | 🟠 P1 | Pendente |
| MSG-031 | Criar política de retenção NotificationLogs | 🟠 P1 | Pendente |
| MSG-032 | Definir condições seguras para escalar consumidores | 🟠 P1 | Pendente |

## Atenção: idempotência não significa exatamente uma entrega

Quero reforçar um ponto das análises anteriores.

O uso de MessageId único e NotificationLog é positivo.

Mas isso não comprova que um e-mail nunca será enviado duas vezes.

Existe uma janela importante:

1. O SMTP aceita a mensagem.
2. O Worker falha antes de persistir o sucesso.
3. O RabbitMQ reentrega a mensagem.
4. O sistema precisa decidir como tratar essa situação.
5. Esse cenário precisa ser testado e documentado.

Eu não classificaria a idempotência como completamente validada antes desses testes.

## I. Alta disponibilidade e escalabilidade

| ID | Recomendação | Prioridade | Status |
|------|--------------|------------|--------|
| HA-001 | Preservar Gateway com 2 réplicas | 🟠 P1 | Configurado |
| HA-002 | Validar disponibilidade real das réplicas Gateway | 🟠 P1 | Pendente |
| HA-003 | Planejar Identity com 2 réplicas | 🟠 P1 | Pendente |
| HA-004 | Criar stack de produção do Identity | 🟠 P1 | Pendente |
| HA-005 | Compartilhar Data Protection Keys entre réplicas | 🔴 P0 se houver escala | Pendente |
| HA-006 | Proteger key ring Data Protection em repouso | 🔴 P0 | Pendente |
| HA-007 | Separar migrations da inicialização das réplicas | 🟠 P1 | Pendente |
| HA-008 | Testar concorrência dos Refresh Tokens | 🔴 P0 | Pendente |
| HA-009 | Testar concorrência da Outbox | 🔴 P0 | Pendente |
| HA-010 | Validar resolução DNS/VIP do Identity | 🟠 P1 | Pendente |
| HA-011 | Testar falha de uma réplica | 🟠 P1 | Pendente |
| HA-012 | Testar recuperação do serviço | 🟠 P1 | Pendente |
| HA-013 | Testar deploy e rollback com múltiplas réplicas | 🟠 P1 | Pendente |
| HA-014 | Definir placement constraints e capacidade dos nós | 🟠 P1 | Pendente |
| HA-015 | Definir métricas para justificar escalabilidade | 🟡 P2 | Pendente |
| HA-016 | Avaliar escala do MessagingService | 🟡 P2 | Futuro |
| HA-017 | Avaliar HA de SQL Server e RabbitMQ | 🟠 P1 | Pendente |

## Minha recomendação

Não começaria simplesmente adicionando:

replicas: 2

ao Identity.

Primeiro resolveria:

1. Data Protection.
2. Migrations.
3. Testes de concorrência.
4. Estratégia de volumes.
5. Capacidade do banco.
6. Configuração de atualização e rollback.

Depois habilitaria o segundo replica set.

# J. Observabilidade e OpenTelemetry

O PROMPT 14 melhorou bastante esta área.

| ID | Recomendação | Prioridade | Status |
|------|--------------|------------|--------|
| OTEL-001 | OpenTelemetry opcional | 🟠 P1 | ✅ Implementado |
| OTEL-002 | Desabilitado por padrão em Development | 🟡 P2 | ✅ |
| OTEL-003 | Configuração independente por ambiente | 🟡 P2 | ✅ |
| OTEL-004 | Timeout de exportação explícito | 🟠 P1 | ✅ |
| OTEL-005 | Logs estruturados exportáveis | 🟠 P1 | ✅ |
| OTEL-006 | Preservar TenantId fora das métricas | 🟠 P1 | ✅ |
| OTEL-007 | Preservar correlação nos logs e traces | 🟠 P1 | ✅ |
| OTEL-008 | Testar Collector indisponível com observabilidade habilitada | 🟠 P1 | Pendente |
| OTEL-009 | Validar entrega end-to-end ao Collector | 🟠 P1 | Pendente |
| OTEL-010 | Definir estratégia de sampling | 🟡 P2 | Parcial |
| OTEL-011 | Definir retenção dos traces | 🟠 P1 | Pendente |
| OTEL-012 | Definir retenção dos logs | 🟠 P1 | Pendente |
| OTEL-013 | Proteger dados sensíveis na telemetria | 🔴 P0 | Validar |
| OTEL-014 | Implementar correlação entre Gateway, Identity e Messaging | 🟠 P1 | Parcial |
| OTEL-015 | Instrumentar IdentityService | 🟠 P1 | Pendente de auditoria |
| OTEL-016 | Instrumentar MessagingService | 🟠 P1 | Pendente |
| OTEL-017 | Criar métricas de Outbox e RabbitMQ | 🟠 P1 | Pendente |
| OTEL-018 | Criar métricas de erros 401/403/429/502/503 | 🟠 P1 | Pendente |
| OTEL-019 | Criar dashboard operacional | 🟡 P2 | Pendente |
| OTEL-020 | Configurar alertas operacionais | 🟠 P1 | Pendente |
| OTEL-021 | Definir stack Collector/Grafana/Prometheus | 🟡 P2 | Pendente |
| OTEL-022 | Monitorar uso de CPU, memória e filas | 🟠 P1 | Pendente |

# K. Rate Limiting e proteção contra abuso

A decisão anterior foi não implementar Redis imediatamente.

Eu manteria essa decisão, mas com verificações operacionais.

| ID | Recomendação | Prioridade | Status |
|------|--------------|------------|--------|
| RATE-001 | Preservar rate limiting local do Gateway | 🟠 P1 | ✅ |
| RATE-002 | Preservar rate limiting específico do login | 🟠 P1 | ✅ |
| RATE-003 | Documentar que os limites não são globais | 🟠 P1 | ✅ Parcial |
| RATE-004 | Validar IP real atrás do Traefik | 🔴 P0 | Pendente |
| RATE-005 | Testar múltiplos clientes atrás do mesmo proxy | 🟠 P1 | Pendente |
| RATE-006 | Avaliar rate limiting no Traefik | 🟠 P1 | Pendente |
| RATE-007 | Definir limites apropriados por endpoint | 🟠 P1 | Pendente |
| RATE-008 | Monitorar respostas 429 | 🟡 P2 | Pendente |
| RATE-009 | Avaliar quotas por usuário/tenant | 🟡 P2 | Futuro |
| RATE-010 | Reavaliar Redis quando houver requisito de quota global | 🔵 P3 | Adiado |
| RATE-011 | Avaliar proteção adicional contra DDoS | 🟠 P1 | Pendente |
| RATE-012 | Testar limites sob duas réplicas Gateway | 🟠 P1 | Pendente |

# L. Swagger, OpenAPI e documentação

Esse tema surgiu na nossa última conversa.

Atualmente, o Swagger do próprio Gateway é disponibilizado em Development, mas a documentação do Identity não está configurada para ser encaminhada pelo Gateway.

| ID | Recomendação | Prioridade | Status |
|------|--------------|------------|--------|
| API-001 | Auditar Swagger próprio do Gateway | 🟡 P2 | Parcial |
| API-002 | Auditar Swagger/OpenAPI do Identity | 🟠 P1 | Pendente |
| API-003 | Definir estratégia centralizada de documentação | 🟡 P2 | Pendente |
| API-004 | Avaliar exposição segura do Swagger pelo Gateway | 🟡 P2 | Pendente |
| API-005 | Restringir Swagger em produção | 🟠 P1 | Parcial |
| API-006 | Definir acesso ao Swagger em Staging | 🟡 P2 | Pendente |
| API-007 | Criar documentação OpenAPI compatível com as rotas YARP | 🟡 P2 | Pendente |
| API-008 | Verificar autenticação Bearer no Swagger | 🟡 P2 | Pendente |
| API-009 | Validar execução dos endpoints documentados pelo Gateway | 🟠 P1 | Pendente |
| API-010 | Definir versionamento das APIs | 🟡 P2 | Pendente |
| API-011 | Revisar convenções de respostas de erro | 🟡 P2 | Parcial |
| API-012 | Adicionar novos microsserviços à documentação conforme surgirem | 🔵 P3 | Futuro |

## Minha preferência

Em Development, permitir documentação centralizada.

Em Staging, acesso restrito.

Em Production, manter documentação administrativa protegida ou desabilitada, conforme a necessidade operacional.

# M. Qualidade de código, testes e engenharia

Aqui está uma das principais oportunidades de evolução.

| ID |Recomendação | Prioridade | Status |
|--------|------------------|------------|----------|
| QA-001 | Corrigir teste de integração Identity com seed duplicado | 🟠 P1 | Pendente |
| QA-002 | Criar suíte MessagingService.Tests | 🔴 P0 | Pendente |
| QA-003 | Implementar testes reais com SQL Server | 🔴 P0 | Pendente |
| QA-004 | Implementar testes reais com RabbitMQ | 🔴 P0 | Pendente |
| QA-005 | Criar testes cross-tenant | 🔴 P0 | Pendente |
| QA-006 | Criar testes de falha e recuperação | 🟠 P1 | Pendente |
| QA-007 | Criar testes de concorrência | 🟠 P1 | Pendente |
| QA-008 | Criar testes de deploy e configuração | 🟠 P1 | Pendente |
| QA-009 | Criar testes Traefik → Gateway → Identity | 🟠 P1 | Pendente |
| QA-010 | Criar pipeline CI para todas as solutions | 🟠 P1 | Pendente |
| QA-011 | Executar build automatizado nos PRs | 🟠 P1 | Pendente |
| QA-012 | Executar testes automatizados nos PRs | 🟠 P1 | Pendente |
| QA-013 | Medir cobertura de testes | 🟠 P1 | Parcial |
| QA-014 | Definir critérios mínimos de cobertura | 🟡 P2 | Parcial |
| QA-015 | Adicionar análise estática | 🟠 P1 | Pendente |
| QA-016 | Adicionar análise de vulnerabilidades NuGet | 🟠 P1 | Pendente |
| QA-017 | Adicionar análise de imagens Docker | 🟠 P1 | Pendente |
| QA-018 | Criar checklist de revisão de código | 🟡 P2 | Pendente |
| QA-019 | Padronizar logs e tratamento de exceções | 🟠 P1 | Parcial |
| QA-020 | Revisar warnings de compilação | 🟡 P2 | Pendente |
| QA-021 | Corrigir warning de API obsoleta IncludeScopes | 🟡 P2 | Pendente |
| QA-022 | Criar testes de contratos entre serviços | 🟠 P1 | Pendente |
| QA-023 | Criar testes básicos de carga | 🟠 P1 | Pendente |
| QA-024 | Criar baseline de desempenho | 🟡 P2 | Pendente |
| QA-025 | Definir SLOs para componentes críticos | 🟡 P2 | Pendente |
| QA-026 | Criar documentação de arquitetura atualizada | 🟡 P2 | Parcial |
| QA-027 | Registrar decisões em ADRs | 🟡 P2 | Parcial |
| QA-028 | Verificar compatibilidade e suporte das versões de dependências | 🟠 P1 | Pendente |
| QA-029 | Definir política de atualização de dependências |🟡 P2 |Pendente |
| QA-030 | Executar testes de regressão após cada prompt | 🟠 P1 | Processo recomendado |

# PARTE 4. ORDEM RECOMENDADA DE EXECUÇÃO NO COPILOT

Não recomendo entregar esse roadmap inteiro ao Copilot de uma vez.

O melhor é executar auditorias e correções pequenas, cada uma com um objetivo e critérios de encerramento.

Minha ordem seria:

| Ordem | Prompt sugerido | Prioridade |
|-------|------------------|------------|
| 1 | PROMPT 15.3: Finalização da auditoria de rotas YARP | 🔴 P0 |
| 2 | PROMPT 16: AuthorizationPolicy e matriz real de permissões | 🔴 P0 |
| 3 | PROMPT 18: Encerramento definitivo da auditoria Multi-Tenancy | 🔴 P0 |
| 4 | PROMPT 19: Testes de isolamento Cross-Tenant | 🔴 P0 |
| 5 | PROMPT 20: SQL TLS, credenciais e migrations | 🔴 P0 |
| 6 | PROMPT 21: MessagingService.Tests e resiliência | 🔴 P0 |
| 7 | PROMPT 17: Docker Compose, Swarm e infraestrutura | 🟠 P1 |
| 8 | PROMPT 22: Implementação do Traefik e HTTPS | 🔴 P0 |
| 9 | PROMPT 23: Forwarded Headers, IP real e Rate Limiting | 🔴 P0 |
| 10 | PROMPT 24: Segurança de redes e Docker Secrets | 🔴 P0 |
| 11 | PROMPT 25: Backups e recuperação de dados | 🔴 P0 |
| 12 | PROMPT 26: Retenção Outbox e NotificationLogs | 🟠 P1 |
| 13 | PROMPT 27: Alta disponibilidade do IdentityService | 🟠 P1 |
| 14 | PROMPT 28: Validação operacional de Health Checks | 🟠 P1 |
| 15 | PROMPT 29: Observabilidade distribuída | 🟠 P1 |
| 16 | PROMPT 30: Swagger/OpenAPI centralizado | 🟡 P2 |
| 17 | PROMPT 31: CI/CD e qualidade contínua | 🟠 P1 |
| 18 | PROMPT 32: Testes de carga e desempenho | 🟠 P1 |
| 19 | PROMPT 33: Auditoria final de produção | 🔴 P0|

A numeração a partir do PROMPT 18 é uma proposta minha, para organizar o trabalho futuro.

Podemos alterar a ordem quando uma auditoria revelar dependências adicionais.

# PARTE 5. PROMPT 16 REORGANIZADO

Eu mudaria o objetivo original.

A afirmação de que todas as rotas YARP estão sem AuthorizationPolicy não corresponde aos arquivos mais recentes que analisamos.

O foco deve ser verificar a autorização efetiva e a compatibilidade entre Gateway e Identity, não implementar novamente o que já existe.

Segue uma versão pronta para você utilizar.

```
Rascunho

PROMPT 16 - Auditoria Definitiva de AuthorizationPolicy, Rotas YARP e Segurança em Profundidade
Contexto
Este projeto pertence à solução Microsservicos_SaaS, composta atualmente por GatewayYarp, IdentityService, MessagingService, SQL Server e RabbitMQ.
O Gateway utiliza YARP, autenticando tokens JWT RS256 e aplicando políticas de autorização.
Auditorias anteriores já implementaram:
Validação de assinatura RS256.
Validação de Issuer e Audience.
Validação de expiração e claims obrigatórias.
FallbackPolicy exigindo autenticação.
Políticas específicas do Gateway.
Proteção das rotas administrativas.
Propagação segura do TenantId.
Proteção contra spoofing de headers.
Testes de autenticação e autorização.
O PROMPT 15 também revisou rotas e destinos YARP.
Portanto, não presuma que as rotas estão desprotegidas.
Objetivo principal
Auditar a autorização efetivamente aplicada em todas as rotas do Gateway e verificar sua compatibilidade com as políticas existentes no IdentityService.
A arquitetura deve seguir os princípios:
Secure by Default.
Defense in Depth.
Least Privilege.
Tenant Isolation.
Fail Closed.
Etapa 1: levantamento das rotas
Identifique todas as rotas efetivamente configuradas no YARP.
Para cada rota, informe:
RouteId.
ClusterId.
Destination.
Caminho.
Métodos HTTP aceitos.
AuthorizationPolicy.
AuthenticationScheme.
Roles permitidas.
Claims obrigatórias.
Possibilidade de acesso anônimo.
Política efetivamente aplicada.
Endpoint correspondente no IdentityService.
Considere todas as configurações de ambiente.
Etapa 2: comparação com IdentityService
Inspecione os controllers, endpoints e políticas de autorização do IdentityService.
Compare cada endpoint com as políticas aplicadas pelo Gateway.
Verifique especialmente:
AdminPolicy.
TenancyAdmin.
PermitirTrocaSenha.
GatewayAuthenticated.
GatewayPasswordChange.
GatewayTenancyAdmin.
Identifique situações em que o Gateway possua uma política mais restritiva ou mais permissiva que o Identity.
Não altere políticas sem compreender os requisitos funcionais do endpoint.
Etapa 3: rotas anônimas
Identifique as rotas que realmente precisam de acesso anônimo.
Considere inicialmente:
/Auth/login.
/Auth/refresh.
Endpoints de health necessários para monitoramento.
Verifique se existem outros endpoints legitimamente anônimos.
Não adicione /Auth/refresh-token sem confirmar que esse caminho existe na versão atual.
Swagger deve ser tratado conforme o ambiente, sem exposição administrativa desnecessária.
Etapa 4: auditoria de segurança
Validar:
JWT ausente.
JWT inválido.
JWT expirado.
Assinatura inválida.
Issuer inválido.
Audience inválida.
Claims ausentes.
TenantId inválido.
Role insuficiente.
Usuário inativo.
Tenancy inativa.
Tentativa de acesso administrativo indevido.
Tentativa de acesso cross-tenant.
Tentativa de acessar endpoint interno pelo Gateway.
Rotas desconhecidas ou não configuradas.
Verifique se requisições rejeitadas no Gateway realmente deixam de alcançar o IdentityService.
Etapa 5: Defense in Depth
Preserve todas as validações existentes no IdentityService.
O Gateway representa a primeira camada de segurança, não a única.
Não remova controles do Identity por existirem controles equivalentes no Gateway.
Considere também a limitação da validação de TokenVersion atual no Gateway.
Etapa 6: testes
Crie apenas os testes ausentes.
Priorize testes de integração que comprovem:
401 para ausência ou invalidade de autenticação.
403 para autenticação válida sem autorização suficiente.
Encaminhamento de requisições realmente autorizadas.
Bloqueio de requisições administrativas inadequadas.
Compatibilidade entre todas as rotas e endpoints reais.
Ausência de encaminhamento de requisições rejeitadas.
Separação entre autorização e isolamento por tenant.
Não modifique requisitos funcionais apenas para fazer testes passarem.
Etapa 7: validação
Execute:
Build da solution GatewayYarp.
Testes unitários.
Testes de integração.
Testes de regressão existentes.
Preserve as implementações anteriores relacionadas a observabilidade, health checks, JWT, rate limiting e tenant propagation.
Entregáveis
Apresente:
Matriz completa de rotas e permissões.
Vulnerabilidades confirmadas.
Riscos potenciais não confirmados.
Classificação por severidade.
Arquivos alterados.
Explicação de cada alteração.
Testes executados e resultados.
Riscos remanescentes.
Recomendações para o roadmap.
Não implemente funcionalidades adicionais que não sejam necessárias para corrigir os achados confirmados.
Se nenhuma vulnerabilidade for encontrada, registre explicitamente que a implementação atual está adequada e não realize alterações desnecessárias.
```

# PARTE 6. PROMPT 17 REORGANIZADO

Aqui eu faria uma mudança importante.

O prompt original está bom, mas amplo demais.

Além disso, já decidimos:

- Docker Swarm para produção.
- Traefik como proxy de borda.
- Redes overlay criptografadas.
- Secrets externos.
- Gateway e Identity em redes específicas.

O Copilot precisa conhecer essas decisões para não sugerir outra arquitetura sem motivo.

```
Rascunho

PROMPT 17 - Auditoria Definitiva de Docker Compose, Docker Swarm e Infraestrutura de Containers
Contexto arquitetural
Este projeto pertence à solução Microsservicos_SaaS.
A arquitetura utiliza atualmente:
GatewayYarp.
IdentityService.
MessagingService.
SQL Server.
RabbitMQ.
Docker Compose.
Docker Swarm.
Docker Secrets.
Redes externas.
Decisões arquiteturais já tomadas:
Docker Swarm será utilizado na produção.
Traefik será o reverse proxy de borda.
TLS/HTTPS externo será terminado no Traefik.
A rede infra_net já existe.
A rede gateway_identity_net já existe.
As duas redes foram configuradas com --opt encrypted.
A criação dessas redes foi incorporada ao script 2-Criar-Infrastructure-Base.ps1.
O Gateway não deve ficar diretamente exposto em produção.
O IdentityService não deve ficar diretamente exposto à internet.
Os serviços devem utilizar Docker Secrets para valores sensíveis.
Não substitua nenhuma dessas decisões sem identificar um problema técnico comprovado.
Objetivo
Auditar a infraestrutura efetivamente implementada e garantir uma experiência de desenvolvimento previsível, implantação segura em Docker Swarm e recuperação operacional confiável.
Etapa 1: inventário completo
Localize todos os:
Dockerfiles.
Arquivos Compose.
Arquivos Stack.
Arquivos de ambiente.
Scripts PowerShell.
Scripts de provisionamento.
Scripts de inicialização.
Scripts de cleanup.
Docker Secrets.
Volumes.
Networks.
Configurações de serviço.
Identifique os recursos utilizados por cada aplicação.
Etapa 2: Docker Compose versus Docker Swarm
Determine se a solução pode ser executada integralmente usando apenas Docker Compose.
Identifique dependências de:
Docker Swarm ativo.
Docker Secrets externos.
Overlay networks.
docker stack deploy.
Recursos deploy.
Placement constraints.
Service discovery.
Diferencie desenvolvimento local independente de Swarm e Compose utilizando recursos previamente criados pelo Swarm.
Não declare compatibilidade que não tenha sido validada.
Etapa 3: redes e comunicação
Verifique todas as conexões necessárias:
GatewayYarp para IdentityService.
MessagingService para IdentityService.
MessagingService para RabbitMQ.
IdentityService para RabbitMQ.
IdentityService para SQL Server.
MessagingService para SQL Server.
Futuro Traefik para GatewayYarp.
Confirme DNS interno, aliases, portas e isolamento.
Verifique se as redes infra_net e gateway_identity_net estão sendo utilizadas conforme a arquitetura.
Valide --opt encrypted nas redes apropriadas.
Etapa 4: Docker Secrets
Crie uma matriz dos secrets existentes.
Para cada secret, informe:
Nome.
Serviço consumidor.
Script responsável pela criação.
Forma de leitura.
Obrigatoriedade.
Validação aplicada.
Comportamento quando ausente.
Estratégia de rotação.
Verifique especialmente as chaves JWT e as credenciais SQL Server, RabbitMQ e SMTP.
Nenhuma chave privada JWT deve ser disponibilizada ao GatewayYarp.
Etapa 5: variáveis de ambiente
Monte um inventário de todas as variáveis de ambiente.
Identifique:
Obrigatórias.
Opcionais.
Valores padrão.
Inconsistências.
Duplicações.
Variáveis não utilizadas.
Valores destinados exclusivamente a desenvolvimento.
Valores inadequados para produção.
Etapa 6: volumes e persistência
Audite os volumes persistentes de:
SQL Server.
RabbitMQ.
Data Protection Keys.
Outros dados operacionais.
Identifique riscos de perda de dados ao reiniciar, atualizar ou mover serviços entre nós.
Verifique o comportamento dos scripts de cleanup.
Nenhum script destinado ao ambiente local deve excluir dados de produção acidentalmente.
Etapa 7: imagens e deploy
Audite:
Build das imagens.
Versionamento.
Registry.
Tags.
Dependências.
Sequência de implantação.
Restart policies.
Update policies.
Rollback policies.
Limites de recursos.
Placement constraints.
Verifique a estratégia de migrations do IdentityService e MessagingService.
Não execute migrations concorrentes de forma indiscriminada em múltiplas réplicas.
Etapa 8: health checks
Revise a separação entre liveness e readiness definida nas auditorias anteriores.
A disponibilidade do IdentityService não deve ser confundida com falha do processo GatewayYarp.
Verifique especificamente as alterações realizadas no PROMPT 15.
Documente o comportamento dos healthchecks no Docker Compose e Docker Swarm.
Não presuma que Docker, Swarm e Kubernetes tratam healthchecks de maneira idêntica.
Etapa 9: preparação para Traefik
Não implemente Traefik nesta auditoria.
Apenas identifique os requisitos técnicos necessários para sua implantação posterior:
Redes.
Portas.
DNS.
Certificados TLS.
Configurações do Gateway.
Headers encaminhados.
Isolamento do acesso externo.
Integração com Docker Swarm.
Segurança de acesso à API Docker.
Apresente as dependências para a futura implementação.
Etapa 10: novo desenvolvedor
Simule um setup limpo do projeto.
Verifique:
Clonagem do repositório.
Provisionamento das redes.
Criação dos secrets.
Inicialização da infraestrutura.
Inicialização dos microsserviços.
Verificação dos health checks.
Execução dos testes.
Diagnóstico de erros comuns.
Documente todos os requisitos necessários.
Etapa 11: testes de falha
Valide, quando o ambiente permitir:
Secret ausente.
Rede ausente.
Serviço indisponível.
Falha de DNS.
SQL Server indisponível.
RabbitMQ indisponível.
IdentityService indisponível.
Reinicialização de container.
Falha durante atualização.
Recuperação após reinicialização.
Não considere uma validação sintática do YAML equivalente a um teste real de implantação.
Etapa 12: entregáveis
Apresente:
Inventário da infraestrutura.
Matriz dos serviços.
Matriz de secrets.
Matriz de redes.
Matriz de variáveis de ambiente.
Diferenças entre Compose e Swarm.
Problemas confirmados.
Riscos potenciais.
Classificação por severidade.
Arquivos alterados.
Testes executados.
Limitações de validação.
Guia de desenvolvimento local.
Guia Docker Compose.
Guia Docker Swarm.
Guia de produção.
Checklist para implantação futura do Traefik.
Preserve todas as decisões arquiteturais já tomadas.
Implemente apenas correções necessárias e comprovadas.
Não introduza Redis, Kubernetes, Consul ou outras tecnologias sem requisito técnico claro.
Não altere regras de negócio, autenticação JWT, políticas de autorização ou isolamento multi-tenant fora do escopo desta auditoria.
```
# PARTE 7. PROMPT 15.3 QUE EU EXECUTARIA PRIMEIRO

Antes do 16, recomendo um prompt muito menor.

A sessão do PROMPT 15 terminou por falta de créditos e deixou pontos sem fechamento.

O 15.3 deve solicitar exclusivamente:

1. Inspecionar o estado atual do PROMPT 15.
2. Confirmar quais alterações foram realmente salvas.
3. Reavaliar os Docker healthchecks alterados para readiness.
4. Restaurar a separação pretendida entre liveness e readiness.
5. Criar teste direto de validação de destino YARP.
6. Validar a matriz de rotas sem alterar políticas de autorização.
7. Executar os testes Gateway.
8. Entregar a conclusão da auditoria interrompida.
Não precisa retrabalhar todo o roteamento.

# PARTE 8. CRITÉRIOS DE ACEITE PARA OS PRÓXIMOS PROMPTS

Este é um conjunto de regras que recomendo aplicar a todos os trabalhos do Copilot.

## 1. Auditoria antes de implementação

Nenhuma alteração deve ocorrer antes de verificar a implementação atual.

## 2. Evidência obrigatória

Todo problema apresentado deve indicar:

- Arquivo.
- Método ou configuração.
- Comportamento observado.
- Impacto.
- Severidade.

## 3. Não implementar complexidade desnecessária
Se não existe requisito, não adicionar tecnologias novas apenas por preferência arquitetural.

## 4. Preservar decisões anteriores
O Copilot deve verificar se uma correção afeta decisões tomadas em auditorias anteriores.

Esse ponto é particularmente importante depois da regressão de Health Checks no PROMPT 15.

## 5. Testes de regressão
Toda correção precisa incluir testes quando aplicável.

## 6. Testes reais de infraestrutura

Separar claramente:

- Testes unitários.
- Testes de integração.
- Testes em containers.
- Testes operacionais.
- Validação de configuração.

## 7. Entrega objetiva

Ao final de cada prompt, exigir:

- Problemas encontrados.
- Alterações realizadas.
- Arquivos alterados.
- Testes executados.
- Resultados.
- Riscos remanescentes.
- Recomendações futuras.

## 8. Não considerar compilação como garantia de funcionamento

O projeto compilar não significa que:

- O banco está seguro.
- O tenant está isolado.
- O RabbitMQ é resiliente.
- O Traefik está configurado corretamente.
- O deploy é recuperável.

# PARTE 9. O QUE NÃO RECOMENDO FAZER AGORA

Também precisamos saber o que não implementar.

| Tecnologia ou melhoria | Decisão |
|-------------------------|---------|
| Redis para rate limiting distribuído | Adiar |
| Consul para descoberta de serviços | Não necessário agora |
| Kubernetes | Não adotar agora |
| Múltiplos destinos estáticos YARP para Identity no Swarm | Não necessário inicialmente |
| Quotas globais complexas por tenant | Adiar até existir requisito |
| Logout global | Funcionalidade futura |
| Escalar Messaging sem testes concorrentes | Não fazer |
| Escalar Identity sem Data Protection compartilhado | Não fazer |
| Expor Swagger administrativo publicamente | Não fazer |
| Adicionar Global Query Filters indiscriminadamente | Não fazer |
| Adicionar novas camadas/projetos sem responsabilidade concreta | Evitar |
| Implementar Traefik sem revisar redes, headers e TLS | Não fazer |

# PARTE 10. PLANO DE EXECUÇÃO POR FASE

Para transformar o roadmap em um plano realmente utilizável, eu dividiria em seis fases.

## FASE 1. Segurança e isolamento

Objetivo: eliminar riscos relacionados a autenticação, autorização e dados entre tenants.

Executar:

1. PROMPT 15.3.
2. PROMPT 16.
3. PROMPT 18.
4. PROMPT 19.

Critério de conclusão:

- Nenhum acesso cross-tenant indevido confirmado.
- Matriz de autorização validada.
- JWT e políticas consistentes.
- Testes de segurança aprovados.

## FASE 2. Dados e mensageria

Objetivo: garantir consistência, segurança e recuperação dos dados.

Executar:

5. PROMPT 20.
6. PROMPT 21.
7. PROMPT 25.
8. PROMPT 26.

Critério de conclusão:

- SQL com TLS validado.
- Contas de privilégio mínimo.
- Migrations controladas.
- Backup e restauração testados.
- Messaging com testes de integração.
- Reentrega e idempotência validadas.
- Retenção de dados configurada.

## FASE 3. Infraestrutura e borda

Objetivo: criar uma infraestrutura segura e reproduzível.

Executar:

9. PROMPT 17.
10. PROMPT 22.
11. PROMPT 23.
12. PROMPT 24.

Critério de conclusão:

- Docker Compose e Swarm documentados.
- Secrets auditados.
- Redes validadas.
- Traefik funcionando.
- HTTPS configurado.
- Nenhum endpoint interno exposto indevidamente.
- Forwarded Headers seguros.
- Rate limiting validado atrás do Traefik.

## FASE 4. Alta disponibilidade e operação

Objetivo: aumentar a tolerância a falhas.

Executar:

13. PROMPT 27.
14. PROMPT 28.
15. PROMPT 29.

Critério de conclusão:

- Estratégia de HA validada.
- Data Protection compartilhado.
- Health Checks coerentes.
- Observabilidade distribuída funcionando.
- Falhas de dependências testadas.
- Procedimentos de recuperação documentados.

## FASE 5. Qualidade e documentação

Objetivo: facilitar manutenção e evolução.

Executar:

16. PROMPT 30.
17. PROMPT 31.
18. PROMPT 32.

Critério de conclusão:

- Documentação API organizada.
- CI/CD executando builds e testes.
- Análise estática e de dependências.
- Cobertura medida.
- Testes de desempenho executados.
- Baseline de desempenho documentada.

## FASE 6. Auditoria final de produção

Executar:

19. PROMPT 33.

Este deve ser o último grande prompt antes do primeiro deploy de produção.

Ele deverá validar a arquitetura completa:

- Segurança de borda.
- Isolamento multi-tenant.
- Autenticação e autorização.
- Persistência.
- Mensageria.
- Resiliência.
- Escalabilidade.
- Observabilidade.
- Recuperação de desastres.
- Deploy e rollback.
- Testes de regressão.
- Segurança dos containers.
- Segurança dos Secrets.
- Segurança das redes.
- Documentação operacional.

## PARTE 11. RESUMO EXECUTIVO FINAL

O projeto já possui algumas fundações boas:

✅ GatewayYarp

✅ IdentityService

✅ MessagingService

✅ JWT RS256

✅ Refresh Token Rotation

✅ Outbox Pattern

✅ RabbitMQ

✅ DLQ

✅ Health Checks separados no código

✅ Observabilidade opcional

✅ Redes overlay criptografadas

✅ Tenancy Master real

✅ Testes automatizados do Gateway

Mas ainda não considero o projeto pronto para produção.

Principalmente porque existem pendências de validação e implementação em áreas sensíveis.

## Os 10 itens que eu mais priorizaria

| Ranking | Trabalho |
|---------|----------|
| 1       | Concluir isolamento Multi-Tenancy |
| 2       | Validar as AuthorizationPolicies |
| 3       | Corrigir regressão dos Health Checks |
| 4       | Implementar TLS e menor privilégio no SQL Server |
| 5       | Criar testes reais do MessagingService |
| 6       | Implementar Traefik com HTTPS e segurança de borda |
| 7       | Auditar Docker Secrets, redes e deploy |
| 8       | Implementar backup e testar restauração |
| 9       | Validar idempotência e concorrência |
| 10      | Criar CI/CD com testes e análise de segurança |

# Minha recomendação definitiva

Eu seguiria a sequência:

15.3 → 16 → Multi-Tenancy → SQL → Messaging → Docker/Swarm → Traefik → Alta Disponibilidade → Observabilidade → Qualidade → Auditoria Final.

Dessa forma, você corrige primeiro os riscos que podem comprometer dados e segurança; depois consolida a infraestrutura; por último, adiciona escalabilidade e melhorias operacionais.

O resultado que buscamos não é simplesmente um projeto que funciona.

É uma arquitetura SaaS segura, testável, observável, recuperável, com desempenho mensurável e preparada para evoluir sem acumular complexidade desnecessária.

## Fontes técnicas de referência
- [Microsoft: autenticação e autorização no YARP](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/authn-authz?view=aspnetcore-11.0)
- [Microsoft: Health Checks no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-11.0)
- [Microsoft: implantação de migrations no EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)
- [Docker: segurança e criptografia de redes overlay](https://docs.docker.com/engine/network/drivers/overlay/)

A primeira ação concreta do nosso novo roadmap deve ser o PROMPT 15.3, porque precisamos finalizar a auditoria interrompida antes de permitir que o PROMPT 16 altere novamente o GatewayYarp.

As duas reformulações mantêm essa sequência: o 16 verifica autorização efetiva, e o 17 verifica a infraestrutura existente e prepara o terreno para Traefik, sem reconstruir o que já foi feito.