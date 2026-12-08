import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

@Component({ selector: 'app-settings', imports: [FormsModule], templateUrl: './settings.html', styleUrl: './settings.scss' })
export class Settings implements OnInit {
  private http = inject(HttpClient);
  readonly message = signal('');
  model: any = { companyName: '', address: '', phone: '', email: '', termsAndConditions: '', warrantyText: '', logoUrl: '' };

  get logoUrl(): string {
    return this.model.logoUrl ? `${environment.apiUrl}${this.model.logoUrl}` : '';
  }

  ngOnInit() { this.load(); }
  load() { this.http.get<any>(`${environment.apiUrl}/api/CompanySettings`).subscribe(row => this.model = row); }

  save() {
    const body = { companyName: this.model.companyName, address: this.model.address, phone: this.model.phone, email: this.model.email, termsAndConditions: this.model.termsAndConditions, warrantyText: this.model.warrantyText };
    this.http.put<any>(`${environment.apiUrl}/api/CompanySettings`, body).subscribe({
      next: row => { this.model = row; this.message.set('Company settings saved successfully'); },
      error: err => this.message.set(err.error?.message || 'Company settings could not be saved')
    });
  }

  uploadLogo(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0]; if (!file) return;
    const form = new FormData(); form.append('file', file);
    this.http.post<any>(`${environment.apiUrl}/api/CompanySettings/logo`, form).subscribe({
      next: row => { this.model = row; this.message.set('Logo uploaded successfully'); },
      error: err => this.message.set(err.error?.message || 'Logo could not be uploaded')
    });
  }

  removeLogo() {
    this.http.delete<any>(`${environment.apiUrl}/api/CompanySettings/logo`).subscribe({
      next: row => { this.model = row; this.message.set('Logo removed successfully'); },
      error: err => this.message.set(err.error?.message || 'Logo could not be removed')
    });
  }
}
