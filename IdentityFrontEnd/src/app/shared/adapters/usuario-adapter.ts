import { formatarDataParaInput } from '../utils/date-utils';
import { Usuario } from '../../pages/usuarios/usuario.model';

export class UsuarioAdapter {
  static fromApi(apiData: any): Usuario {
    return {
      id: apiData.id,
      ativo: apiData.ativo,
      tenancyAtiva: apiData.tenancyAtiva,
      tenancyId: apiData.tenancyId,
      userName: apiData.userName,
      email: apiData.email,
      primeiroAcesso: apiData.primeiroAcesso,
      role: apiData.role,
      dataInclusao: apiData.dataInclusao ? formatarDataParaInput(apiData.dataInclusao) : null,
      dataAlteracao: apiData.dataAlteracao ? formatarDataParaInput(apiData.dataAlteracao) : null,
      tenancyDto: apiData.tenancyDto
    };
  }
}
