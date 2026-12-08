import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth-guard';
import { Login } from './features/login/login';
import { Shell } from './layout/shell/shell';
import { Dashboard } from './features/dashboard/dashboard';
import { InvoiceList } from './features/invoices/invoice-list/invoice-list';
import { Brands } from './features/brands/brands';
import { Products } from './features/products/products';
import { StockIn } from './features/stock-in/stock-in';
import { Settings } from './features/settings/settings';
import { Users } from './features/users/users';
import { Salesmen } from './features/salesmen/salesmen';
import { InvoiceReport } from './features/invoice-report/invoice-report';

export const routes: Routes = [
  { path: 'login', component: Login },
  {
    path: '',
    component: Shell,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', component: Dashboard },
      { path: 'invoices', component: InvoiceList },
      { path: 'invoices/create', component: InvoiceList },
      { path: 'brands', component: Brands },
      { path: 'products', component: Products },
      { path: 'users', component: Users },
      { path: 'salesmen', component: Salesmen },
      { path: 'stock-in', component: StockIn },
      { path: 'settings', component: Settings },
      { path: 'invoice-report', component: InvoiceReport }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];
