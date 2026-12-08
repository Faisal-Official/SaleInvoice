import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { environment } from '../../../environments/environment';
import Swal from 'sweetalert2';
import { TablePagination } from '../../core/utils/table-pagination';

@Component({ selector: 'app-users', imports: [FormsModule, DatePipe], templateUrl: './users.html', styleUrl: './users.scss' })
export class Users extends TablePagination implements OnInit {
  private http = inject(HttpClient);
  readonly users = signal<any[]>([]);
  readonly message = signal('');
  editingId: number | null = null;
  model: any = { fullName: '', username: '', password: '', isActive: true };

  ngOnInit() { this.load(); }
  load() {
    this.http.get<any[]>(`${environment.apiUrl}/api/Users`).subscribe({
      next: rows => this.users.set(rows),
      error: err => this.message.set(err.status === 404
        ? 'Users API is unavailable. Please restart the backend API.'
        : 'Users could not be loaded.')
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
    const fullName = this.model.fullName.trim();
    const username = this.model.username.trim();

    if (!fullName) { void this.alert('Full name is required.', 'warning'); return; }
    if (username.length < 3) { void this.alert('Username must be at least 3 characters.', 'warning'); return; }
    if (!this.editingId && (!this.model.password || this.model.password.length < 6)) {
      void this.alert('Password must be at least 6 characters.', 'warning'); return;
    }

    if (this.users().some(row => row.id !== this.editingId && row.username?.trim().toLowerCase() === username.toLowerCase())) {
      void this.alert(`Username '${username}' already exists.`, 'warning'); return;
    }

    const payload = { ...this.model, fullName, username };
    const request = this.editingId
      ? this.http.put<any>(`${environment.apiUrl}/api/Users/${this.editingId}`, payload)
      : this.http.post<any>(`${environment.apiUrl}/api/Users`, payload);

    request.subscribe({
      next: () => {
        const text = this.editingId ? 'User updated successfully.' : 'User created successfully.';
        this.message.set(text);
        this.reset();
        this.load();
        void this.alert(text, 'success');
      },
      error: err => void this.alert(err.error?.message || 'User could not be saved.', 'error')
    });
  }

  edit(user: any) {
    this.editingId = user.id;
    this.model = { fullName: user.fullName, username: user.username, password: user.plainPassword || '', isActive: user.isActive };
  }

  toggleActive(user: any) {
    const payload = { fullName: user.fullName, username: user.username, password: null, isActive: !user.isActive };
    this.http.put(`${environment.apiUrl}/api/Users/${user.id}`, payload).subscribe(() => this.load());
  }

  reset() { this.editingId = null; this.model = { fullName: '', username: '', password: '', isActive: true }; }

  async deleteUser(user: any) {
    const result = await Swal.fire({
      title: `Delete user '${user.fullName}'?`,
      text: 'This action cannot be undone.',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonText: 'Yes, delete',
      cancelButtonText: 'Cancel',
      customClass: { popup: 'si-blue-popup', title: 'si-blue-title', htmlContainer: 'si-blue-text', confirmButton: 'si-blue-confirm', cancelButton: 'si-blue-cancel' }
    });
    if (!result.isConfirmed) return;

    this.http.delete(`${environment.apiUrl}/api/Users/${user.id}`).subscribe({
      next: () => {
        this.users.update(rows => rows.filter(row => row.id !== user.id));
        if (this.editingId === user.id) this.reset();
        const text = `User '${user.fullName}' deleted successfully.`;
        this.message.set(text);
        this.load();
        void this.alert(text, 'success');
      },
      error: err => void this.alert(err.error?.message || 'User could not be deleted.', 'error')
    });
  }
}
