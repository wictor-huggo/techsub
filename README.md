# TechSub - Sistema de Gestão de Assinaturas SaaS

Sistema completo de gestão de assinaturas para Software as a Service (SaaS) desenvolvido com .NET 8, seguindo os princípios de Clean Architecture, Domain-Driven Design (DDD) e microserviços.

## Visão Geral

O TechSub é uma plataforma robusta para gerenciar assinaturas de serviços, oferecendo funcionalidades completas desde o cadastro de usuários até relatórios financeiros detalhados. O sistema foi projetado para ser escalável, manutenível e seguro.

## Funcionalidades Principais

### Autenticação e Usuários
- Registro e autenticação JWT
- Recuperação de senha
- Gerenciamento de perfil
- Um usuário por assinatura ativa

### Planos de Assinatura
- Múltiplos planos (Free, Basic, Pro)
- Preços mensais e anuais
- Trial de 7 dias para novos usuários
- Upgrade e downgrade de planos

### Gestão de Pagamentos
- Processamento de pagamentos com simulação realística (90% sucesso)
- Cobrança recorrente automática
- Gestão de faturas
- Processamento de reembolsos
- Histórico completo de transações

### Relatórios e Analytics
- Listagem de usuários ativos por plano
- Receita Mensal Recorrente (MRR)
- Métricas de conversão de trial
- Análise de churn

## Arquitetura

### Microserviços

```
┌──────────────────────────────────────────────────┐
│                    Gateway API                   │
│                (Port 8080 - YARP)                │
└──────────┬──────────────┬──────────────┬─────────┘
           │              │              │
           v              v              v
┌──────────────┐ ┌──────────────┐ ┌──────────────┐
│  Identity    │ │ Subscriptions│ │   Billing    │
│     API      │ │     API      │ │     API      │
│  (Port 5001) │ │  (Port 5002) │ │  (Port 5003) │
└──────┬───────┘ └──────┬───────┘ └──────┬───────┘
       │                │                │
       v                v                v
┌──────────────────────────────────────────────────┐
│              PostgreSQL Database                 │
└──────────────────────────────────────────────────┘
```

### Comunicação Entre Serviços

```
[Client] → [Gateway (YARP)] → /auth/* → Identity API
                          ↘→ /subscriptions/* → Subscriptions API
                          ↘→ /billing/* → Billing API

Subscriptions —HTTP→ Billing (/charges) [Polly: retry+timeout+CB]
Events: Subscriptions ↔ Billing via RabbitMQ (topic: techsub.events)
```

### Clean Architecture

Cada microserviço segue a estrutura:

```
Service/
├── Api/                    # Presentation Layer
│   └── Controllers/        # REST API endpoints
├── Application/            # Application Layer
│   ├── DTOs/              # Data Transfer Objects
│   ├── Interfaces/        # Service interfaces
│   └── Services/          # Business logic
├── Domain/                # Domain Layer
│   └── Entities/          # Domain entities
└── Infrastructure/        # Infrastructure Layer
    ├── Data/              # Database context
    ├── Repositories/      # Data access
    └── Migrations/        # Database migrations
```

## Tecnologias

- **Backend**: .NET 8, C# 12
- **API Gateway**: YARP (Yet Another Reverse Proxy)
- **Banco de Dados**: PostgreSQL 16
- **ORM**: Entity Framework Core 8
- **Autenticação**: JWT Bearer
- **Mensageria**: RabbitMQ
- **Resiliência**: Polly (retry, circuit breaker, timeout)
- **Documentação**: Swagger/OpenAPI
- **Logging**: Serilog + Seq
- **Containerização**: Docker & Docker Compose
- **Testes**: xUnit, FluentAssertions, Moq

## Instalação e Configuração

### Pré-requisitos

- Docker e Docker Compose
- .NET 8 SDK (para desenvolvimento)
- PostgreSQL (se executar localmente)

### Execução com Docker

1. Clone o repositório:
```bash
git clone https://github.com/wictor-huggo/techsub.git
cd techsub
```

2. Execute o sistema (com build no-cache):
```bash
docker-compose up --build --no-cache
```

### Execução Local

1. Inicie a infraestrutura:
```bash
docker-compose -f infra/docker-compose.yml up -d
```

2. Execute as migrations:
```bash
dotnet ef database update -p services/TechSub.Identity.Api
dotnet ef database update -p services/TechSub.Subscriptions.Api
dotnet ef database update -p services/TechSub.Billing.Api
```

