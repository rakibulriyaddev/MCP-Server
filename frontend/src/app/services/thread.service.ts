import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Thread } from '../models/thread.model';
import { Message } from '../models/message.model';

const API = 'http://localhost:5272/api';

@Injectable({ providedIn: 'root' })
export class ThreadService {
  private http = inject(HttpClient);

  getThreads(userId: string): Observable<Thread[]> {
    return this.http.get<Thread[]>(`${API}/threads?userId=${userId}`);
  }

  createThread(userId: string): Observable<Thread> {
    return this.http.post<Thread>(`${API}/threads`, { userId });
  }

  deleteThread(id: string): Observable<void> {
    return this.http.delete<void>(`${API}/threads/${id}`);
  }

  getMessages(threadId: string): Observable<Message[]> {
    return this.http.get<Message[]>(`${API}/threads/${threadId}/messages`);
  }
}
