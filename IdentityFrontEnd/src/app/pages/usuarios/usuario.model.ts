export interface Usuario {
  id?: string;
  ativo: number;
  tenancyAtiva: number;
  tenancyId?: number | null;
  userName: string;
  email: string | null;
  primeiroAcesso?: boolean;
  role: number;
  dataInclusao?: string | null;
  dataAlteracao?: string | null;
  tenancyDto?: {
    id?: number;
    razaoSocial?: string;
    fantasia?: string;
  };
}
