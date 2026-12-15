import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Conversation, ConversationDetail, ConversationStatus, Message } from '../models';

/** Calls TicketsController (the agent side). */
@Injectable({ providedIn: 'root' })
export class TicketsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/tickets';

  /** status = null means all conversations. */
  list(status: ConversationStatus | null): Observable<Conversation[]> {
    const params: Record<string, string> = status ? { status } : {};
    return this.http.get<Conversation[]>(this.baseUrl, { params });
  }

  get(id: string): Observable<ConversationDetail> {
    return this.http.get<ConversationDetail>(`${this.baseUrl}/${id}`);
  }

  reply(id: string, content: string): Observable<Message> {
    return this.http.post<Message>(`${this.baseUrl}/${id}/replies`, { content });
  }

  resolve(id: string): Observable<Conversation> {
    return this.http.post<Conversation>(`${this.baseUrl}/${id}/resolve`, {});
  }
}
