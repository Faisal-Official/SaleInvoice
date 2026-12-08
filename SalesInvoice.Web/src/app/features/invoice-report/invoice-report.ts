import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { DatePipe, DecimalPipe } from '@angular/common';
import { DomSanitizer } from '@angular/platform-browser';
import { environment } from '../../../environments/environment';
import { TablePagination } from '../../core/utils/table-pagination';

@Component({
  selector: 'app-invoice-report',
  imports: [FormsModule, DatePipe, DecimalPipe],
  templateUrl: './invoice-report.html',
  styleUrl: './invoice-report.scss',
})
export class InvoiceReport extends TablePagination implements OnInit {
  private http = inject(HttpClient);
  readonly invoices = signal<any[]>([]);
  readonly printOpen = signal(false);
  readonly printUrl = signal<any>(null);
  private rawPrintUrl: string | null = null;
  fromDate = '';
  toDate = '';
  format = 1;
  paper = 'A4';

  constructor(private sanitizer: DomSanitizer) {
    super();
  }

  ngOnInit() {
    const today = new Date();
    const monthStart = new Date(today.getFullYear(), today.getMonth(), 1);
    this.fromDate = monthStart.toISOString().slice(0, 10);
    this.toDate = today.toISOString().slice(0, 10);
    this.load();
  }

  load() {
    let url = `${environment.apiUrl}/api/Invoices`;
    const params: string[] = [];
    if (this.fromDate) params.push(`fromDate=${this.fromDate}`);
    if (this.toDate) params.push(`toDate=${this.toDate}`);
    if (params.length) url += `?${params.join('&')}`;
    this.http.get<any[]>(url).subscribe(rows => this.invoices.set(rows));
  }

  get totalValue() {
    return this.invoices().reduce((sum, row) => sum + Number(row.grandTotal || 0), 0);
  }

  downloadBulkPdf() {
    const url = `${environment.apiUrl}/api/Invoices/bulk/pdf?fromDate=${this.fromDate}&toDate=${this.toDate}&format=${this.format}&paper=${this.paper}`;
    this.download(url, `Invoices-${this.fromDate}-to-${this.toDate}.pdf`, 'application/pdf');
  }

  downloadBulkExcel() {
    const url = `${environment.apiUrl}/api/Invoices/bulk/excel?fromDate=${this.fromDate}&toDate=${this.toDate}`;
    this.download(url, `Invoices-${this.fromDate}-to-${this.toDate}.xlsx`, 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet');
  }

  openPrintPreview() {
    const url = `${environment.apiUrl}/api/Invoices/bulk/pdf?fromDate=${this.fromDate}&toDate=${this.toDate}&format=${this.format}&paper=${this.paper}`;
    this.http.get(url, { responseType: 'blob' }).subscribe(blob => {
      if (this.rawPrintUrl) URL.revokeObjectURL(this.rawPrintUrl);
      this.rawPrintUrl = URL.createObjectURL(blob);
      this.printUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPrintUrl));
      this.printOpen.set(true);
    });
  }

  printPreview() {
    if (!this.rawPrintUrl) return;
    const frame = document.createElement('iframe');
    frame.style.display = 'none';
    frame.src = this.rawPrintUrl;
    document.body.appendChild(frame);
    frame.onload = () => {
      frame.contentWindow?.focus();
      frame.contentWindow?.print();
      setTimeout(() => frame.remove(), 1000);
    };
  }

  closePrintPreview() {
    this.printOpen.set(false);
    if (this.rawPrintUrl) {
      URL.revokeObjectURL(this.rawPrintUrl);
      this.rawPrintUrl = null;
      this.printUrl.set(null);
    }
  }

  private download(url: string, filename: string, contentType: string) {
    this.http.get(url, { responseType: 'blob' }).subscribe(blob => {
      const link = document.createElement('a');
      link.href = URL.createObjectURL(blob);
      link.download = filename;
      link.click();
      URL.revokeObjectURL(link.href);
    });
  }
}
