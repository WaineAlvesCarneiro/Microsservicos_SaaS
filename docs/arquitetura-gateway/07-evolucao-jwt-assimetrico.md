# ADR 07 - JWT Assimétrico (RS256)

## Status

Aprovado e obrigatório antes de expor qualquer fluxo de autenticação, para todos os microsserviços e para o Gateway.

## Decisão

Adotar JWT assimétrico RS256 desde a primeira implementação. HS256 é rejeitado porque qualquer validador que possua o segredo compartilhado também teria capacidade de emitir tokens válidos. RS256 mantém essa capacidade exclusivamente no IdentityService; o comprometimento de um consumidor não revela uma chave capaz de assinar tokens para toda a plataforma.

RS256 não elimina riscos de claims incorretas, autorização entre tenants, roubo de tokens ou comprometimento do IdentityService. Cada serviço continua responsável pela validação do tenant e autorização de seus recursos.

---

# Objetivo

Garantir que somente o IdentityService possua capacidade de emissão de tokens.

Nenhum outro componente da plataforma poderá possuir capacidade de gerar JWTs válidos.

---

# Motivação

O modelo anterior usava JWT com chave simétrica (HS256).

Nesse modelo:

```text
IdentityService
Gateway
CondominioService
MessagingService
```

compartilham a mesma chave secreta.

Isso significa que qualquer componente capaz de validar também pode gerar tokens.

Esse comportamento viola princípios importantes de:

- Zero Trust
- Least Privilege
- Defense in Depth

---

# Risco do Modelo Simétrico Rejeitado

Cenário:

```text
CondominioService comprometido
```

O atacante obtém:

```text
Jwt:Key
```

Consequências:

- criação de JWTs válidos;
- elevação de privilégios;
- acesso a múltiplos tenants;
- impersonação de usuários;
- comprometimento da confiança da plataforma.

---

# Arquitetura Alvo

## IdentityService

Responsabilidades:

- autenticação;
- emissão de JWT;
- renovação de JWT;
- assinatura dos tokens.

Possui a chave privada RSA para assinar e sua chave pública correspondente para validação local. A chave privada nunca sai do IdentityService; nenhum outro serviço recebe capacidade de assinatura.

---

## GatewayYarp

Responsabilidades:

- validação dos JWTs;
- proteção de borda;
- autenticação;
- roteamento.

Possui:

```text
Public Key
```

Somente.

---

## CondominioService

Possui:

```text
Public Key
```

Somente.

---

## MessagingService

Possui:

```text
Public Key
```

Somente.

---

## Serviços Futuros

Todos os novos microsserviços possuirão:

```text
Public Key
```

Somente.

---

# Fluxo

```text
IdentityService
      │
      │ Private Key
      ▼
JWT RS256
      │
      ▼
GatewayYarp
      │
      │ Public Key
      ▼
CondominioService
      │
      │ Public Key
      ▼
Demais Microsserviços
```

---

# Algoritmo

A implementação inicial e os ambientes de produção devem usar exclusivamente:

```text
RS256
```

Não utilizar HS256, HS384, HS512, ES256 ou qualquer outro algoritmo como fallback. Uma eventual revisão do algoritmo exige novo ADR e alteração coordenada antes da emissão de tokens.

---

# Gerenciamento das Chaves

## Chave Privada

Utilização:

```text
IdentityService
```

Distribuição:

```text
Docker Secret
```

A chave privada jamais deve ser:

- enviada aos microsserviços;
- enviada ao Gateway;
- armazenada em repositório;
- armazenada em appsettings.

---

## Chave Pública

Distribuição:

```text
Docker Secret
```

ou

```text
JWKS Endpoint
```

no futuro.

Consumidores:

- GatewayYarp
- CondominioService
- MessagingService
- Microsserviços futuros

---

# Geração e armazenamento das chaves

Com PowerShell 7.1 ou superior, execute `IdentityService/3-Criar-Chaves-Jwt-Rs256.ps1` uma vez por ambiente para criar um par RSA de 3072 bits em `IdentityService/SecretsTxt/JwtKeys/jwt_private_key.pem` e `jwt_public_key.pem`. O script recusa sobrescrever chaves existentes e aplica ACL restritiva ao diretório no Windows. O diretório é ignorado pelo Git.

A chave privada é um segredo operacional: não a adicionar ao repositório, appsettings, logs ou variáveis de ambiente em texto claro. Em desenvolvimento, manter o arquivo local protegido e colocar somente o caminho em User Secrets. Em produção, provisionar o arquivo como Docker Secret.

A chave pública não é secreta, mas sua integridade é crítica; distribuir como Docker Secret/configuração controlada. Validadores recebem somente esse arquivo.

