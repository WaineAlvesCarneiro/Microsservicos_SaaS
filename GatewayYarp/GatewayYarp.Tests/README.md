# GatewayYarp.Tests

Testes automatizados da Fase 6: unitários, middleware, autenticação/autorização, multi-tenancy, rate limiting, saúde, observabilidade e integração Gateway → Identity.

## Estrutura

- `Builders/`: criação consistente de JWTs e `HttpContext` de teste.
- `Fixtures/`: `WebApplicationFactory<Program>`, servidor Identity simulado e host isolado para autenticação/autorização.
- `Unit/`: options, validação e configuração.
- `Middleware/`: segurança, correlation ID, exceções, observabilidade e contexto de tenant.
- `Authorization/`: autenticação JWT e policies.
- `Integration/`: roteamento YARP, proxy, rate limiting e health checks.

## Executar

Na raiz do repositório:

```powershell
dotnet test GatewayYarp\GatewayYarp.Tests\GatewayYarp.Tests.csproj
```

Coletar cobertura de linhas e falhar abaixo de 80% no assembly da API:

```powershell
dotnet test GatewayYarp\GatewayYarp.Tests\GatewayYarp.Tests.csproj /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura /p:Include="[GatewayYarp.API]*" /p:Threshold=80 /p:ThresholdType=line
```

A cobertura deve ser gerada nos PRs e releases; testes unitários, middleware, segurança, autorização, multi-tenancy e integração devem ser gates obrigatórios em PR. Release deve executar a suite completa e impor o mesmo limiar de cobertura.

## Limites verificados

O rate limiter atualmente configurado pela API particiona por endereço IP. Os testes confirmam o 429 por IP e que headers de tenant/usuário enviados pelo cliente não formam partições confiáveis. Não há implementação existente de quotas distintas por tenant autenticado ou usuário autenticado, portanto esses comportamentos não são afirmados como suportados pela suite.

O `/health` existente é um health check do Gateway sem checks de dependências registrados. A suite verifica o Gateway saudável e que a indisponibilidade do Identity não derruba esse endpoint; o proxy deve reportar falha para a chamada encaminhada. O CSP é verificado como header de segurança recebido do serviço downstream e preservado no caminho Gateway → Identity.
