import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import Swal from 'sweetalert2';
import { TablePagination } from '../../core/utils/table-pagination';

@Component({ selector: 'app-products', imports: [FormsModule], templateUrl: './products.html', styleUrl: './products.scss' })
export class Products extends TablePagination implements OnInit {
  private http = inject(HttpClient);
  readonly products = signal<any[]>([]);
  readonly message = signal('');
  productName = '';
  productDescription = '';

  ngOnInit() { this.load(); }
  load() { this.http.get<any[]>(`${environment.apiUrl}/api/Products`).subscribe(rows => this.products.set(rows)); }

  private alert(title: string, icon: 'success' | 'error' | 'warning' | 'info' = 'info') {
    return Swal.fire({
      title,
      icon,
      customClass: { popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text', confirmButton: 'si-blue-confirm' }
    });
  }

  addProduct() {
    const name = this.productName.trim();
    if (!name) { void this.alert('Product or size name is required.', 'warning'); return; }
    if (this.products().some(row => row.name?.trim().toLowerCase() === name.toLowerCase())) {
      void this.alert(`Product '${name}' already exists.`, 'warning'); return;
    }

    this.http.post(`${environment.apiUrl}/api/Products`, { name, description: this.productDescription }).subscribe({
      next: () => {
        this.productName = '';
        this.productDescription = '';
        this.message.set(`Product '${name}' added successfully.`);
        this.load();
        void this.alert(`Product '${name}' added successfully.`, 'success');
      },
      error: err => {
        const text = err.error?.message || 'Product could not be added.';
        this.message.set(text);
        void this.alert(text, 'error');
      }
    });
  }

  async deleteProduct(id: number) {
    const result = await Swal.fire({
      title: 'Delete this product?',
      text: 'This action cannot be undone.',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonText: 'Yes, delete',
      cancelButtonText: 'Cancel',
      customClass: {
        popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text',
        confirmButton: 'si-blue-confirm', cancelButton: 'si-blue-cancel'
      }
    });

    if (!result.isConfirmed) return;

    this.http.delete(`${environment.apiUrl}/api/Products/${id}`).subscribe({
      next: () => {
        this.message.set('Product deleted successfully.');
        this.load();
        void this.alert('Product deleted successfully.', 'success');
      },
      error: err => void this.alert(err.error?.message || 'Product could not be deleted.', 'error')
    });
  }

  downloadTemplate() {
    this.http.get(`${environment.apiUrl}/api/Products/template`, { responseType: 'blob' }).subscribe(blob => {
      const link = document.createElement('a'); link.href = URL.createObjectURL(blob); link.download = 'Products_Template.xlsx'; link.click(); URL.revokeObjectURL(link.href);
    });
  }

  upload(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const form = new FormData(); form.append('file', file);
    this.http.post<any>(`${environment.apiUrl}/api/Products/upload`, form).subscribe({
      next: result => {
        const text = `Added: ${result.added}; Skipped duplicates: ${result.skipped}`;
        this.message.set(text);
        void this.alert(text, 'success');
        this.load();
      },
      error: err => void this.alert(err.error?.message || 'Excel upload failed.', 'error')
    });
  }
}
