# Fase 2 - Estrutura da Solution

## Árvore de diretórios

GatewayYarp/
├── GatewayYarp.slnx
├── GatewayYarp.API
├── GatewayYarp.Infrastructure
├── GatewayYarp.Shared
└── GatewayYarp.Tests

## Dependências

GatewayYarp.API
  ├── GatewayYarp.Infrastructure
  └── GatewayYarp.Shared

GatewayYarp.Tests
  ├── GatewayYarp.API
  ├── GatewayYarp.Infrastructure
  └── GatewayYarp.Shared

## Responsabilidades de autenticação

- `IdentityService`: autenticar usuários, emitir access tokens RS256 e manter a chave privada fora dos validadores.
- `GatewayYarp`: validar issuer, audience, assinatura RS256, validade e claims com a chave pública; não emitir nem renovar tokens.
- Microsserviços: validar novamente o mesmo contrato com chave pública e autorizar tenant/recursos localmente.
- APIs futuras: seguir o contrato canônico do ADR 07 e nunca receber a chave privada.

A distribuição da chave privada é exclusiva do IdentityService (`jwt_private_key`). O Gateway e cada API recebem somente `jwt_public_key`. Claims, montagem dos secrets e rotação são detalhados em `07-evolucao-jwt-assimetrico.md`.