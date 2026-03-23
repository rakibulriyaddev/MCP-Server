import { Component, OnInit, inject, output, input, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ThreadService } from '../../services/thread.service';
import { Thread } from '../../models/thread.model';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.scss'
})
export class SidebarComponent implements OnInit {
  private threadService = inject(ThreadService);

  userId = input.required<string>();
  activeThreadId = input<string | null>(null);
  threadSelected = output<Thread>();
  threadDeleted = output<string>();
  newChatClicked = output<void>();

  threads = signal<Thread[]>([]);
  loading = signal(false);

  ngOnInit(): void {
    this.loadThreads();
  }

  loadThreads(): void {
    this.loading.set(true);
    this.threadService.getThreads(this.userId()).subscribe({
      next: threads => {
        this.threads.set(threads);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  selectThread(thread: Thread): void {
    this.threadSelected.emit(thread);
  }

  deleteThread(event: MouseEvent, thread: Thread): void {
    event.stopPropagation();
    this.threadService.deleteThread(thread.id).subscribe({
      next: () => {
        this.threads.update(list => list.filter(t => t.id !== thread.id));
        this.threadDeleted.emit(thread.id);
      }
    });
  }

  newChat(): void {
    this.newChatClicked.emit();
  }

  refreshThreads(): void {
    this.loadThreads();
  }
}
