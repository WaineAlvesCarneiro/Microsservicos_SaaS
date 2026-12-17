import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard } from './core/guards/auth-guard';
import { LayoutComponent } from './core/layout/layout.component';

const routes: Routes = [
  { path: 'login', loadChildren: () => import('./pages/login/login-module').then(m => m.LoginModule) },
  { path: 'definir-senha', loadChildren: () => import('./pages/login/definir-senha/definir-senha-module').then(m => m.DefinirSenhaModule) },
  { path: '', redirectTo: '/login', pathMatch: 'full' },

  {
    path: '',
    component: LayoutComponent,
    canActivate: [AuthGuard],
    children: [
      { path: 'dashboard', loadChildren: () => import('./pages/dashboard/dashboard.module').then(m => m.DashboardModule) },
      { path: 'tenancys', loadChildren: () => import('./pages/tenancys/tenancys-module').then(m => m.TenancysModule) },
      { path: 'usuarios', loadChildren: () => import('./pages/usuarios/usuarios-module').then(m => m.UsuariosModule) }
    ]
  }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule {}
