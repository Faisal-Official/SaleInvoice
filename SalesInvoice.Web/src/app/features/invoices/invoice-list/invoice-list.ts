import { Component, inject, OnInit, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { environment } from '../../../../environments/environment';
import { InvoiceCreate } from '../invoice-create/invoice-create';
import { DatePipe, DecimalPipe } from '@angular/common';
import { DomSanitizer } from '@angular/platform-browser';
import { FormsModule } from '@angular/forms';
import Swal from 'sweetalert2';
import { TablePagination } from '../../../core/utils/table-pagination';

@Component({
  selector: 'app-invoice-list',
  imports: [DatePipe, DecimalPipe, FormsModule, InvoiceCreate],
  templateUrl: './invoice-list.html',
  styleUrl: './invoice-list.scss',
})
export class InvoiceList extends TablePagination implements OnInit {
  private http = inject(HttpClient);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  readonly invoices = signal<any[]>([]);
  readonly showCreate = signal(false);
  readonly successMessage = signal('');
  readonly editingInvoice = signal<any>(null);
  readonly actionMessage = signal('');
  readonly deletingId = signal<number | null>(null);
  readonly printOpen = signal(false);
  readonly printUrl = signal<any>(null);
  readonly previewInvoice = signal<any>(null);
  readonly viewOpen = signal(false);
  readonly viewingInvoice = signal<any>(null);
  format = 1;
  paper = 'A4';
  private rawPrintUrl: string | null = null;

  constructor(private sanitizer: DomSanitizer) {
    super();
  }

  ngOnInit() {
    this.load();
    this.showCreate.set(this.route.snapshot.url.some(segment => segment.path === 'create'));
  }

  openCreate() {
    this.successMessage.set('');
    this.editingInvoice.set(null);
    this.showCreate.set(true);
    this.router.navigate(['/invoices/create'], { replaceUrl: true });
  }

  openEdit(invoice: any) {
    this.actionMessage.set('');

    this.http.get<any>(`${environment.apiUrl}/api/Invoices/${invoice.id}`).subscribe({
      next: detail => {
        this.editingInvoice.set(detail);
        this.showCreate.set(true);
        this.router.navigate(['/invoices/create'], { replaceUrl: true });
      },
      error: err => {
        const message = err.error?.message || 'Invoice details could not be loaded.';
        this.actionMessage.set(message);
        void this.alert(message, 'error');
      }
    });
  }

  closeCreate() {
    this.editingInvoice.set(null);
    this.showCreate.set(false);
    this.router.navigate(['/invoices'], { replaceUrl: true });
  }

  get totalValue(): number {
    return this.invoices().reduce((sum, row) => sum + Number(row.grandTotal || 0), 0);
  }

  invoiceSaved(invoice: any) {
    const action = this.editingInvoice() ? 'updated' : 'created';
    this.successMessage.set(`Invoice ${invoice.invoiceNumber} ${action} successfully.`);
    this.editingInvoice.set(null);
    this.showCreate.set(false);
    this.router.navigate(['/invoices'], { replaceUrl: true });
    this.load();
  }

  load() {
    this.http.get<any[]>(`${environment.apiUrl}/api/Invoices`).subscribe(rows => this.invoices.set(rows));
  }

  private alert(title: string, icon: 'success' | 'error' | 'warning' | 'info' = 'info') {
    return Swal.fire({
      title,
      icon,
      customClass: { popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text', confirmButton: 'si-blue-confirm' }
    });
  }

  async deleteInvoice(invoice: any) {
    const result = await Swal.fire({
      title: `Delete invoice ${invoice.invoiceNumber}?`,
      text: 'This action cannot be undone.',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonText: 'Yes, delete',
      cancelButtonText: 'Cancel',
      customClass: { popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text', confirmButton: 'si-blue-confirm', cancelButton: 'si-blue-cancel' }
    });
    if (!result.isConfirmed) return;

    this.deletingId.set(invoice.id);
    this.actionMessage.set('');

    this.http.delete(`${environment.apiUrl}/api/Invoices/${invoice.id}`).subscribe({
      next: () => {
        this.deletingId.set(null);
        const text = `Invoice ${invoice.invoiceNumber} deleted successfully.`;
        this.successMessage.set(text);
        this.load();
        void this.alert(text, 'success');
      },
      error: err => {
        this.deletingId.set(null);
        const message = err.error?.message || 'Invoice could not be deleted.';
        this.actionMessage.set(message);
        void this.alert(message, 'error');
      }
    });
  }

  download(url: string, filename: string) {
    this.http.get(url, { responseType: 'blob' }).subscribe(blob => {
      const link = document.createElement('a');
      link.href = URL.createObjectURL(blob);
      link.download = filename;
      link.click();
      URL.revokeObjectURL(link.href);
    });
  }

  pdf(invoice: any) {
    this.openPrintPreview(invoice);
  }

  openPrintPreview(invoice: any) {
    this.previewInvoice.set(invoice);
    this.format = 1;
    this.paper = 'A4';
    const url = `${environment.apiUrl}/api/Invoices/${invoice.id}/pdf?format=${this.format}&paper=${this.paper}`;
    this.loadPrintPreview(url);
  }

  changePrintOptions(invoice: any) {
    const url = `${environment.apiUrl}/api/Invoices/${invoice.id}/pdf?format=${this.format}&paper=${this.paper}`;
    this.loadPrintPreview(url);
  }

  private loadPrintPreview(url: string) {
    this.http.get(url, { responseType: 'blob' }).subscribe(blob => {
      if (this.rawPrintUrl) URL.revokeObjectURL(this.rawPrintUrl);
      this.rawPrintUrl = URL.createObjectURL(blob);
      this.printUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPrintUrl));
      this.printOpen.set(true);
    });
  }

  downloadPrintPreview(invoice: any) {
    const url = `${environment.apiUrl}/api/Invoices/${invoice.id}/pdf?format=${this.format}&paper=${this.paper}`;
    this.download(url, `Invoice-${invoice.invoiceNumber}-${this.paper}.pdf`);
  }

  excel(invoice: any) {
    this.download(`${environment.apiUrl}/api/Invoices/${invoice.id}/excel`, `Invoice-${invoice.invoiceNumber}.xlsx`);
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
    this.previewInvoice.set(null);
    this.printOpen.set(false);
    if (this.rawPrintUrl) {
      URL.revokeObjectURL(this.rawPrintUrl);
      this.rawPrintUrl = null;
      this.printUrl.set(null);
    }
  }

  openView(invoice: any) {
    this.actionMessage.set('');
    this.http.get<any>(`${environment.apiUrl}/api/Invoices/${invoice.id}`).subscribe({
      next: detail => {
        this.viewingInvoice.set(detail);
        this.viewOpen.set(true);
      },
      error: err => {
        const message = err.error?.message || 'Invoice details could not be loaded.';
        this.actionMessage.set(message);
        void this.alert(message, 'error');
      }
    });
  }

  closeView() {
    this.viewOpen.set(false);
    this.viewingInvoice.set(null);
  }
}
