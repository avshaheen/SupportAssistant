import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';

import { ConversationsApi } from '../../core/api/conversations-api';
import { ConversationDetail, Message } from '../../core/models';
import { MessageList } from '../../shared/message-list';

/** The id of the current chat is kept in the browser, so a page refresh doesn't lose it. */
const STORAGE_KEY = 'support-conversation-id';

/** The customer's page: start a chat, talk to the bot, and (if needed) to a human agent. */
@Component({
  selector: 'app-support-page',
  imports: [MessageList],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './support-page.html',
  styleUrl: './support-page.css',
})
export class SupportPage {
  private readonly api = inject(ConversationsApi);

  protected readonly conversation = signal<ConversationDetail | null>(null);
  protected readonly customerName = signal('');
  protected readonly draft = signal('');
  protected readonly sending = signal(false);
  protected readonly starting = signal(false);

  protected readonly status = computed(() => this.conversation()?.status ?? 'WithBot');
  protected readonly canSend = computed(
    () => this.draft().trim().length > 0 && !this.sending() && this.status() !== 'Resolved',
  );
  /** Only the bot's "hello" so far: show some example questions. */
  protected readonly showSuggestions = computed(() => (this.conversation()?.messages.length ?? 0) <= 1);

  protected readonly suggestions = [
    'How long does standard delivery take?',
    'How do I return an item?',
    'I forgot my password',
    'Please change the address on my order',
  ];

  constructor() {
    const savedId = localStorage.getItem(STORAGE_KEY);
    if (savedId) {
      this.api.get(savedId).subscribe({
        next: (conversation) => this.conversation.set(conversation),
        error: () => localStorage.removeItem(STORAGE_KEY),
      });
    }

    // While a human agent has the chat, check for their replies every 4 seconds.
    interval(4000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.refreshIfWaitingForAgent());
  }

  protected start(): void {
    const name = this.customerName().trim();
    if (!name || this.starting()) {
      return;
    }
    this.starting.set(true);
    this.api.start(name).subscribe({
      next: (conversation) => {
        localStorage.setItem(STORAGE_KEY, conversation.id);
        this.conversation.set(conversation);
        this.starting.set(false);
      },
      error: () => this.starting.set(false),
    });
  }

  protected newChat(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.conversation.set(null);
    this.draft.set('');
  }

  protected talkToPerson(): void {
    const id = this.conversation()?.id;
    if (id) {
      this.api.handoff(id).subscribe((conversation) => this.conversation.set(conversation));
    }
  }

  protected useSuggestion(text: string): void {
    this.draft.set(text);
    this.send();
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
      event.preventDefault();
      this.send();
    }
  }

  protected send(): void {
    const current = this.conversation();
    const text = this.draft().trim();
    if (!current || !text || !this.canSend()) {
      return;
    }

    // 1. Show the customer's message straight away (with a temporary id).
    const temporary: Message = {
      id: 'temp',
      sender: 'Customer',
      content: text,
      sources: [],
      createdAt: new Date().toISOString(),
    };
    this.addMessages([temporary]);
    this.draft.set('');
    this.sending.set(true);

    // 2. Send it. The API saves it and (if the bot has the chat) returns the bot's answer.
    this.api.send(current.id, text).subscribe({
      next: (result) => {
        this.conversation.update((c) =>
          c && {
            ...c,
            status: result.status,
            messages: [
              ...c.messages.filter((m) => m.id !== 'temp'),
              result.customerMessage,
              ...(result.botMessage ? [result.botMessage] : []),
            ],
          },
        );
        this.sending.set(false);
      },
      error: () => {
        // The error toast is shown by the HTTP interceptor. Give the text back.
        this.conversation.update((c) => c && { ...c, messages: c.messages.filter((m) => m.id !== 'temp') });
        this.draft.set(text);
        this.sending.set(false);
      },
    });
  }

  private addMessages(messages: Message[]): void {
    this.conversation.update((c) => c && { ...c, messages: [...c.messages, ...messages] });
  }

  private refreshIfWaitingForAgent(): void {
    const current = this.conversation();
    if (!current || current.status !== 'NeedsAgent' || this.sending()) {
      return;
    }
    this.api.get(current.id).subscribe((latest) => {
      // Only update when something changed, so the page doesn't flicker.
      if (latest.messages.length !== current.messages.length || latest.status !== current.status) {
        this.conversation.set(latest);
      }
    });
  }
}
