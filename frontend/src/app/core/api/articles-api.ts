import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Article, SaveArticle } from '../models';

/** Calls ArticlesController. */
@Injectable({ providedIn: 'root' })
export class ArticlesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/articles';

  list(): Observable<Article[]> {
    return this.http.get<Article[]>(this.baseUrl);
  }

  create(article: SaveArticle): Observable<Article> {
    return this.http.post<Article>(this.baseUrl, article);
  }

  update(id: string, article: SaveArticle): Observable<Article> {
    return this.http.put<Article>(`${this.baseUrl}/${id}`, article);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  addSamples(): Observable<{ added: number }> {
    return this.http.post<{ added: number }>(`${this.baseUrl}/samples`, {});
  }
}
