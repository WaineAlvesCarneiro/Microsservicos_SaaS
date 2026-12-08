# Fase 6 - Estratégia Completa de Testes

## Objetivo

Implementar uma estratégia de testes compatível com uma solução SaaS Multi-Tenant em produção.

Todos os testes devem seguir as decisões arquiteturais aprovadas em:

- 01-decisao-tecnologica.md
- 02-estrutura-solution.md
- 03-seguranca-multi-tenancy.md
- 04-implementacao.md
- 05-deploy-docker.md

---

# Requisitos Gerais

A cobertura deve validar:

- Segurança
- Multi-Tenancy
- Roteamento
- Middleware
- Observabilidade
- Integração

A solução deve ser preparada para CI/CD.

---

# Fase 6.1 - Projeto de Testes

Criar:

```text
GatewayYarp.Tests
```

Definir:

- Estrutura de diretórios
- Dependências
- Convenções

Entregar:

estrutura completa.

Parar ao final da etapa.

---

# Fase 6.2 - Testes Unitários

Implementar testes para:

- Options
- Configurações
- Security Headers
- Rate Limiting
- CorrelationId
- Helpers
- Validadores

Cobertura mínima:

80%

Entregar:

código completo.

Parar ao final da etapa.

---

# Fase 6.3 - Testes de Middleware

Implementar testes para:

- CorrelationIdMiddleware
- ExceptionHandlingMiddleware
- SecurityHeadersMiddleware
- TenantMiddleware

Validar:

- comportamento esperado
- cenários de erro
- cenários extremos

Entregar:

código completo.

Parar ao final da etapa.

---

# Fase 6.4 - Testes de Autenticação (RS256)

Gerar chaves RSA efêmeras para os testes; não reutilizar secrets ou chaves privadas de desenvolvimento/produção.

Validar:

- token RS256 válido assinado com a chave privada de teste e aceito pela chave pública correspondente;
- token expirado e `nbf` futuro;
- issuer ou audience inválidos;
- assinatura inválida ou token assinado por outra chave;
- token sem assinatura (`alg=none`);
- token HS256 e qualquer algoritmo diferente de RS256 rejeitados;
- `sub`, `jti`, `tenant_id`, `role` e `token_version` ausentes ou inválidos;
- inicialização com chave pública ausente, vazia, inválida ou incompatível;
- garantia de que o Gateway e microsserviços validadores não exigem nem carregam a chave privada.

Validar comportamento HTTP:

- 401 para token ausente/inválido;
- 403 para identidade autenticada sem autorização/policy necessária.

Entregar:

- testes unitários e de integração para o contrato RS256;
- código completo.

Parar ao final da etapa.

---

# Fase 6.5 - Testes de Autorização

Validar:

- roles
- claims
- policies

Testar:

- acesso permitido
- acesso negado

Entregar:

implementação completa.

Parar ao final da etapa.

---

# Fase 6.6 - Testes Multi-Tenant

Validar:

- propagação do TenantId
- TenantId ausente
- TenantId inválido
- Tenant Escalation

Criar testes que garantam:

- isolamento entre tenants
- impossibilidade de acesso cruzado

Entregar:

implementação completa.

Parar ao final da etapa.

---

# Fase 6.7 - Testes de Integração

Utilizar:

```text
WebApplicationFactory<Program>
```

Implementar:

- Gateway → Identity
- Gateway → futuramente Condomínio

Validar:

- roteamento
- autenticação
- autorização
- headers

Entregar:

implementação completa.

Parar ao final da etapa.

---

# Fase 6.8 - Testes de Rate Limiting

Validar:

- limite por IP
- limite por tenant
- limite por usuário

Validar:

- 429 Too Many Requests

Entregar:

implementação completa.

Parar ao final da etapa.

---

# Fase 6.9 - Testes de Health Checks

Validar:

- liveness
- readiness

Simular:

- serviço saudável
- serviço indisponível

Entregar:

implementação completa.

Parar ao final da etapa.

---

# Fase 6.10 - Testes de Segurança

Validar:

- Security Headers
- CSP
- Forwarded Headers
- Request Limits

Garantir conformidade com:

- OWASP API Security Top 10
- OWASP ASVS

Entregar:

implementação completa.

Parar ao final da etapa.

---

# Fase 6.11 - Cobertura e Qualidade

Gerar:

- estratégia de cobertura
- métricas
- critérios de qualidade

Definir:

- cobertura mínima
- testes obrigatórios para PR
- testes obrigatórios para release

Entregar:

guia completo de qualidade.

Parar ao final da etapa.

---

# Fase 6.12 - Revisão Final

Verificar:

- Segurança
- Multi-Tenancy
- Observabilidade
- Docker
- Docker Swarm

Validar se a solução de testes está preparada para:

- Desenvolvimento
- Homologação
- Produção

Gerar relatório final.

Parar ao final da fase.