Produção:

```text
Docker Secret
```

Desenvolvimento:

O script salva o par PEM local em `IdentityService/SecretsTxt/JwtKeys` (ignorado pelo Git). Colocar em User Secrets apenas os caminhos `Jwt:PrivateKeyFile` e `Jwt:PublicKeyFile`; não copiar o conteúdo PEM para User Secrets ou appsettings.

---

# Docker Secrets

Provisionar `jwt_private_key` e a chave pública compartilhada `jwt_public_key` por `IdentityService/1-Criar-Secrets-Identity.ps1`, após gerar o par com `IdentityService/3-Criar-Chaves-Jwt-Rs256.ps1`. Identity recebe ambas; Gateway e demais validadores recebem somente `jwt_public_key`. O cleanup da Identity não remove a chave pública compartilhada.

Condomínio:

```text
jwt_public_key
```

Messaging:

```text
jwt_public_key
```

---

# Refresh Tokens

Continuar utilizando:

```text
Refresh Token
```

persistido pelo IdentityService.

O refresh token não deve ser JWT.

Deve ser:

```text
Aleatório
Revogável
Persistido em banco
```

---

# Claims Obrigatórias

Todo access token emitido pelo IdentityService deve conter o contrato canônico abaixo, com os nomes JSON exatamente como escritos. O IdentityService deve emitir esses claims; Gateway e microsserviços devem consumi-los de forma consistente, sem depender de nomes legados específicos do framework ou do serviço:

```text
sub
jti
iss
aud
exp
nbf
iat
tenant_id
role
token_version
```

Issuer, audience, assinatura e claims temporais (`exp`, `nbf` e `iat`) devem ser validados pelo middleware JWT. `sub`, `jti`, `tenant_id`, `role` e `token_version` devem ser validados e mapeados pelas aplicações conforme sua responsabilidade. A migração dos nomes legados faz parte da implementação RS256, não deve ser postergada para uma evolução futura.

---

# Gateway

O Gateway deve validar:

- assinatura;
- issuer;
- audience;
- expiração;
- nbf;
- algoritmo permitido.

O Gateway não deve:

- acessar banco do Identity;
- emitir tokens;
- renovar tokens.

---

# Microsserviços

Cada microsserviço deve:

- validar assinatura;
- validar issuer;
- validar audience;
- validar tenant;
- validar permissões.

Não confiar apenas na validação do Gateway.

Aplicar Defense in Depth.

---

# Implantação e evolução

## Implementação obrigatória

RS256, chaves pública/privada e Docker Secrets fazem parte da implementação inicial, não de uma migração futura. A emissão usa credenciais RSA e a validação limita `ValidAlgorithms` a `RS256`.

- IdentityService carrega `Jwt:PrivateKeyFile` para assinar e `Jwt:PublicKeyFile` para validar; falha antes de atender requisições se qualquer uma estiver ausente ou inválida.
- Gateway e microsserviços carregam `Jwt:PublicKeyFile` exclusivamente; nunca carregam nem recebem a chave privada.
- PEM é carregado diretamente de arquivo. User Secrets contém somente caminhos locais; Docker Secrets monta os arquivos em `/run/secrets`.
- O antigo `jwt_key` simétrico não participa do fluxo e não deve ser provisionado. Após retirar os serviços antigos, revogar/remover o secret legado do Swarm e tratar qualquer cópia já distribuída como comprometida; apagar o arquivo do working tree não remove seu histórico Git. Não aceitar HS256 temporário ou como fallback.
- APIs futuras validam assinatura, issuer, audience, algoritmo, validade e contrato canônico de claims localmente, além de autorizar o tenant no domínio.

Para ambiente local, executar o script de geração e configurar os caminhos PEM. Para Swarm, gerar o par, provisionar `jwt_public_key` na BaseInfrastructure e `jwt_private_key` pelo script exclusivo do IdentityService antes de implantar os serviços.

---

## Evolução 1

```text
JWKS Endpoint
```

Distribuição automática da chave pública.

---

## Evolução 2

```text
Rotação automática de chaves
```

com Key Rotation.

---

## Evolução 3

```text
Assinatura via HSM/KMS
```

Exemplos:

- Azure Key Vault
- AWS KMS
- HashiCorp Vault

---

# Decisão Final

A plataforma adotará JWT Assimétrico RS256 desde a implementação do Gateway.

Essa decisão elimina a necessidade de migração futura de HS256 para RS256 e reduz significativamente o impacto de comprometimento de um microsserviço.

Trata-se de uma decisão de segurança estrutural da plataforma.