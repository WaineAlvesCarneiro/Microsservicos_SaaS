import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/AuthService';
import { NotificationService } from '../../shared/modals/notification/services/notification-service';
import { UsuarioService } from '../usuarios/services/usuario-service';
import { TenancyService } from '../tenancys/services/tenancy-service';

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.scss'],
  standalone: false
})
export class DashboardComponent implements OnInit {
  loading = true;
  error: string | null = null;
  data = {
    usuarios: [],
    tenancys: []
  };

  titulo = 'Bem-vindo ao Painel de Controle!';
  userRole: string | null = null;

  constructor(
    private authService: AuthService,
    private usuarioService: UsuarioService,
    private tenancyService: TenancyService,
    private notificationService: NotificationService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.userRole = this.authService.getUserRole();
    this.fetchDashboard();
  }

  fetchDashboard(): void {
    if (!this.userRole) {
      this.error = 'Acesso não autorizado.';
      this.loading = false;
      return;
    }

    this.loading = true;
    const requests: Promise<any>[] = [];

    if (this.userRole === 'Suporte') {
      requests.push(this.usuarioService.getAll().toPromise().then(res => ({ usuarios: res })));
      requests.push(this.tenancyService.getAll().toPromise().then(res => ({ tenancys: res })));
    }

    Promise.all(requests)
      .then(results => {
        const combined = results.reduce((acc, curr) => ({ ...acc, ...curr }), {});
        this.data = { ...this.data, ...combined };
        this.error = null;
      })
      .catch(err => {
        this.error = err.message;
        this.notificationService.showError('Erro ao carregar dados do dashboard.');
      })
      .finally(() => this.loading = false);
  }

  navigate(path: string): void {
    this.router.navigate([path]);
  }
}
