import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard } from '../../core/guards/auth-guard';

import { TenancyLista } from './tenancy-lista/tenancy-lista';
import { TenancyForm } from './tenancy-form/tenancy-form';

const routes: Routes = [
  { path: '', component: TenancyLista, canActivate: [AuthGuard] },
  { path: 'novo', component: TenancyForm, canActivate: [AuthGuard] },
  { path: ':id', component: TenancyForm, canActivate: [AuthGuard] }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class TenancysRoutingModule { }
