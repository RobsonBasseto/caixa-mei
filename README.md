# Caixa MEI

[![CI](https://github.com/RobsonBasseto/caixa-mei/actions/workflows/ci.yml/badge.svg)](https://github.com/RobsonBasseto/caixa-mei/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10_LTS-512BD4)
![Next.js 16](https://img.shields.io/badge/Next.js-16-000000)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)
![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-green)

Controle financeiro para **Microempreendedor Individual (MEI)**: entradas e saídas por categoria, alerta antes de estourar o **limite anual de faturamento** e o **Relatório Mensal de Receitas Brutas** pronto para imprimir.

API em **.NET 10 com Clean Architecture** + painel em **Next.js**, com testes automatizados, Docker e CI.

<!-- Depois do deploy na Vercel, troque pelo link real -->
**[▶ Ver a demonstração](https://caixa-mei.vercel.app)** (roda no navegador com dados de exemplo, sem cadastro)

![Painel do Caixa MEI](docs/screenshots/painel.png)

## Por que este projeto

Quem é MEI costuma controlar o caixa em caderno ou planilha e só descobre que passou do limite de R$ 81 mil quando já é tarde. O Caixa MEI resolve três dores reais:

| Dor | Como o sistema resolve |
|---|---|
| "Quanto entrou e saiu esse mês?" | Lançamentos com categoria, filtros, busca e exportação para Excel (CSV) |
| "Vou estourar o limite do MEI?" | Medidor do limite com **projeção até dezembro**, limite **proporcional no ano de abertura** e as faixas da lei (até 20% de excesso e acima de 20%) |
| "Tenho que preencher o relatório mensal" | Relatório Mensal de Receitas Brutas no layout do modelo oficial, separado por comércio, indústria e serviços, com e sem nota fiscal |

## Telas

| Lançamentos | Relatório mensal |
|---|---|
| ![Lançamentos](docs/screenshots/lancamentos.png) | ![Relatório mensal de receitas brutas](docs/screenshots/relatorio.png) |

| Novo lançamento | Celular |
|---|---|
| ![Novo lançamento](docs/screenshots/novo-lancamento.png) | <img src="docs/screenshots/painel-celular.png" alt="Painel no celular" width="260"> |

## Arquitetura

```mermaid
flowchart LR
    web["Painel Next.js<br/>(web/)"] -- "HTTP + Bearer token" --> api
    subgraph api["API .NET 10"]
        direction TB
        A["CaixaMei.Api<br/>Minimal APIs, Identity, OpenAPI"] --> B["CaixaMei.Application<br/>casos de uso, DTOs"]
        B --> C["CaixaMei.Domain<br/>entidades e regras do MEI"]
        A --> D["CaixaMei.Infrastructure<br/>EF Core, repositórios"]
        D --> B
    end
    D --> db[("PostgreSQL")]
```

- **Domain** não depende de nada: entidades que se validam sozinhas (`Lancamento`, `Categoria`, `PerfilMei`) e a regra do limite (`LimiteMei`).
- **Application** orquestra os casos de uso e conversa com o banco só por interfaces, por isso é testada sem banco.
- **Infrastructure** implementa os repositórios com EF Core + Npgsql. Os totais (por mês, por categoria, por natureza) são agregados **no SQL**, não em memória.
- **Api** expõe Minimal APIs, autenticação com ASP.NET Core Identity (bearer token), validação, ProblemDetails e documentação OpenAPI com Scalar.

### Decisões que valem destacar

- **Isolamento por usuário em todas as consultas**: um usuário nunca lê nem altera dado de outro (coberto por teste de integração).
- **Erros de negócio viram `400` com mensagem em português**; recurso inexistente vira `404`, via `IExceptionHandler`.
- **Teto do MEI configurável** (`Mei:TetoAnual`), porque o valor muda por lei. Em 2026 é R$ 81.000; há projeto de lei para aumentar a partir de 2027.
- **Exportação CSV protegida contra CSV injection** e com BOM para abrir certo no Excel.
- **Painel com modo demonstração**: sem `NEXT_PUBLIC_API_URL`, o front usa uma implementação local da mesma interface da API, então a demo roda na Vercel sem servidor.

## Endpoints

Documentação interativa em `/docs` (Scalar) e o OpenAPI em `/openapi/v1.json`.

| Método | Rota | Descrição |
|---|---|---|
| `POST` | `/auth/register`, `/auth/login` | Cadastro e login (bearer token) |
| `GET` `PUT` | `/perfil` | Nome da empresa e data de abertura do MEI |
| `GET` `POST` `PUT` `DELETE` | `/categorias` | Categorias padrão + personalizadas |
| `GET` `POST` `PUT` `DELETE` | `/lancamentos` | Lançamentos com filtros (`ano`, `mes`, `tipo`, `categoriaId`, `busca`) e paginação |
| `GET` | `/lancamentos/exportar.csv?ano=` | Exporta o ano em CSV |
| `GET` | `/resumos/mensal?ano=&mes=` | Entradas, saídas e saldo por categoria |
| `GET` | `/resumos/anual?ano=` | Mês a mês + situação do limite do MEI |
| `GET` | `/resumos/receitas-brutas?ano=&mes=` | Relatório Mensal de Receitas Brutas |
| `GET` | `/health` | Health check (inclui o banco) |

## Como rodar

### Com Docker (tudo de uma vez)

```bash
docker compose up --build
```

- Painel: http://localhost:3000
- API e documentação: http://localhost:8080/docs

### Sem Docker

Requisitos: .NET 10 SDK, Node 22 e um PostgreSQL local (usuário/senha `caixamei`, ou ajuste `ConnectionStrings:Postgres`).

```bash
# API (aplica as migrations sozinha em Development)
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/CaixaMei.Api

# Painel
cd web
cp .env.example .env.local   # aponte NEXT_PUBLIC_API_URL para a API
npm install
npm run dev
```

Para ver só o painel em modo demonstração, rode `npm run dev` sem `.env.local`.

## Testes

```bash
dotnet test
```

- **Unitários** (`tests/CaixaMei.UnitTests`): regras do limite do MEI (faixas, proporcional, projeção), validações das entidades e os resumos com repositórios falsos.
- **Integração** (`tests/CaixaMei.IntegrationTests`): sobem a API com `WebApplicationFactory` contra um PostgreSQL real, criando um banco descartável por execução. Cobrem autenticação, fluxo completo, isolamento entre usuários e regras de negócio.

O CI (GitHub Actions) roda os testes com um PostgreSQL de serviço e faz lint + build do painel a cada push.

## Estrutura

```
src/
  CaixaMei.Domain/          entidades e regras de negócio
  CaixaMei.Application/     casos de uso, DTOs e interfaces
  CaixaMei.Infrastructure/  EF Core, repositórios e migrations
  CaixaMei.Api/             Minimal APIs, autenticação, OpenAPI
tests/
  CaixaMei.UnitTests/
  CaixaMei.IntegrationTests/
web/                        painel Next.js + Tailwind
```

## Aviso

Projeto de portfólio. As regras do MEI seguem a LC 123/2006 e as orientações do governo federal em dezembro de 2026, mas não substituem a orientação de um contador.

## Autor

Feito por **Robson Basseto**, desenvolvedor full-stack (.NET e Next.js).
Precisa de um sistema sob medida para o seu negócio? [Fale comigo](https://robsonbasseto.github.io/Apresentacao/).

Licença [MIT](LICENSE).
