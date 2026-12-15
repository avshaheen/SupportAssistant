import { ChangeDetectionStrategy, Component, ElementRef, effect, input, viewChild } from '@angular/core';

import { Message, MessageSender, Source } from '../core/models';
import { formatRelative } from './format';

interface Segment {
  text: string;
  source?: Source;
}

/** Splits "[1]" markers out of a bot answer so they can be shown as small badges. */
function splitCitations(content: string, sources: readonly Source[]): Segment[] {
  const byNumber = new Map(sources.map((s) => [s.number, s]));
  const segments: Segment[] = [];
  let last = 0;

  for (const match of content.matchAll(/\[(\d{1,2})\]/g)) {
    const source = byNumber.get(Number(match[1]));
    if (!source) {
      continue;
    }
    const index = match.index ?? 0;
    if (index > last) {
      segments.push({ text: content.slice(last, index) });
    }
    segments.push({ text: match[0], source });
    last = index + match[0].length;
  }

  if (last < content.length) {
    segments.push({ text: content.slice(last) });
  }
  return segments;
}

/**
 * The list of chat bubbles. Used by BOTH the customer page and the agent page:
 * `viewer` says who is looking, so their own messages are shown on the right.
 */
@Component({
  selector: 'app-message-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="list" #scroller>
      @for (message of messages(); track message.id) {
        <article class="message" [class.mine]="message.sender === viewer()" [class]="'from-' + message.sender">
          <div class="meta">
            <span class="who">{{ senderLabel(message.sender) }}</span>
            <span class="muted">· {{ formatRelative(message.createdAt) }}</span>
          </div>

          <div class="bubble">
            @for (segment of segments(message); track $index) {
              @if (segment.source; as source) {
                <span class="cite" [title]="source.articleTitle">{{ source.number }}</span>
              } @else {
                <span>{{ segment.text }}</span>
              }
            }
          </div>

          @if (message.sources.length > 0) {
            <div class="sources">
              @for (source of message.sources; track source.number) {
                <span class="source" [title]="source.snippet">
                  <span class="cite">{{ source.number }}</span> {{ source.articleTitle }}
                </span>
              }
            </div>
          }
        </article>
      }

      @if (thinking()) {
        <article class="message from-Bot">
          <div class="meta"><span class="who">Assistant</span></div>
          <div class="bubble"><span class="typing" aria-label="Thinking"><span></span><span></span><span></span></span></div>
        </article>
      }
    </div>
  `,
  styleUrl: './message-list.css',
})
export class MessageList {
  readonly messages = input.required<Message[]>();
  /** Who is looking at the chat: 'Customer' or 'Agent'. */
  readonly viewer = input.required<MessageSender>();
  /** Shows the "..." bubble while the bot is writing. */
  readonly thinking = input(false);

  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');
  protected readonly formatRelative = formatRelative;

  constructor() {
    // Every time the messages change, scroll to the newest one.
    effect(() => {
      this.messages();
      this.thinking();
      const element = this.scroller()?.nativeElement;
      if (element) {
        requestAnimationFrame(() => (element.scrollTop = element.scrollHeight));
      }
    });
  }

  protected segments(message: Message): Segment[] {
    return message.sender === 'Bot' ? splitCitations(message.content, message.sources) : [{ text: message.content }];
  }

  protected senderLabel(sender: MessageSender): string {
    if (sender === this.viewer()) {
      return 'You';
    }
    switch (sender) {
      case 'Bot':
        return 'Assistant (AI)';
      case 'Agent':
        return 'Support team';
      default:
        return 'Customer';
    }
  }
}
