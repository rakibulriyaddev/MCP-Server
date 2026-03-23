import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

const API = 'http://localhost:5272/api';

@Injectable({ providedIn: 'root' })
export class ChatService {
  sendMessage(threadId: string, userId: string, content: string): Observable<string> {
    return new Observable<string>(observer => {
      const controller = new AbortController();

      fetch(`${API}/chat`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ threadId, userId, content }),
        signal: controller.signal
      }).then(async response => {
        if (!response.ok || !response.body) {
          observer.error(new Error(`HTTP ${response.status}`));
          return;
        }

        const reader = response.body.getReader();
        const decoder = new TextDecoder();
        let buffer = '';

        while (true) {
          const { done, value } = await reader.read();
          if (done) break;

          buffer += decoder.decode(value, { stream: true });
          const lines = buffer.split('\n');
          buffer = lines.pop() ?? '';

          for (const line of lines) {
            if (!line.startsWith('data: ')) continue;
            const data = line.slice(6);
            if (data === '[DONE]') {
              observer.complete();
              return;
            }
            try {
              const text = JSON.parse(data) as string;
              observer.next(text);
            } catch {
              // skip malformed line
            }
          }
        }
        observer.complete();
      }).catch(err => {
        if (err.name !== 'AbortError') observer.error(err);
        else observer.complete();
      });

      return () => controller.abort();
    });
  }
}
