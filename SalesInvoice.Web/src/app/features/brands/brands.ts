import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import Swal from 'sweetalert2';

@Component({ selector: 'app-brands', imports: [FormsModule], templateUrl: './brands.html', styleUrl: './brands.scss' })
export class Brands implements OnInit {
  private http = inject(HttpClient);
  readonly brands = signal<any[]>([]);
  readonly message = signal('');
  brandName = '';

  searchTerm = '';
  pageSize = 10;
  page = 1;

  ngOnInit() { this.load(); }

  load() {
    this.http.get<any[]>(`${environment.apiUrl}/api/Brands`).subscribe(rows => {
      this.brands.set(rows);
      if (this.page > this.totalPages) this.page = this.totalPages;
    });
  }

  private alert(title: string, icon: 'success' | 'error' | 'warning' | 'info' = 'info') {
    return Swal.fire({
      title,
      icon,
      customClass: { popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text', confirmButton: 'si-blue-confirm' }
    });
  }

  addBrand() {
    const name = this.brandName.trim();
    if (!name) { void this.alert('Brand name is required.', 'warning'); return; }
    if (this.brands().some(row => row.name?.trim().toLowerCase() === name.toLowerCase())) {
      void this.alert(`Brand '${name}' already exists.`, 'warning'); return;
    }

    this.http.post(`${environment.apiUrl}/api/Brands`, { name }).subscribe({
      next: () => {
        this.brandName = '';
        this.message.set(`Brand '${name}' added successfully.`);
        this.load();
        void this.alert(`Brand '${name}' added successfully.`, 'success');
      },
      error: err => {
        const text = err.error?.message || 'Brand could not be added.';
        this.message.set(text);
        void this.alert(text, 'error');
      }
    });
  }

  async deleteBrand(id: number) {
    const result = await Swal.fire({
      title: 'Delete this brand?',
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

    this.http.delete(`${environment.apiUrl}/api/Brands/${id}`).subscribe({
      next: () => {
        this.message.set('Brand deleted successfully.');
        this.load();
        void this.alert('Brand deleted successfully.', 'success');
      },
      error: err => void this.alert(err.error?.message || 'Brand could not be deleted.', 'error')
    });
  }

  downloadTemplate() {
    this.http.get(`${environment.apiUrl}/api/Brands/template`, { responseType: 'blob' }).subscribe(blob => {
      const link = document.createElement('a'); link.href = URL.createObjectURL(blob); link.download = 'Brands_Template.xlsx'; link.click(); URL.revokeObjectURL(link.href);
    });
  }

  upload(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const form = new FormData(); form.append('file', file);
    this.http.post<any>(`${environment.apiUrl}/api/Brands/upload`, form).subscribe({
      next: result => {
        const text = `Added: ${result.added}; Skipped duplicates: ${result.skipped}`;
        this.message.set(text);
        void this.alert(text, 'success');
        this.load();
      },
      error: err => void this.alert(err.error?.message || 'Excel upload failed.', 'error')
    });
  }

  get filteredBrands(): any[] {
    const term = this.searchTerm.trim().toLowerCase();
    if (!term) return this.brands();
    return this.brands().filter(row => row.name?.toLowerCase().includes(term));
  }

  get pagedBrands(): any[] {
    const start = (this.page - 1) * this.pageSize;
    return this.filteredBrands.slice(start, start + this.pageSize);
  }

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.filteredBrands.length / this.pageSize));
  }

  get pages(): number[] {
    return Array.from({ length: this.totalPages }, (_, index) => index + 1);
  }

  onSearchChange() { this.page = 1; }

  onPageSizeChange() { this.page = 1; }

  goToPage(page: number) {
    this.page = Math.min(Math.max(page, 1), this.totalPages);
  }
}
