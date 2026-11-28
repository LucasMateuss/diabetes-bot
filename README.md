# DiabetesBot

Projeto de TCC (Sistemas de Informação) de um bot para WhatsApp focado no auxílio à contagem de carboidratos e cálculo de dose de insulina bolus para pessoas com diabetes.

A ideia do projeto é permitir que o usuário envie o que vai comer por mensagem de texto normal (por exemplo, *"2 fatias de pão com ovo e um copo de leite"*) e receba o cálculo estimado de carboidratos da refeição junto com a sugestão de unidades de insulina, com base nos parâmetros passados pelo médico dele (RIC, Fator de Sensibilidade e Glicemia Alvo).

## Tecnologias

- C# / .NET 10 (ASP.NET Core Web API)
- Entity Framework Core + PostgreSQL
- Docker e Docker Compose
- Evolution API (integração com WhatsApp)
- Google Gemini API (interpretação das mensagens e medidas caseiras)
- Tabelas nutricionais: TACO (banco local), Open Food Facts e USDA API
- xUnit e Moq para testes unitários

## Como rodar localmente

### Pré-requisitos
- .NET 10 SDK
- Docker Desktop (precisa estar aberto e rodando)

### Passo a passo

1. Clone o repositório e crie o arquivo `.env` na raiz a partir do `.env.example`:
```bash
cp .env.example .env
```

2. Preencha no arquivo `.env` a chave `GEMINI_API_KEY` (e `USDA_API_KEY`). As configurações locais do banco PostgreSQL e da Evolution API já vêm preenchidas com valores padrão compatíveis com o Docker Compose.

3. Na raiz do projeto, suba os containers do PostgreSQL, Redis e Evolution API:
```bash
docker compose up -d
```

4. Entre na pasta `api` e inicie a aplicação:
```bash
cd api
dotnet run
```
A API subirá em `http://localhost:5000`. Ao iniciar pela primeira vez, ela aplica as migrations automaticamente, popula a tabela TACO no PostgreSQL e cria a instância `diabetes-bot` na Evolution API.

### Como testar a API

- **Verificar status da API e do banco:** acesse `http://localhost:5000/` no navegador.
- **Testar as respostas do bot via HTTP (sem precisar conectar um WhatsApp):** envie um `POST` para `http://localhost:5000/webhook/whatsapp/simular` (ou use os exemplos prontos no arquivo `api/DiabetesBot.http`):
```json
{
  "telefone": "5547999999999",
  "mensagem": "Oi"
}
```

## Testes Unitários

Para rodar a suíte de testes unitários (não requer Docker nem chaves de API):
```bash
dotnet test
```
