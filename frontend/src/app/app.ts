import { Component, OnInit, signal, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SidebarComponent } from './components/sidebar/sidebar';
import { ChatAreaComponent } from './components/chat-area/chat-area';
import { ThreadService } from './services/thread.service';
import { Thread } from './models/thread.model';
import { inject } from '@angular/core';

const USER_ID_KEY = 'chatapp_user_id';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, SidebarComponent, ChatAreaComponent],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App implements OnInit {
  private threadService = inject(ThreadService);

  @ViewChild('sidebar') sidebar!: SidebarComponent;
  @ViewChild('chatArea') chatArea!: ChatAreaComponent;

  userId = signal('');
  activeThread = signal<Thread | null>(null);
  sidebarOpen = signal(true);

  ngOnInit(): void {
    let id = localStorage.getItem(USER_ID_KEY);
    if (!id) {
      id = crypto.randomUUID();
      localStorage.setItem(USER_ID_KEY, id);
    }
    this.userId.set(id);
  }

  onThreadSelected(thread: Thread): void {
    this.activeThread.set(thread);
    if (this.chatArea) {
      this.chatArea.loadMessages();
    }
  }

  onThreadDeleted(id: string): void {
    if (this.activeThread()?.id === id) {
      this.activeThread.set(null);
    }
  }

  onNewChat(): void {
    this.threadService.createThread(this.userId()).subscribe({
      next: thread => {
        this.activeThread.set(thread);
        if (this.sidebar) {
          this.sidebar.refreshThreads();
        }
      }
    });
  }

  toggleSidebar(): void {
    this.sidebarOpen.update(v => !v);
  }

  onMessageSent(): void {
    setTimeout(() => {
      if (this.sidebar) this.sidebar.refreshThreads();
    }, 500);
  }
}
