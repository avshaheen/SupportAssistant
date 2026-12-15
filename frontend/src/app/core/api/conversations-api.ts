import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ConversationDetail, SendMessageResult } from '../models';

/** Calls ConversationsController (the customer side). */
@Injectable({ providedIn: 'root' })
export class ConversationsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/conversations';

  start(customerName: string): Observable<ConversationDetail> {
    return this.http.post<ConversationDetail>(this.baseUrl, { customerName });
  }

  get(id: string): Observable<ConversationDetail> {
    return this.http.get<ConversationDetail>(`${this.baseUrl}/${id}`);
  }

  /** Sends the customer's message; the API answers when the bot has finished writing. */
  send(id: string, content: string): Observable<SendMessageResult> {
    return this.http.post<SendMessageResult>(`${this.baseUrl}/${id}/messages`, { content });
  }

  /** "Talk to a person" */
  handoff(id: string): Observable<ConversationDetail> {
    return this.http.post<ConversationDetail>(`${this.baseUrl}/${id}/handoff`, {});
  }
}
