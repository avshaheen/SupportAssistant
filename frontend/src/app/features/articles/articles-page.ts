import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';

import { ArticlesApi } from '../../core/api/articles-api';
import { Article, SaveArticle } from '../../core/models';
import { NotificationService } from '../../core/notifications/notification.service';
import { formatRelative } from '../../shared/format';

const EMPTY_FORM: SaveArticle = { title: '', category: '', content: '' };

/** The knowledge base: the articles the bot is allowed to answer from. */
@Component({
  selector: 'app-articles-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './articles-page.html',
  styleUrl: './articles-page.css',
})
export class ArticlesPage {
  private readonly api = inject(ArticlesApi);
  private readonly notifications = inject(NotificationService);

  protected readonly articles = signal<Article[]>([]);
  protected readonly loading = signal(true);
  /** null = the form is closed, 'new' = adding, otherwise the id being edited. */
  protected readonly editingId = signal<string | null>(null);
  protected readonly form = signal<SaveArticle>({ ...EMPTY_FORM });
  protected readonly saving = signal(false);
  protected readonly addingSamples = signal(false);

  protected readonly canSave = computed(() => {
    const f = this.form();
    return f.title.trim().length >= 3 && f.category.trim().length >= 2 && f.content.trim().length >= 20 && !this.saving();
  });
  protected readonly formatRelative = formatRelative;

  constructor() {
    this.load();
  }

  protected add(): void {
    this.form.set({ ...EMPTY_FORM });
    this.editingId.set('new');
  }

  protected edit(article: Article): void {
    this.form.set({ title: article.title, category: article.category, content: article.content });
    this.editingId.set(article.id);
  }

  protected cancel(): void {
    this.editingId.set(null);
  }

  protected setField(field: keyof SaveArticle, event: Event): void {
    const value = (event.target as HTMLInputElement | HTMLTextAreaElement).value;
    this.form.update((f) => ({ ...f, [field]: value }));
  }

  protected save(): void {
    const id = this.editingId();
    if (!id || !this.canSave()) {
      return;
    }
    this.saving.set(true);

    // Saving makes the embeddings, so it can take a few seconds.
    const request = id === 'new' ? this.api.create(this.form()) : this.api.update(id, this.form());
    request.subscribe({
      next: (saved) => {
        this.notifications.success(`"${saved.title}" saved (${saved.chunkCount} chunk${saved.chunkCount === 1 ? '' : 's'}).`);
        this.saving.set(false);
        this.editingId.set(null);
        this.load();
      },
      error: () => this.saving.set(false),
    });
  }

  protected remove(article: Article): void {
    if (!confirm(`Delete "${article.title}"? The bot will no longer use it.`)) {
      return;
    }
    this.api.delete(article.id).subscribe(() => {
      this.articles.update((list) => list.filter((a) => a.id !== article.id));
      if (this.editingId() === article.id) {
        this.editingId.set(null);
      }
    });
  }

  protected addSamples(): void {
    this.addingSamples.set(true);
    this.api.addSamples().subscribe({
      next: (result) => {
        this.notifications.success(result.added > 0 ? `Added ${result.added} sample articles.` : 'The sample articles are already there.');
        this.addingSamples.set(false);
        this.load();
      },
      error: () => this.addingSamples.set(false),
    });
  }

  private load(): void {
    this.api.list().subscribe({
      next: (list) => {
        this.articles.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }
}
