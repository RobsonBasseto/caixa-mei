export type TipoLancamento = "Receita" | "Despesa";
export type NaturezaReceita = "RevendaMercadorias" | "ProdutosIndustrializados" | "PrestacaoServicos";
export type SituacaoLimite =
  | "Tranquilo"
  | "Atencao"
  | "ExcedidoDentroDaTolerancia"
  | "ExcedidoForaDaTolerancia";

export interface Categoria {
  id: string;
  nome: string;
  tipo: TipoLancamento;
  padrao: boolean;
}

export interface Lancamento {
  id: string;
  tipo: TipoLancamento;
  descricao: string;
  valor: number;
  data: string; // yyyy-MM-dd
  categoriaId: string | null;
  categoria: string | null;
  natureza: NaturezaReceita | null;
  comNotaFiscal: boolean;
}

export type SalvarLancamento = Omit<Lancamento, "id" | "categoria">;

export interface Pagina<T> {
  itens: T[];
  total: number;
  numeroPagina: number;
  tamanhoPagina: number;
}

export interface FiltroLancamentos {
  ano?: number;
  mes?: number;
  tipo?: TipoLancamento;
  categoriaId?: string;
  busca?: string;
  pagina?: number;
  tamanhoPagina?: number;
}

export interface CategoriaResumo {
  categoriaId: string | null;
  categoria: string;
  total: number;
  percentual: number;
}

export interface ResumoMensal {
  ano: number;
  mes: number;
  receitas: number;
  despesas: number;
  saldo: number;
  receitasPorCategoria: CategoriaResumo[];
  despesasPorCategoria: CategoriaResumo[];
}

export interface MesResumo {
  mes: number;
  receitas: number;
  despesas: number;
  saldo: number;
}

export interface LimiteResumo {
  limite: number;
  faturamento: number;
  percentual: number;
  disponivel: number;
  projecao: number;
  situacao: SituacaoLimite;
  mensagem: string;
}

export interface ResumoAnual {
  ano: number;
  receitas: number;
  despesas: number;
  saldo: number;
  meses: MesResumo[];
  limiteMei: LimiteResumo;
}

export interface RelatorioReceitasBrutas {
  ano: number;
  mes: number;
  empresa: string | null;
  revendaComNota: number;
  revendaSemNota: number;
  industrializadosComNota: number;
  industrializadosSemNota: number;
  servicosComNota: number;
  servicosSemNota: number;
  totalRevenda: number;
  totalIndustrializados: number;
  totalServicos: number;
  totalGeral: number;
}

export interface Perfil {
  nomeEmpresa: string;
  dataAbertura: string;
}
