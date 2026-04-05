# 📈 Cotação RPA + API

Sistema automatizado de captura e disponibilização de cotações de moedas (USD, EUR, GBP) via API pública do **Banco Central do Brasil (PTAX)**, exposto através de uma Web API RESTful.

---

## Visão Geral da Solução

```
┌─────────────────────────────────────────────────────────┐
│                     Docker Compose                       │
│                                                          │
│  ┌──────────────────┐         ┌──────────────────────┐  │
│  │   RPA Worker     │         │    Cotação API        │  │
│  │  (BackgroundSvc) │         │   (ASP.NET Core)      │  │
│  │                  │         │                       │  │
│  │  A cada 30 min:  │         │  GET /api/cotacoes    │  │
│  │  BCB PTAX API ──►│──SQLite─│► GET /api/cotacoes/   │  │
│  │  Salva cotações  │  /data  │      latest           │  │
│  └──────────────────┘         │  GET /swagger         │  │
│                               │  GET /health          │  │
│                               └──────────────────────┘  │
│                                      ▲                   │
│                               porta 8080                 │
└─────────────────────────────────────────────────────────┘
```

O **RPA Worker** é um `BackgroundService` .NET que busca cotações periodicamente e as persiste num banco SQLite compartilhado via Docker volume. A **Cotação API** lê esse mesmo banco e expõe os dados via endpoints REST com Swagger.

---

## Tecnologias Utilizadas

| Camada | Tecnologia |
|---|---|
| Linguagem / Runtime | C# / .NET 8 |
| RPA | `BackgroundService` + `HttpClient` |
| Resiliência HTTP | Polly (retry exponencial) |
| ORM / Banco | EF Core 8 + SQLite |
| Web API | ASP.NET Core Minimal + Controllers |
| Documentação | Swagger / Swashbuckle |
| Health Check | `Microsoft.Extensions.Diagnostics.HealthChecks` |
| Containers | Docker + Docker Compose |
| Versionamento | Git + GitHub |

---

## Como Rodar o Projeto

### Pré-requisitos

