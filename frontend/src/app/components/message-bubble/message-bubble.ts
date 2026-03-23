import { Component, input, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Message } from '../../models/message.model';

interface ContentSegment {
  type: 'text' | 'url';
  value: string;
}

@Component({
  selector: 'app-message-bubble',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './message-bubble.html',
  styleUrl: './message-bubble.scss'
})
export class MessageBubbleComponent {
  message = input.required<Message>();

  segments = computed<ContentSegment[]>(() => {
    const content = this.message().content;
    const urlRegex = /(https?:\/\/[^\s<>"{}|\\^`[\]]+)/gi;
    const parts: ContentSegment[] = [];
    let lastIndex = 0;
    let match: RegExpExecArray | null;

    while ((match = urlRegex.exec(content)) !== null) {
      if (match.index > lastIndex) {
        parts.push({ type: 'text', value: content.slice(lastIndex, match.index) });
      }
      parts.push({ type: 'url', value: match[1] });
      lastIndex = match.index + match[1].length;
    }

    if (lastIndex < content.length) {
      parts.push({ type: 'text', value: content.slice(lastIndex) });
    }

    return parts;
  });
}
