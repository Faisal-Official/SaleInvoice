import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import Swal from 'sweetalert2';
import { TablePagination } from '../../core/utils/table-pagination';

@Component({ selector: 'app-salesmen', imports: [FormsModule], templateUrl: './salesmen.html', styleUrl: './salesmen.scss' })
export class Salesmen extends TablePagination implements OnInit {
  private http = inject(HttpClient);
  readonly salesmen = signal<any[]>([]);
  readonly message = signal('');
  editingId: number | null = null;
  model: any = { name: '', phone: '', isActive: true };

  ngOnInit() { this.load(); }
  load() {
    this.http.get<any[]>(`${environment.apiUrl}/api/SalesMen/all`).subscribe({
      next: rows => this.salesmen.set(rows),
      error: err => this.message.set(err.error?.message || 'Salesmen could not be loaded.')
    });
  }

  private alert(title: string, icon: 'success' | 'error' | 'warning' | 'info' = 'info') {
    return Swal.fire({
      title,
      icon,
      customClass: { popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text', confirmButton: 'si-blue-confirm' }
    });
  }

  save() {
    const name = this.model.name.trim();
    if (!name) { void this.alert('Salesman name is required.', 'warning'); return; }

    if (!this.editingId && this.salesmen().some(row => row.name?.trim().toLowerCase() === name.toLowerCase())) {
      void this.alert(`Salesman '${name}' already exists.`, 'warning'); return;
    }

    const payload = { id: this.editingId || 0, name, phone: this.model.phone, isActive: this.model.isActive };
    const request = this.editingId
      ? this.http.put(`${environment.apiUrl}/api/SalesMen/${this.editingId}`, payload)
      : this.http.post(`${environment.apiUrl}/api/SalesMen`, payload);

    request.subscribe({
      next: () => {
        const text = this.editingId ? 'Salesman updated.' : 'Salesman added.';
        this.message.set(text);
        this.reset();
        this.load();
        void this.alert(text, 'success');
      },
      error: err => void this.alert(err.error?.message || 'Salesman could not be saved.', 'error')
    });
  }

  edit(row: any) { this.editingId = row.id; this.model = { name: row.name, phone: row.phone || '', isActive: row.isActive }; }

  async delete(row: any) {
    const result = await Swal.fire({
      title: `Delete salesman '${row.name}'?`,
      text: 'This action cannot be undone.',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonText: 'Yes, delete',
      cancelButtonText: 'Cancel',
      customClass: { popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text', confirmButton: 'si-blue-confirm', cancelButton: 'si-blue-cancel' }
    });
    if (!result.isConfirmed) return;

    this.http.delete(`${environment.apiUrl}/api/SalesMen/${row.id}`).subscribe({
      next: () => {
        this.salesmen.update(rows => rows.filter(item => item.id !== row.id));
        const text = `Salesman '${row.name}' deleted successfully.`;
        this.message.set(text);
        if (this.editingId === row.id) this.reset();
        this.load();
        void this.alert(text, 'success');
      },
      error: err => void this.alert(err.error?.message || 'Salesman could not be deleted.', 'error')
    });
  }

  reset() { this.editingId = null; this.model = { name: '', phone: '', isActive: true }; }
}
