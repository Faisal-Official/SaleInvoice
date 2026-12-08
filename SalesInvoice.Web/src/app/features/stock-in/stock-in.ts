import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { environment } from '../../../environments/environment';
import { TablePagination } from '../../core/utils/table-pagination';

@Component({ selector: 'app-stock-in', imports: [FormsModule, DatePipe], templateUrl: './stock-in.html', styleUrl: './stock-in.scss' })
export class StockIn extends TablePagination implements OnInit {
  private http = inject(HttpClient);
  readonly rows = signal<any[]>([]);
  readonly message = signal('');
  products: any[] = [];
  brands: any[] = [];
  model: any = { stockInDate: new Date().toISOString().slice(0,10), productId: null, brandId: null, quantity: 1, remarks: '' };

  ngOnInit() {
    this.http.get<any[]>(`${environment.apiUrl}/api/Products`).subscribe(rows => this.products = rows);
    this.http.get<any[]>(`${environment.apiUrl}/api/Brands`).subscribe(rows => this.brands = rows);
    this.load();
  }
  load() { this.http.get<any[]>(`${environment.apiUrl}/api/StockIns`).subscribe(rows => this.rows.set(rows)); }
  submit() {
    this.http.post(`${environment.apiUrl}/api/StockIns`, this.model).subscribe({ next: () => { this.message.set('Stock entry saved'); this.model.quantity = 1; this.model.remarks = ''; this.load(); }, error: err => this.message.set(err.error?.message || 'Could not save stock') });
  }
}
