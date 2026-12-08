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
pwsh -File .\IdentityService\3-Criar-Chaves-Jwt-Rs256.ps1
pwsh -File .\IdentityService\1-Criar-Secrets-Identity.ps1
```

O script de chaves recusa sobrescrever arquivos existentes. Compose local e stack Swarm declaram Docker Secrets externos; provisionar os recursos compartilhados antes das aplicações. A chave privada nunca deve ser montada no Gateway ou em outro microsserviço. Nenhuma chave PEM deve ser colocada em appsettings, logs ou repositório; não reutilizar nem manter em uso o antigo secret compartilhado `jwt_key`.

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