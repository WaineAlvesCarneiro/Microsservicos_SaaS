import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Tenancy } from '../tenancy.model';
import { TenancyAdapter } from '../../../shared/adapters/tenancy-adapter';
import { Result } from '../../../shared/models/result.model';
import { PaginatedResponse } from '../../../shared/models/paginated-response.model';

@Injectable({ providedIn: 'root' })
export class TenancyService {
  private apiUrl = environment.apiUrl + '/Tenancy';
  constructor(private http: HttpClient) { }

  getAll(): Observable<Tenancy[]> {
    return this.http.get<Result<Tenancy[]>>(this.apiUrl).pipe(
      map(r => (r.dados || []).map(e => TenancyAdapter.fromApi(e)))
    );
  }

  getAllPage(
    page: number = 0,
    pageSize: number = 5,
    orderBy: string = 'id',
    direction: string = 'ASC',
    searchRazaoSocial: string = '',
    searchCnpj: string = ''
  ) {
    const serverPage = (Number(page) || 0) + 1;

    const cnpj = searchCnpj ? String(searchCnpj).replace(/\D/g, '') : '';

    let params = new HttpParams()
      .set('page', serverPage)
      .set('pageSize', pageSize)
      .set('orderBy', orderBy)
      .set('direction', direction)
      .set('razaoSocial', searchRazaoSocial || '')
      .set('cnpj', cnpj || '');

    return this.http.get<PaginatedResponse<any>>(`${this.apiUrl}/paginado`, { params }).pipe(
      map(response => {
        if (!response) return response as any;

        const respDados: any = response.dados || {};
        const items = Array.isArray(respDados.items) ? respDados.items.map((i: any) => TenancyAdapter.fromApi(i)) : [];

        const serverPageIndex = respDados.pageIndex ?? respDados.pageNumber ?? 1;
        const normalizedPageIndex = Number(serverPageIndex) > 0 ? Number(serverPageIndex) - 1 : 0;

        const normalizedPageSize = respDados.pageSize ?? respDados.linesPerPage ?? pageSize;
        const normalizedTotalCount = respDados.totalCount ?? 0;

        const mapped = {
          ...response,
          dados: {
            items,
            totalCount: normalizedTotalCount,
            pageIndex: normalizedPageIndex,
            pageSize: Number(normalizedPageSize)
          }
        } as PaginatedResponse<Tenancy>;

        return mapped;
      })
    );
  }

  getId(id: string): Observable<Tenancy> {
    return this.http.get<Result<Tenancy>>(`${this.apiUrl}/${id}`).pipe(
      map(r => TenancyAdapter.fromApi(r.dados))
    );
  }

  criar(tenancy: Tenancy): Observable<Tenancy> {
    return this.http.post<Tenancy>(this.apiUrl, tenancy);
  }

  atualizar(tenancy: Tenancy): Observable<Tenancy> {
    return this.http.put<Tenancy>(`${this.apiUrl}/${tenancy.id}`, tenancy);
  }

  excluir(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
