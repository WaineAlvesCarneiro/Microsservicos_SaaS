# Fase 1 - Decisão Tecnológica

## Tecnologia escolhida

YARP

## Alternativas avaliadas

- Ocelot
- Kong
- Traefik
- Envoy
- Nginx

## Critérios

- Segurança
- Performance
- Docker Swarm
- Multi-Tenancy
- Observabilidade

## Resultado

YARP foi escolhido por:

- Integração nativa com .NET
- Melhor experiência para customizações
- Menor complexidade operacional
- Compatibilidade com OpenTelemetry
- Compatibilidade com Docker Swarm

## Decisão de autenticação

A plataforma adotará JWT assimétrico RS256 desde a primeira implementação. O IdentityService assina access tokens com uma chave privada RSA; Gateway e microsserviços recebem somente a chave pública e validam localmente a assinatura.

A alternativa simétrica HS256 foi rejeitada: todo serviço que conhece o segredo compartilhado para validar também poderia emitir tokens válidos. Em um SaaS multi-tenant, o comprometimento de um único consumidor poderia permitir falsificação de identidade e claims de tenant. RS256 reduz esse impacto por privilégio mínimo, mas não substitui autorização por tenant, validação de claims, proteção das chaves ou defesa em profundidade.

A chave privada é exclusiva do IdentityService; chaves públicas são distribuídas por Docker Secrets em containers. Validadores aceitam somente RS256 e falham na inicialização se a chave pública for ausente ou inválida. A decisão completa e o procedimento operacional estão no ADR 07.