import { Component, EventEmitter, Input, Output, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { DecimalPipe } from '@angular/common';
import { environment } from '../../../../environments/environment';

@Component({ selector: 'app-invoice-create', imports: [FormsModule, DecimalPipe], templateUrl: './invoice-create.html', styleUrl: './invoice-create.scss' })
export class InvoiceCreate implements OnInit {
  @Output() saved = new EventEmitter<any>();
  @Output() cancelled = new EventEmitter<void>();
  @Input() invoice: any = null;

  private http = inject(HttpClient);
  salesMen: any[] = [];
  payments: any[] = [];
  products: any[] = [];
  brands: any[] = [];
  readonly error = signal('');

  model: any = {
    invoiceDate: new Date().toISOString().slice(0, 10),
    salesManId: null,
    paymentMethodId: null,
    discount: 0,
    tax: 0,
    remarks: '',
    items: [{ productId: null, brandId: null, quantity: 1, rate: 0 }]
  };

  ngOnInit() {
    this.http.get<any[]>(`${environment.apiUrl}/api/SalesMen`).subscribe(rows => this.salesMen = rows);
    this.http.get<any[]>(`${environment.apiUrl}/api/PaymentMethods`).subscribe(rows => this.payments = rows);
    this.http.get<any[]>(`${environment.apiUrl}/api/Products`).subscribe(rows => this.products = rows);
    this.http.get<any[]>(`${environment.apiUrl}/api/Brands`).subscribe(rows => this.brands = rows);

    if (this.invoice) {
      this.model = {
        invoiceDate: String(this.invoice.invoiceDate).slice(0, 10),
        salesManId: this.invoice.salesManId,
        paymentMethodId: this.invoice.paymentMethodId,
        discount: this.invoice.discount,
        tax: this.invoice.tax,
        remarks: this.invoice.remarks || '',
        items: this.invoice.items.map((item: any) => ({
          productId: item.productId,
          brandId: item.brandId,
          quantity: item.quantity,
          rate: item.rate
        }))
      };
    }
  }

  addItem() { this.model.items.push({ productId: null, brandId: null, quantity: 1, rate: 0 }); }
  removeItem(index: number) { if (this.model.items.length > 1) this.model.items.splice(index, 1); }

  get subtotal() { return this.model.items.reduce((sum: number, item: any) => sum + Number(item.quantity || 0) * Number(item.rate || 0), 0); }
  get grandTotal() { return this.subtotal - Number(this.model.discount || 0) + Number(this.model.tax || 0); }

  submit() {
    this.error.set('');
    const body = { ...this.model, invoiceDate: new Date(this.model.invoiceDate).toISOString() };

    const request = this.invoice
      ? this.http.put<any>(`${environment.apiUrl}/api/Invoices/${this.invoice.id}`, body)
      : this.http.post<any>(`${environment.apiUrl}/api/Invoices`, body);

    request.subscribe({
      next: invoice => this.saved.emit(invoice),
      error: err => this.error.set(err.error?.message || 'Invoice could not be saved')
    });
  }
}
