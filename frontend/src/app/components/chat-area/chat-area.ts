import {
  Component, OnChanges, SimpleChanges, inject, input,
  signal, ViewChild, ElementRef, AfterViewChecked
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ThreadService } from '../../services/thread.service';
import { ChatService } from '../../services/chat.service';
import { Message } from '../../models/message.model';
import { MessageBubbleComponent } from '../message-bubble/message-bubble';
import { ChatInputComponent } from '../chat-input/chat-input';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-chat-area',
  standalone: true,
  imports: [CommonModule, MessageBubbleComponent, ChatInputComponent],
  templateUrl: './chat-area.html',
  styleUrl: './chat-area.scss'
})
export class ChatAreaComponent implements OnChanges, AfterViewChecked {
  private threadService = inject(ThreadService);
  private chatService = inject(ChatService);

  threadId = input<string | null>(null);
  userId = input.required<string>();

  @ViewChild('messageList') messageList!: ElementRef<HTMLDivElement>;

  messages = signal<Message[]>([]);
  streaming = signal(false);
  streamingContent = signal('');
  loading = signal(false);
  private shouldScrollToBottom = false;
  private streamSub: Subscription | null = null;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['threadId']) {
      this.loadMessages();
    }
  }

  ngAfterViewChecked(): void {
    if (this.shouldScrollToBottom) {
      this.scrollToBottom();
      this.shouldScrollToBottom = false;
    }
  }

  loadMessages(): void {
    const id = this.threadId();
    if (!id) {
      this.messages.set([]);
      return;
    }
    this.loading.set(true);
    this.threadService.getMessages(id).subscribe({
      next: msgs => {
        this.messages.set(msgs);
        this.loading.set(false);
        this.shouldScrollToBottom = true;
      },
      error: () => this.loading.set(false)
    });
  }

  sendMessage(content: string): void {
    const id = this.threadId();
    if (!id || this.streaming()) return;

    const userMsg: Message = {
      id: crypto.randomUUID(),
      threadId: id,
      role: 'user',
      content,
      createdAt: new Date().toISOString()
    };
    this.messages.update(list => [...list, userMsg]);
    this.shouldScrollToBottom = true;

    this.streaming.set(true);
    this.streamingContent.set('');

    this.streamSub = this.chatService.sendMessage(id, this.userId(), content).subscribe({
      next: chunk => {
        this.streamingContent.update(prev => prev + chunk);
        this.shouldScrollToBottom = true;
      },
      error: () => {
        this.finalizeStream(id);
      },
      complete: () => {
        this.finalizeStream(id);
      }
    });
  }

  private finalizeStream(threadId: string): void {
    const finalContent = this.streamingContent();
    if (finalContent) {
      const assistantMsg: Message = {
        id: crypto.randomUUID(),
        threadId,
        role: 'assistant',
        content: finalContent,
        createdAt: new Date().toISOString()
      };
      this.messages.update(list => [...list, assistantMsg]);
    }
    this.streaming.set(false);
    this.streamingContent.set('');
    this.shouldScrollToBottom = true;
  }

  private scrollToBottom(): void {
    if (this.messageList) {
      const el = this.messageList.nativeElement;
      el.scrollTop = el.scrollHeight;
    }
  }
}
