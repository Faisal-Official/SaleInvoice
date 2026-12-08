import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../environments/environment';

@Component({ selector: 'app-masters', imports: [FormsModule], templateUrl: './masters.html', styleUrl: './masters.scss' })
export class Masters implements OnInit {
  private http = inject(HttpClient);
  readonly brands = signal<any[]>([]);
  readonly products = signal<any[]>([]);
  readonly message = signal('');
  brandName = '';
  productName = '';
  productDescription = '';

  ngOnInit() { this.load(); }
  load() {
    this.http.get<any[]>(`${environment.apiUrl}/api/Brands`).subscribe(rows => this.brands.set(rows));
    this.http.get<any[]>(`${environment.apiUrl}/api/Products`).subscribe(rows => this.products.set(rows));
  }

  addBrand() {
    const name = this.brandName.trim();
    if (!name) {
      window.alert('Brand name is required.');
      return;
    }

    const exists = this.brands().some(x => x.name?.trim().toLowerCase() === name.toLowerCase());
    if (exists) {
      window.alert(`Brand '${name}' already exists. Duplicate brands will not be added.`);
      return;
    }

    this.http.post(`${environment.apiUrl}/api/Brands`, { name }).subscribe({
      next: () => {
        this.brandName = '';
        this.message.set(`Brand '${name}' added successfully.`);
        window.alert(this.message());
        this.load();
      },
      error: err => {
        const message = err.error?.message || `Brand '${name}' already exists.`;
        this.message.set(message);
        window.alert(message);
      }
    });
  }
  addProduct() {
    const name = this.productName.trim();
    if (!name) {
      window.alert('Product or size name is required.');
      return;
    }

    const exists = this.products().some(x => x.name?.trim().toLowerCase() === name.toLowerCase());
    if (exists) {
      window.alert(`Product '${name}' already exists. Duplicate products will not be added.`);
      return;
    }

    this.http.post(`${environment.apiUrl}/api/Products`, {
      name,
      description: this.productDescription
    }).subscribe({
      next: () => {
        this.productName = '';
        this.productDescription = '';
        this.message.set(`Product '${name}' added successfully.`);
        window.alert(this.message());
        this.load();
      },
      error: err => {
        const message = err.error?.message || `Product '${name}' already exists.`;
        this.message.set(message);
        window.alert(message);
      }
    });
  }
  deleteBrand(id: number) { this.http.delete(`${environment.apiUrl}/api/Brands/${id}`).subscribe(() => this.load()); }
  deleteProduct(id: number) { this.http.delete(`${environment.apiUrl}/api/Products/${id}`).subscribe(() => this.load()); }

  downloadTemplate(type: 'Brands' | 'Products') {
    this.http.get(`${environment.apiUrl}/api/${type}/template`, { responseType: 'blob' }).subscribe(blob => {
      const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = `${type}_Template.xlsx`; a.click(); URL.revokeObjectURL(a.href);
    });
  }

  upload(type: 'Brands' | 'Products', event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;

    const form = new FormData();
    form.append('file', file);

    this.http.post<any>(`${environment.apiUrl}/api/${type}/upload`, form).subscribe({
      next: result => {
        const addedNames = (result.addedNames as string[] | undefined)?.join(', ') || 'None';
        const skippedNames = (result.skippedNames as string[] | undefined)?.join(', ') || 'None';
        const summary = `${type} upload completed.\nAdded (${result.added}): ${addedNames}\nDuplicate/skipped (${result.skipped}): ${skippedNames}`;
        this.message.set(summary);
        window.alert(summary);
        this.load();
      },
      error: err => {
        const message = err.error?.message || `${type} Excel upload failed.`;
        this.message.set(message);
        window.alert(message);
      }
    });
  }
}