- [Docker](https://docs.docker.com/get-docker/) 24+
- [Docker Compose](https://docs.docker.com/compose/) v2+

Não é necessário ter .NET instalado na máquina — o build ocorre dentro do container.

### 1. Clone o repositório

```bash
git clone https://github.com/seu-usuario/cotacao-rpa.git
cd cotacao-rpa
```

### 2. Suba os serviços

```bash
docker compose up
```

O Docker irá:
1. Compilar os dois projetos em containers isolados (multi-stage build)
2. Subir o **RPA Worker** — ele fará a primeira coleta imediatamente
3. Subir a **Cotação API** na porta `8080`

### 3. Acesse a API

| URL | Descrição |
|---|---|
| `http://localhost:8080/swagger` | Documentação interativa |
| `http://localhost:8080/api/cotacoes/latest` | Última cotação de cada moeda |
| `http://localhost:8080/api/cotacoes?moeda=USD` | Histórico filtrado por moeda |
| `http://localhost:8080/health` | Health check |

### Exemplos de chamada

```bash
# Última cotação de todas as moedas
curl http://localhost:8080/api/cotacoes/latest

# Histórico paginado do dólar
curl "http://localhost:8080/api/cotacoes?moeda=USD&pagina=1&tamanhoPagina=10"

# Última cotação do euro
curl http://localhost:8080/api/cotacoes/EUR/latest
```

### Parar os serviços

```bash
docker compose down          # para e remove containers (dados persistem no volume)
docker compose down -v       # remove também o volume (apaga o banco)
```

---

## Estrutura do Projeto

```
.
├── docker-compose.yml
├── .gitignore
├── README.md
└── src/
    ├── RPA.Worker/
    │   ├── Models/
    │   │   ├── CotacaoModel.cs       # Entidade do banco
    │   │   └── BcbResponse.cs        # DTOs da API do BCB
    │   ├── Data/
    │   │   └── CotacaoDbContext.cs   # EF Core context
    │   ├── Services/
    │   │   └── BcbCotacaoService.cs  # Integração com PTAX + retry logic
    │   ├── CotacaoWorker.cs          # BackgroundService principal
    │   ├── Program.cs                # Composição de dependências + criação de tabelas
    │   ├── appsettings.json
    │   ├── nuget.config              # Configuração de cache local NuGet
    │   └── Dockerfile
    └── CotacaoAPI/
        ├── Models/
        │   └── Cotacao.cs
        ├── Data/
        │   └── CotacaoDbContext.cs
        ├── Controllers/
        │   └── CotacoesController.cs # Endpoints REST
        ├── Program.cs                # Composição de dependências + criação de tabelas
        ├── appsettings.json
        ├── nuget.config              # Configuração de cache local NuGet
        └── Dockerfile
```

---

## Decisões Arquiteturais

### 1. API pública do BCB (PTAX) em vez de web scraping
A API PTAX do Banco Central (`olinda.bcb.gov.br`) é pública, sem autenticação, estável e semântica. Usar scraping de HTML seria artificialmente frágil — qualquer mudança de layout quebraria o robô. Uma API estruturada é a escolha correta quando disponível.

### 2. SQLite com volume compartilhado
Para o escopo do desafio, SQLite é suficiente e elimina a necessidade de um terceiro serviço (ex: PostgreSQL). Ambos os containers montam o mesmo Docker volume em `/data`, compartilhando o arquivo `.db` sem overhead de rede.

### 3. BackgroundService nativo do .NET
Evitei libs externas de agendamento (Quartz, Hangfire). O `BackgroundService` do .NET 8 é simples, testável e suficiente para um intervalo fixo de coleta. O loop `while + Task.Delay` é mais previsível que um cron para esse caso.

### 4. Polly para resiliência de rede
O `HttpClient` do Worker usa retry com **backoff exponencial** (2s, 4s, 8s) via Polly. Falhas transientes de rede não derrubam o processo — apenas logam e tentam novamente. Falhas persistentes são logadas e o worker segue para a próxima moeda.

### 5. Multi-stage Dockerfile
Os Dockerfiles usam dois estágios: `sdk` para build e `runtime`/`aspnet` para execução. A imagem final não carrega o SDK, reduzindo o tamanho em ~70%. Usuário não-root por padrão.

### 6. Separação de responsabilidades
- **`BcbCotacaoService`**: única responsabilidade de se comunicar com o BCB
- **`CotacaoWorker`**: orquestra o ciclo de coleta, lida com persistência
- **`CotacoesController`**: expõe os dados, sem lógica de negócio

---

## O que melhoraria com mais tempo

**Banco de dados**
Substituir SQLite por PostgreSQL em produção — melhor suporte a concorrência e permite escalar a API horizontalmente sem conflito de leitura/escrita no mesmo arquivo.
Schema versionado em produção**
Atual: Criação de tabelas com SQL direto em `Program.cs` (pragmático para o desafio).
Futuro: Migrações versionadas com EF Core CLI + PostgreSQL para melhor auditoria de mudanças de schem
Criar migrations explícitas com EF Core CLI ao invés de `MigrateAsync()` no startup, que pode ser arriscado em ambiente multi-instância.

**Testes automatizados**
- Unit tests para `BcbCotacaoService` com mocks de `HttpClient`
- Integration tests para os endpoints da API com `WebApplicationFactory`

**Observabilidade**
Adicionar OpenTelemetry para traces distribuídos, métricas de latência e alertas quando a coleta falhar consecutivamente.

**Configuração de moedas via env**
Hoje as moedas (`USD`, `EUR`, `GBP`) são hardcoded no Worker. Mover para `appsettings.json` / variável de ambiente facilita extensão sem rebuild.

**Circuit breaker**
Complementar o retry do Polly com um circuit breaker — se o BCB ficar indisponível por muito tempo, parar de tentar e aguardar reabertura automática.

---

## Endpoints da API

### `GET /api/cotacoes`
Retorna o histórico de cotações com suporte a filtro e paginação.

**Query params:**
| Param | Tipo | Default | Descrição |
|---|---|---|---|
| `moeda` | string | — | Filtra por moeda (ex: `USD`) |
| `pagina` | int | 1 | Página atual |
| `tamanhoPagina` | int | 20 | Itens por página (máx: 100) |

**Headers de resposta:** `X-Total-Count` com o total de registros.

### `GET /api/cotacoes/latest`
Retorna a cotação mais recente de cada moeda monitorada.

### `GET /api/cotacoes/{moeda}/latest`
Retorna a cotação mais recente de uma moeda específica.

### `GET /health`
Health check do serviço e da conexão com o banco.

---

## Variáveis de Ambiente

| Serviço | Variável | Default | Descrição |
|---|---|---|---|
| Worker | `Worker__IntervaloMinutos` | `30` | Frequência de coleta |
| Worker | `Database__Path` | `/data/cotacoes.db` | Caminho do SQLite |
| API | `Database__Path` | `/data/cotacoes.db` | Caminho do SQLite |
| API | `ASPNETCORE_ENVIRONMENT` | `Production` | Ambiente ASP.NET |

---

## Sobre

**Desenvolvido por:** [Guilherme de Freitas](https://github.com/GuilhermeZigo)  
**Contexto:** Desafio técnico da [Ability](https://www.ability.com.br/) para vaga de **Pleno**  
**Foco:** Arquitetura clara, resiliência de rede, DevOps containerizado e documentação de qualidade

*Projeto demonstra separação de responsabilidades, boas práticas .NET 8 e infraestrutura pronta para produção.*
