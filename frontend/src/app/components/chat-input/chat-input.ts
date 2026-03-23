import { Component, output, input, signal, ElementRef, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-chat-input',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './chat-input.html',
  styleUrl: './chat-input.scss'
})
export class ChatInputComponent {
  disabled = input(false);
  messageSent = output<string>();

  @ViewChild('textarea') textarea!: ElementRef<HTMLTextAreaElement>;

  text = signal('');

  onInput(event: Event): void {
    const el = event.target as HTMLTextAreaElement;
    this.text.set(el.value);
    this.autoResize(el);
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.send();
    }
  }

  send(): void {
    const content = this.text().trim();
    if (!content || this.disabled()) return;
    this.messageSent.emit(content);
    this.text.set('');
    if (this.textarea) {
      this.textarea.nativeElement.value = '';
      this.textarea.nativeElement.style.height = 'auto';
    }
  }

  private autoResize(el: HTMLTextAreaElement): void {
    el.style.height = 'auto';
    el.style.height = Math.min(el.scrollHeight, 200) + 'px';
  }
}
