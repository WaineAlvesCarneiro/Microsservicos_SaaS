# Fase 4 - Implementação da Solution GatewayYarp

A decisão sobre JWT já foi aprovada e está registrada em `07-evolucao-jwt-assimetrico.md`: utilizar RS256 desde a primeira implementação, sem uma etapa intermediária em HS256. Esta decisão é obrigatória para o Gateway, IdentityService e todos os microsserviços que validam tokens.

A implementação deve, portanto, coordenar desde o início:

- assinatura de tokens pelo IdentityService com chave privada RSA;
- validação pelo Gateway e microsserviços com chave pública RSA;
- configuração e distribuição das chaves por ambiente e Docker Secrets;
- contrato de claims compartilhado;
- testes de emissão, validação, autorização e rejeição de algoritmos não permitidos;
- atualização da documentação operacional.

Não introduzir `Jwt:Key` compartilhada, validação HS256 temporária ou fallback entre HS256 e RS256. A chave privada nunca deve ser distribuída aos validadores.

A implementação do IdentityService e do Gateway deve permanecer exclusivamente em RS256. Não considerar o ADR atendido se qualquer emissor ou validador aceitar HS256 ou outro algoritmo.

## Objetivo

Implementar a solução GatewayYarp definida nas fases anteriores, respeitando integralmente:

- Decisão tecnológica aprovada.
- Estrutura da Solution aprovada.
- Requisitos de segurança aprovados.
- Estratégia de Multi-Tenancy aprovada.
- Estratégia de observabilidade aprovada.

IMPORTANTE:

Antes de gerar qualquer código, releia:

- 01-decisao-tecnologica.md
- 02-estrutura-solution.md
- 03-seguranca-multi-tenancy.md

Todas as decisões registradas nesses documentos são obrigatórias e não podem ser alteradas sem justificativa técnica explícita.

---

## Fase 4.1 - Criação da Solution

Criar a estrutura completa da solution:

```text
GatewayYarp/
│
├── GatewayYarp.slnx
│
├── GatewayYarp.API
│
├── GatewayYarp.Infrastructure
│
├── GatewayYarp.Shared
│
└── GatewayYarp.Tests
```

Gerar:

- Todos os arquivos .csproj.
- Referências entre projetos.
- Pacotes NuGet necessários.
- Directory.Build.props.
- Estrutura completa de diretórios.

Entregar:

- Árvore completa da solução.
- Conteúdo completo dos .csproj.
- Justificativa de cada dependência.

Parar ao final da fase.

---

## Fase 4.2 - Bootstrap da API

Esta fase prepara configuração, DI e opções usadas pela aplicação. A implementação de Authentication/JwtBearer está detalhada na Fase 4.3 abaixo.

Implementar:

- Program.cs.
- Configuração base da aplicação.
- Configuração de ambientes.
- Dependency Injection.
- Configuration binding.
- Swagger.
- Health Checks.

Requisitos:

- .NET 11.
- Development.
- Production.
- Docker.
- Docker Swarm.

Entregar arquivos completos.

Parar ao final da fase.

---

## Fase 4.3 - Autenticação e Autorização (RS256)

Implementar o contrato assimétrico aprovado no ADR 07 desde o primeiro fluxo funcional de autenticação:

- IdentityService assina access tokens com uma chave privada RSA e `RS256`.
- Gateway e cada microsserviço validam tokens exclusivamente com a chave pública correspondente; nenhum validador recebe ou consegue derivar a chave privada.
- Configurar o emissor e os validadores de forma coordenada, incluindo issuer, audience, algoritmo permitido e contrato de claims.
- Carregar chaves por configuração de caminho de arquivo (por exemplo, `Jwt:PrivateKeyFile` somente no IdentityService e `Jwt:PublicKeyFile` nos validadores), usando User Secrets no desenvolvimento e Docker Secrets nos ambientes containerizados. O conteúdo PEM não pode ficar em appsettings, variáveis de ambiente em texto claro, logs ou repositório.
- Falhar explicitamente na inicialização se a chave necessária estiver ausente, vazia, inválida ou incompatível; não usar fallback para HS256.
- Mapear o contrato canônico de claims definido no ADR 07 para as policies e o contexto de tenant, sem confiar em headers de tenant enviados pelo cliente.
- Manter o fluxo de refresh token opaco, aleatório, revogável e persistido pelo IdentityService; não transformá-lo em JWT.

