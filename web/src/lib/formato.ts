import type { NaturezaReceita } from "./tipos";

const brl = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

export const dinheiro = (v: number) => brl.format(v);

export const dataBR = (iso: string) => {
  const [a, m, d] = iso.split("-");
  return `${d}/${m}/${a}`;
};

export const MESES = [
  "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
  "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro",
];

export const MESES_CURTOS = MESES.map((m) => m.slice(0, 3));

export const NATUREZAS: Record<NaturezaReceita, string> = {
  RevendaMercadorias: "Revenda de mercadorias",
  ProdutosIndustrializados: "Produtos industrializados",
  PrestacaoServicos: "Prestação de serviços",
};

/** Data de hoje (yyyy-MM-dd) no fuso do navegador. */
export function hojeISO() {
  const d = new Date();
  const p = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}
