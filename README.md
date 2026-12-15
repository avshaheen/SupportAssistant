# Support Assistant

[![build](https://github.com/avshaheen/SupportAssistant/actions/workflows/ci.yml/badge.svg)](https://github.com/avshaheen/SupportAssistant/actions/workflows/ci.yml)

An AI customer-support chat for **Brightcart**, a made-up online store. It is the same stack and the same layout as Chat with PDF, but the bot answers from **help-center articles** instead of PDFs. When it can't help, it **hands the chat to a human agent**.

- **Customer chat** (`/support`): the customer talks to the AI assistant. Each answer cites the articles it used, like `[1]`.
- **Agent inbox** (`/agent`): chats the bot handed off ("tickets"). The agent reads the chat, replies, and marks it resolved.
- **Articles** (`/articles`): the knowledge base. Saving an article splits it into chunks and makes their embeddings.

## How a customer message is handled

```
Customer: "How long does delivery take?"
  1. RETRIEVE   question -> embedding (nomic-embed-text) -> pgvector finds the closest article chunks
                (only chunks closer than Chat:MaxDistance count)
  2. AUGMENT    prompt = rules + recent messages + numbered articles + the question
  3. GENERATE   llama3.2 writes a short answer with [1] [2] citations

  No chunk close enough, or the AI replies "HANDOFF"
     -> Status = NeedsAgent, HandoffReason saved, the customer sees "our team will reply here"
     -> the chat appears in the agent inbox; the bot stops answering that chat
```

The conversation `Status` drives everything: `WithBot` → `NeedsAgent` → `Resolved`.

## Run it

You need the same tools as for Chat with PDF: PostgreSQL 17 + pgvector on port 5433, and the Ollama app running with `llama3.2` and `nomic-embed-text`.

1. Open `backend/SupportAssistant.slnx` in Visual Studio.
2. Copy `SupportAssistant.Application/appsettings.Development.example.json` to `appsettings.Development.json` in the same folder and put in your PostgreSQL password. (That file is git-ignored, so your password never ends up on GitHub.)
3. **Package Manager Console**: set *Default project* to `SupportAssistant.DataAccess`, then run:
   ```
   Add-Migration InitialCreate -Project SupportAssistant.DataAccess -StartupProject SupportAssistant.Application
   ```
   (The database is created when the API starts. `Update-Database` is optional.)
4. Press **F5**. The browser opens `http://localhost:5090/api/health`; both values should say `OK`.
5. Start the frontend in a terminal:
   ```
   cd frontend
   npm install
   npm start
   ```
   Open http://localhost:4200.
6. Go to **Articles**, then click **Add sample articles**.
7. Go to **Customer chat** and enter a name.
   - Ask *"How do I return an item?"*. The bot answers from the articles.
   - Ask *"Change the address on order 1234 please"*. The chat is handed to an agent.
8. Go to **Agent inbox**. The chat is under *Open*. Reply, and the reply appears in the customer chat within a few seconds. Then click **Mark as resolved**.

> Chat with PDF uses port 5080 and this app uses 5090, so both APIs can run together. Both frontends use 4200, so run one at a time.

## Project map

```
backend/
  SupportAssistant.Domain/        Entities: Article, ArticleChunk, Conversation, Message (+ MessageSource)
                                  Enums: ConversationStatus, MessageSender
  SupportAssistant.DataAccess/    AppDbContext, EntityConfigurations (tables, vector(768), HNSW index), Migrations
  SupportAssistant.Application/   The Web API
    Controllers/                  ArticlesController, ConversationsController (customer), TicketsController (agent), HealthController
    Services/                     AiService (Ollama), TextChunkerService, ArticleService (indexing),
                                  ConversationService, ChatService (RAG + handoff), TicketService, SampleArticles
    Models/                       RequestModels (...VM in), ResponseModels (...VM out)
    Configurations/               OllamaConfigs, KnowledgeBaseConfigs, ChatConfigs  (appsettings.json sections)
    Extensions/ Middleware/ Exceptions/
    SupportAssistant.Application.http   Try every endpoint from Visual Studio

frontend/src/app/
  core/api/                       articles-api, conversations-api, tickets-api (one per controller)
  shared/message-list             Chat bubbles, used by both the customer and the agent page
  features/support | agent | articles
```

## Compared with Chat with PDF

| | Chat with PDF | Support Assistant |
| --- | --- | --- |
| Knowledge | Uploaded PDFs | Articles typed in the app |
| Indexing | Background worker (PDFs are slow) | Right away when saving (articles are short) |
| When nothing matches | "I couldn't find it" | Hands off to a human agent |
| Who talks | User + AI | Customer + AI + agent |
| New ideas | Channel queue, BackgroundService | Distance threshold, "HANDOFF" word, status flow, polling |

## Tuning

- **The bot hands off too often:** raise `Chat:MaxDistance` in `appsettings.json` (for example to `0.6`). The API console logs the distances for every question, so you can see where good matches fall.
- **The bot answers things it shouldn't:** lower `Chat:MaxDistance`, or make the rules in `ChatService.Instructions` stricter.
