// The shapes of the JSON the API sends back (they match the ...VM classes in C#).

export interface Article {
  id: string;
  title: string;
  category: string;
  content: string;
  chunkCount: number;
  createdAt: string;
  updatedAt: string;
}

/** Body of POST /api/articles and PUT /api/articles/{id} */
export interface SaveArticle {
  title: string;
  category: string;
  content: string;
}

export type ConversationStatus = 'WithBot' | 'NeedsAgent' | 'Resolved';

export type MessageSender = 'Customer' | 'Bot' | 'Agent';

/** An article a bot answer is based on. The answer refers to it as [number]. */
export interface Source {
  number: number;
  articleId: string;
  articleTitle: string;
  snippet: string;
}

export interface Message {
  id: string;
  sender: MessageSender;
  content: string;
  sources: Source[];
  createdAt: string;
}

/** A conversation in the agent inbox list. */
export interface Conversation {
  id: string;
  customerName: string;
  status: ConversationStatus;
  handoffReason: string | null;
  lastMessage: string | null;
  createdAt: string;
  updatedAt: string;
}

/** One conversation with all its messages. */
export interface ConversationDetail extends Conversation {
  messages: Message[];
}

/** Returned by POST /api/conversations/{id}/messages */
export interface SendMessageResult {
  customerMessage: Message;
  botMessage: Message | null;
  status: ConversationStatus;
}

/** RFC 9457 problem details returned by the API. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
