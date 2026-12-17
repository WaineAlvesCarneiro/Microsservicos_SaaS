import { NgModule } from '@angular/core';
import { TenancyLista } from './tenancy-lista/tenancy-lista';
import { TenancyForm } from './tenancy-form/tenancy-form';
import { TenancysRoutingModule } from './tenancys-routing-module';
import { SharedModule } from '../../shared/shared-module';

@NgModule({
  declarations: [
    TenancyLista,
    TenancyForm
  ],
  imports: [
    TenancysRoutingModule,
    SharedModule
  ]
})
export class TenancysModule { }