Requisitos obrigatórios para Gateway e microsserviços:

- validar assinatura, issuer, audience, `exp` e `nbf`;
- permitir somente `RS256` (`ValidAlgorithms`), exigir tokens assinados e rejeitar `alg=none`, HS256 e qualquer algoritmo diferente;
- usar clock skew zero ou o menor valor operacionalmente justificado;
- negar tokens expirados, malformados, com assinatura/chave incompatível ou claims obrigatórias ausentes/inválidas;
- não acessar o banco do Identity para validar assinatura, nem emitir ou renovar tokens no Gateway;
- manter validação e autorização independentes em cada microsserviço (Defense in Depth).

Testes obrigatórios nesta fase: token RS256 válido; token expirado; issuer/audience inválidos; assinatura inválida; token sem assinatura; token HS256 ou com algoritmo não permitido; claims obrigatórias ausentes/inválidas; respostas 401/403; e verificação de que a chave privada não é necessária nem carregada pelos validadores.

Entregar:

- implementação coordenada no IdentityService e no Gateway, mais o contrato/padrão aplicável aos microsserviços;
- configuração e Docker Secrets sem chave simétrica compartilhada;
- testes e documentação atualizados;
- explicação das decisões e evidência de que nenhum componente além do IdentityService assina tokens.

Parar ao final da fase.

---

## Fase 4.4 - Reverse Proxy

Implementar:

- Configuração YARP.
- Rotas.
- Clusters.
- Transforms.
- Forward Headers.
- Service Routing.

A solução deve funcionar:

### Desenvolvimento Local

Gateway local consumindo:

```text
Identity.API localizada em Docker.
```

### Docker

Gateway em Docker consumindo:

```text
Identity.API em Docker.
```

Requisitos:

- Não expor serviços internos.
- Não permitir rotas implícitas.
- Trabalhar apenas com rotas explicitamente configuradas.

Entregar:

- appsettings.
- Configuração YARP.
- Rotas.
- Clusters.
- Transforms.

Parar ao final da fase.

---

## Fase 4.5 - Segurança

Implementar:

- Security Headers.
- CorrelationId.
- Request Limits.
- Response Limits.
- Exception Handling.
- Rate Limiting.
- CORS.

Requisitos obrigatórios:

- OWASP API Security Top 10.
- OWASP ASVS.

Implementar:

- HSTS.
- X-Content-Type-Options.
- Referrer-Policy.
- Permissions-Policy.
- Proteção contra Header Injection.
- Proteção contra Request Smuggling.

Entregar:

- Middleware completo.
- Configuração completa.
- Justificativa técnica.

Parar ao final da fase.

---

## Fase 4.6 - Multi-Tenancy

Implementar:

- Tenant Context.
- Tenant Validation.
- Tenant Propagation.

Regras:

- Tenant confiável vem apenas de claims.
- Nunca confiar em header enviado pelo cliente.
- Sempre sobrescrever cabeçalhos internos.
- Prevenção de Tenant Escalation.

Entregar:

- Middleware.
- Context Objects.
- Injeção de dependências.
- Fluxo completo.

Parar ao final da fase.

---

## Fase 4.7 - Observabilidade

Implementar:

- OpenTelemetry.
- Structured Logging.
- Distributed Tracing.
- Metrics.
- CorrelationId Integration.

Requisitos:

- Compatível com Docker.
- Compatível com Swarm.
- Compatível com produção.

Entregar:

- Configuração completa.
- Instrumentação completa.
- Estratégia de coleta.

Parar ao final da fase.

---

## Fase 4.8 - Revisão Final

Verificar:

- Segurança.
- Multi-Tenancy.
- Observabilidade.
- Docker.
- Docker Swarm.
- Angular SPA Compatibility.

Validar que a implementação:

- Segue SOLID.
- Segue Clean Architecture quando aplicável.
- Evita camadas desnecessárias.
- Usa RS256 em emissão e validação, sem segredo de assinatura nos validadores e sem fallback para HS256.
- Distribui a chave privada somente ao IdentityService e a chave pública somente aos validadores.
- Mantém o mesmo contrato de claims, issuer e audience entre IdentityService, Gateway e microsserviços.
- Está pronta para produção.

Entregar relatório final de validação.

Parar ao final da implementação.