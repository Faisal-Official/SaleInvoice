import { Component, inject, signal, OnInit } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { AuthService } from '../../core/services/auth';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.html',
  styleUrl: './shell.scss'
})
export class Shell implements OnInit {
  readonly auth = inject(AuthService);
  readonly sidebarOpen = signal(false);
  readonly transactionOpen = signal(false);
  readonly setupOpen = signal(true);
  readonly reportsOpen = signal(false);
  companyName = '';
  logoUrl = '';

  constructor(private http: HttpClient) {}

  ngOnInit() {
    this.loadCompanySettings();
  }

  loadCompanySettings() {
    this.http.get<any>(`${environment.apiUrl}/api/CompanySettings`).subscribe(settings => {
      this.companyName = settings.companyName || 'Sales Invoice';
      this.logoUrl = settings.logoUrl
        ? `${environment.apiUrl}${settings.logoUrl}`
        : '';
    });
  }

  toggleSidebar() {
    this.sidebarOpen.update(value => !value);
  }

  closeSidebar() {
    this.sidebarOpen.set(false);
  }

  toggleTransaction() {
    const isOpen = this.transactionOpen();
    this.transactionOpen.set(!isOpen);
    if (!isOpen) {
      this.setupOpen.set(false);
      this.reportsOpen.set(false);
    }
  }

  toggleSetup() {
    const isOpen = this.setupOpen();
    this.setupOpen.set(!isOpen);
    if (!isOpen) {
      this.transactionOpen.set(false);
      this.reportsOpen.set(false);
    }
  }

  toggleReports() {
    const isOpen = this.reportsOpen();
    this.reportsOpen.set(!isOpen);
    if (!isOpen) {
      this.setupOpen.set(false);
      this.transactionOpen.set(false);
    }
  }
}
