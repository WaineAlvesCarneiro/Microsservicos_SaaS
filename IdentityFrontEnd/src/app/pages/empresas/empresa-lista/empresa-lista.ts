import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { NotificationService } from '../../../shared/modals/notification/services/notification-service';
import { DialogService } from '../../../shared/modals/services/dialog-service';
import { EnumService } from '../../../shared/services/enum.service';
import { PaginatedResponse } from '../../../shared/models/paginated-response.model';
import { TenancyService } from '../services/tenancy-service';
import { Tenancy } from '../tenancy.model';

@Component({
  selector: 'app-tenancy-lista',
  templateUrl: './tenancy-lista.html',
  standalone: false,
  styleUrls: ['../../../shared/styles/lista-tabela.css']
})
export class TenancyLista implements OnInit {
  tenancys: Tenancy[] = [];
  totalCount: number = 0;
  pageIndex: number = 0;
  pageSize: number = 5;
  currentSearchRazaoSocial: string = '';
  currentSearchCnpj: string = '';
  orderBy: string = 'id';
  direction: string = 'ASC';

  tipoCondominioMap = new Map<number, string>();
  tipoTenancyAtivoMap = new Map<number, string>();

  constructor(
    private tenancyService: TenancyService,
    private router: Router,
    private notificationService: NotificationService,
    private dialogService: DialogService,
    private enumService: EnumService
  ) {}

  ngOnInit(): void {
    this.carregar();

    this.enumService.getTipoCondominioMap().subscribe(map => this.tipoCondominioMap = map);
    this.enumService.getTipoTenancyAtivoMap().subscribe(map => this.tipoTenancyAtivoMap = map);
  }

  getTipoCondominioLabel(value: number): string {
    return this.tipoCondominioMap.get(value) || '';
  }

  getTenancyAtivoLabel(value: number): string {
    return this.tipoTenancyAtivoMap.get(value) || '';
  }

  carregar(): void {
    this.tenancyService.getAllPage(this.pageIndex, this.pageSize, this.orderBy, this.direction,
      this.currentSearchRazaoSocial, this.currentSearchCnpj).subscribe({
      next: (res: PaginatedResponse<Tenancy>) => {
        if (res && res.sucesso) {
          this.tenancys = Array.isArray(res.dados.items) ? res.dados.items : [];
          this.totalCount = res.dados.totalCount;
          this.pageIndex = res.dados.pageIndex;
          this.pageSize = res.dados.pageSize;
        } else {
          this.notificationService.showError('Erro ao carregar tenancys.');
        }
      },
      error: (err) => {
        this.notificationService.showError('Erro ao carregar tenancys.');
        console.error(err);
      }
    });
  }

  onFiltersChange(filters: { searchRazaoSocial?: string; searchCnpj?: string; pageSize?: number }) {
    this.currentSearchRazaoSocial = filters.searchRazaoSocial || '';
    this.currentSearchCnpj = filters.searchCnpj || '';
    this.pageSize = filters.pageSize || this.pageSize;
    this.pageIndex = 0;
    this.carregar();
  }

  onPageChange(page: number) {
    this.pageIndex = page;
    this.carregar();
  }

  sortBy(column: string) {
    if (this.orderBy === column) {
      this.direction = this.direction === 'ASC' ? 'DESC' : 'ASC';
    } else {
      this.orderBy = column;
      this.direction = 'ASC';
    }
    this.carregar();
  }

  novo(): void { this.router.navigate(['/tenancys/novo']); }

  editar(id?: string): void { this.router.navigate([`/tenancys/${id}`]); }

  excluir(id?: string): void {
    this.dialogService.openConfirmation('Tem certeza que deseja excluir este tenancy?').subscribe(confirmed => {
      if (confirmed) {
        this.tenancyService.excluir(String(id)).subscribe({
          next: () => {
            this.notificationService.showSuccess('Tenancy excluído com sucesso!');
            this.carregar();
          },
          error: (err) => {
            if (err.error && err.error.erro) {
              this.notificationService.showAlerta(err.error.erro);
            } else {
              this.notificationService.showError('Erro ao excluir tenancy.');
              console.error('Erro ao excluir tenancy: ', err);
            }
          }
        });
      } else {
        this.notificationService.showAlerta('Exclusão cancelada pelo usuário.');
      }
    });
  }
}
