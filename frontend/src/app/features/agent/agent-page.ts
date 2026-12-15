import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';

import { TicketsApi } from '../../core/api/tickets-api';
import { Conversation, ConversationDetail, ConversationStatus } from '../../core/models';
import { formatRelative } from '../../shared/format';
import { MessageList } from '../../shared/message-list';

interface Filter {
  label: string;
  status: ConversationStatus | null;
}

/** The support agent's page: handed-off chats ("tickets"), reply, resolve. */
@Component({
  selector: 'app-agent-page',
  imports: [MessageList],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './agent-page.html',
  styleUrl: './agent-page.css',
})
export class AgentPage {
  private readonly api = inject(TicketsApi);

  protected readonly filters: Filter[] = [
    { label: 'Open', status: 'NeedsAgent' },
    { label: 'Resolved', status: 'Resolved' },
    { label: 'With bot', status: 'WithBot' },
    { label: 'All', status: null },
  ];

  protected readonly filter = signal<Filter>(this.filters[0]);
  protected readonly tickets = signal<Conversation[]>([]);
  protected readonly selected = signal<ConversationDetail | null>(null);
  protected readonly reply = signal('');
  protected readonly replying = signal(false);

  protected readonly canReply = computed(
    () => !!this.selected() && this.selected()!.status !== 'Resolved' && this.reply().trim().length > 0 && !this.replying(),
  );
  protected readonly formatRelative = formatRelative;

  constructor() {
    this.loadTickets();

    // New tickets and new customer messages show up without refreshing the page.
    interval(5000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.loadTickets();
        this.refreshSelected();
      });
  }

  protected setFilter(filter: Filter): void {
    this.filter.set(filter);
    this.loadTickets();
  }

  protected open(ticket: Conversation): void {
    this.api.get(ticket.id).subscribe((detail) => this.selected.set(detail));
  }

  protected sendReply(): void {
    const ticket = this.selected();
    const text = this.reply().trim();
    if (!ticket || !this.canReply()) {
      return;
    }
    this.replying.set(true);
    this.api.reply(ticket.id, text).subscribe({
      next: (message) => {
        this.selected.update((t) => t && { ...t, status: 'NeedsAgent', messages: [...t.messages, message] });
        this.reply.set('');
        this.replying.set(false);
        this.loadTickets();
      },
      error: () => this.replying.set(false),
    });
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
      event.preventDefault();
      this.sendReply();
    }
  }

  protected resolve(): void {
    const ticket = this.selected();
    if (!ticket) {
      return;
    }
    this.api.resolve(ticket.id).subscribe((updated) => {
      this.selected.update((t) => t && { ...t, status: updated.status });
      this.loadTickets();
    });
  }

  protected statusLabel(status: ConversationStatus): string {
    return { WithBot: 'With bot', NeedsAgent: 'Open', Resolved: 'Resolved' }[status];
  }

  private loadTickets(): void {
    this.api.list(this.filter().status).subscribe((list) => this.tickets.set(list));
  }

  private refreshSelected(): void {
    const current = this.selected();
    if (!current || this.replying()) {
      return;
    }
    this.api.get(current.id).subscribe((latest) => {
      if (latest.messages.length !== current.messages.length || latest.status !== current.status) {
        this.selected.set(latest);
      }
    });
  }
}
