export class TablePagination {
  searchTerm = '';
  pageSize = 10;
  page = 1;

  filteredRows<T>(rows: T[], fields: (keyof T)[]): T[] {
    const term = this.searchTerm.trim().toLowerCase();
    if (!term) return rows;
    return rows.filter(row => fields.some(field =>
      String(row[field] ?? '').toLowerCase().includes(term)
    ));
  }

  pagedRows<T>(rows: T[], fields: (keyof T)[]): T[] {
    const filtered = this.filteredRows(rows, fields);
    const start = (this.page - 1) * this.pageSize;
    return filtered.slice(start, start + this.pageSize);
  }

  totalPages<T>(rows: T[], fields: (keyof T)[]): number {
    return Math.max(1, Math.ceil(this.filteredRows(rows, fields).length / this.pageSize));
  }

  pages<T>(rows: T[], fields: (keyof T)[]): number[] {
    return Array.from({ length: this.totalPages(rows, fields) }, (_, index) => index + 1);
  }

  showingStart<T>(rows: T[], fields: (keyof T)[]): number {
    const filtered = this.filteredRows(rows, fields);
    return filtered.length ? (this.page - 1) * this.pageSize + 1 : 0;
  }

  showingEnd<T>(rows: T[], fields: (keyof T)[]): number {
    const filtered = this.filteredRows(rows, fields);
    return Math.min(this.page * this.pageSize, filtered.length);
  }

  onSearchChange() { this.page = 1; }
  onPageSizeChange() { this.page = 1; }
  goToPage(page: number, totalPages: number) {
    this.page = Math.min(Math.max(page, 1), totalPages);
  }
}
