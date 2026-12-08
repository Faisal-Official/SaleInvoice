import { Component, inject, OnInit, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { environment } from '../../../environments/environment';

@Component({ selector: 'app-dashboard', imports: [RouterLink, DatePipe, DecimalPipe], templateUrl: './dashboard.html', styleUrl: './dashboard.scss' })
export class Dashboard implements OnInit {
  private http = inject(HttpClient);
  readonly invoices = signal<any[]>([]);
  readonly count = signal(0);
  readonly total = signal(0);
  readonly todayCount = signal(0);
  readonly loading = signal(true);

  ngOnInit() {
    this.http.get<any[]>(`${environment.apiUrl}/api/Invoices`).subscribe(rows => {
      this.invoices.set(rows.slice(0, 5));
      this.count.set(rows.length);
      this.total.set(rows.reduce((sum, row) => sum + Number(row.grandTotal || 0), 0));
      const today = new Date().toISOString().slice(0, 10);
      this.todayCount.set(rows.filter(row => String(row.invoiceDate).slice(0, 10) === today).length);
      this.loading.set(false);
    });
  }
}
