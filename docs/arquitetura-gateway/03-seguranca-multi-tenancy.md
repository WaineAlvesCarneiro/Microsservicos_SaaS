# Fase 3 - Segurança e Multi-Tenancy

## JWT

- Utilizar exclusivamente RS256.
- IdentityService assina com chave privada RSA; somente ele recebe `jwt_private_key`.
- Gateway e cada microsserviço validam assinatura, issuer, audience, `exp`, `nbf` e algoritmo com `jwt_public_key`.
- Validadores não emitem tokens e não confiam apenas na validação do Gateway.
- Claims canônicas: `sub`, `jti`, `iss`, `aud`, `exp`, `nbf`, `iat`, `tenant_id`, `role` e `token_version`; validar os campos de identidade e tenant em cada serviço.

## Multi-Tenancy

- O tenant confiável deriva de `tenant_id`, emitido e assinado pelo IdentityService.
- Validar formato e autorização do tenant em cada serviço; assinatura válida não implica autorização para qualquer tenant.
- Não confiar em headers de tenant enviados pelo cliente; sobrescrever a propagação interna a partir do claim validado.

## OWASP

- API1
- API2
- API3

## CorrelationId

...

## OpenTelemetry

...