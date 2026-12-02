import { Component, computed, inject, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { Subscription } from 'rxjs';
import { navigationFor } from '../../core/layout/navigation';
import { SessionService } from '../../core/services/session.service';
import { ChatService } from '../../services/chat';
import { PageHeaderComponent } from '../../shared/page-header/page-header.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [MatCardModule, MatIconModule, RouterLink, PageHeaderComponent],
  templateUrl: './home.component.html',
  styleUrls: ['./home.component.scss']
})
export class HomeComponent implements OnInit, OnDestroy {
  private readonly session = inject(SessionService);
  private readonly chatService = inject(ChatService);
  private readonly http = inject(HttpClient);
  private readonly cdr = inject(ChangeDetectorRef);
  private gatewayUrl = 'http://localhost:5107';

  public unreadMessagesCount = 0;
  private unreadSub?: Subscription;

  ngOnInit(): void {
    this.chatService.startConnection();

    // 1. Direktno povlačimo tačan broj sa API-ja i ignorišemo greške servisa u malim/velikim slovima
    this.fetchUnreadDirectly();

    // 2. Slušamo SignalR i promene brojača u realnom vremenu bez uslova koji blokiraju nulu
    this.unreadSub = this.chatService.unreadCount$.subscribe((count) => {
      if (typeof count === 'number' && count >= 0) {
        this.unreadMessagesCount = count;
        this.cdr.detectChanges();
      }
    });
  }

  private fetchUnreadDirectly(): void {
    const token = localStorage.getItem('auth_token') || '';
    const headers = new HttpHeaders({ 'Authorization': `Bearer ${token}` });

    this.http.get<any[]>(`${this.gatewayUrl}/api/chat/conversations`, { headers }).subscribe({
      next: (conversations) => {
        if (conversations && Array.isArray(conversations)) {
          const total = conversations.reduce((sum, c) => {
            const count = c.unreadCount ?? c.UnreadCount ?? 0;
            return sum + Number(count);
          }, 0);

          this.unreadMessagesCount = total;
          this.chatService.updateUnreadCount(total);
          this.cdr.detectChanges();
        }
      },
      error: (err) => console.error('Greška pri dovlačenju konverzacija na home:', err)
    });
  }

  ngOnDestroy(): void {
    if (this.unreadSub) {
      this.unreadSub.unsubscribe();
    }
  }

  protected readonly greeting = computed(() => {
    const user = this.session.user();
    const name = user?.firstName || this.session.displayName();
    return name ? `Welcome back, ${name}` : 'Welcome to JobHub';
  });

  protected readonly subtitle = computed(() => {
    switch (this.session.role()) {
      case 'Candidate': return 'Find your next role and keep track of your applications.';
      case 'Employer': return 'Post jobs, review applications, and reach out to candidates.';
      case 'Admin': return 'Manage user accounts and review platform activity.';
      default: return 'Pick a section to get started.';
    }
  });

  protected readonly quickLinks = computed(() =>
    navigationFor(this.session.role()).filter(item => item.link !== '/')
  );
}