3. Execute os serviços:
```bash
# Terminal 1 - Gateway
dotnet run --project services/TechSub.Gateway

# Terminal 2 - Identity
dotnet run --project services/TechSub.Identity.Api

# Terminal 3 - Subscriptions
dotnet run --project services/TechSub.Subscriptions.Api

# Terminal 4 - Billing
dotnet run --project services/TechSub.Billing.Api
```

## Funcionalidades Técnicas

### Resiliência
- **Retry Policy**: 3 tentativas com backoff exponencial
- **Circuit Breaker**: Proteção contra falhas em cascata
- **Timeout**: 3 segundos para operações críticas
- **Round Robin**: Load balancing entre instâncias (quando aplicável)

### Processamento Assíncrono
- **Background Services**: Processamento de trials expirados e renovações
- **Message Queue**: RabbitMQ para eventos entre serviços
- **Idempotência**: Proteção contra processamento duplicado

### Observabilidade
- **Logs Estruturados**: Serilog com Seq
- **Health Checks**: Monitoramento de saúde dos serviços
- **Métricas**: Acompanhamento de MRR e conversões

## Endpoints Principais

### Gateway (http://localhost:8080)
- `GET /` - Swagger UI do Gateway
- `GET /gateway/info` - Informações dos serviços

### Identity API (http://localhost:5001)
- `POST /api/auth/register` - Registro de usuário
- `POST /api/auth/login` - Login
- `POST /api/auth/refresh` - Renovar token
- `POST /api/auth/forgot-password` - Recuperar senha
- `POST /api/auth/reset-password` - Resetar senha

### Subscriptions API (http://localhost:5002)
- `GET /api/plans` - Listar planos disponíveis
- `POST /api/subscriptions` - Criar assinatura
- `GET /api/subscriptions/current` - Assinatura atual
- `PUT /api/subscriptions/{id}/cancel` - Cancelar assinatura
- `PUT /api/subscriptions/{id}/change-plan` - Mudar plano
- `GET /api/reports/mrr` - Receita recorrente mensal
- `GET /api/reports/active-users` - Usuários ativos por plano

### Billing API (http://localhost:5003)
- `POST /api/payments/charge` - Processar pagamento
- `GET /api/payments/history` - Histórico de pagamentos
- `POST /api/payments/{id}/refund` - Processar reembolso
- `GET /api/invoices` - Listar faturas
- `GET /api/invoices/{id}` - Detalhes da fatura
- `GET /api/invoices/{id}/pdf` - Download PDF

## Monitoramento

### Seq (Logs)
- URL: http://localhost:5341
- Todos os serviços enviam logs estruturados

### RabbitMQ Management
- URL: http://localhost:15672
- Usuário: techsub / Senha: techsub123

### Health Checks
- Gateway: http://localhost:8080/health
- Identity: http://localhost:5001/health
- Subscriptions: http://localhost:5002/health
- Billing: http://localhost:5003/health

## Segurança

- Autenticação JWT em todos os endpoints protegidos
- Senhas hasheadas com BCrypt
- CORS configurado
- Rate limiting no Gateway
- Validação de entrada com FluentValidation
- Princípio do menor privilégio

## Fluxo de Negócio

1. **Registro**: Usuário se registra no sistema
2. **Escolha do Plano**: Seleciona um plano de assinatura
3. **Trial**: 7 dias gratuitos para primeiro plano
4. **Pagamento**: Processamento automático após trial
5. **Renovação**: Cobrança recorrente mensal/anual
6. **Upgrade/Downgrade**: Mudança de plano a qualquer momento
7. **Cancelamento**: Acesso até o fim do período pago

## Eventos e Integração

### Eventos RabbitMQ
- `subscription.created` - Nova assinatura criada
- `subscription.status.changed` - Mudança de status
- `payment.succeeded` - Pagamento processado com sucesso
- `payment.failed` - Falha no pagamento

### Schedulers
- **Trial Expiration**: Processa trials expirados a cada minuto
- **Renewals**: Processa renovações de assinaturas ativas
- **Failed Payments**: Retry de pagamentos falhados

## Testes

Execute todos os testes:
```bash
dotnet test
```

Execute com cobertura:
```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

Tipos de testes disponíveis:
- **Unitários**: Lógica de domínio e serviços
- **End-to-End**: Fluxos completos via Gateway
