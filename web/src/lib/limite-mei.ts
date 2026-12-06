import type { LimiteResumo, SituacaoLimite } from "./tipos";

/** Mesmas regras de CaixaMei.Domain.Regras.LimiteMei, usadas no modo demonstração. */
export const TETO_ANUAL = 81_000;

const arred = (v: number, casas = 2) => Math.round(v * 10 ** casas) / 10 ** casas;

export function limiteDoAno(ano: number, abertura: string | null): number {
  if (!abertura) return TETO_ANUAL;
  const [a, m] = abertura.split("-").map(Number);
  if (a < ano) return TETO_ANUAL;
  if (a > ano) return 0;
  return arred((TETO_ANUAL / 12) * (12 - m + 1));
}

export function situacao(faturamento: number, limite: number): SituacaoLimite {
  if (limite <= 0) return faturamento > 0 ? "ExcedidoForaDaTolerancia" : "Tranquilo";
  if (faturamento > limite * 1.2) return "ExcedidoForaDaTolerancia";
  if (faturamento > limite) return "ExcedidoDentroDaTolerancia";
  if (faturamento >= limite * 0.8) return "Atencao";
  return "Tranquilo";
}

export function projecao(receitasPorMes: number[], mesAtual: number, primeiroMes = 1): number {
  if (mesAtual < primeiroMes) return 0;
  const decorridos = mesAtual - primeiroMes + 1;
  const acumulado = receitasPorMes.slice(primeiroMes - 1, mesAtual).reduce((s, v) => s + v, 0);
  return arred((acumulado / decorridos) * (12 - primeiroMes + 1));
}

const MENSAGENS: Record<SituacaoLimite, string> = {
  Tranquilo: "Faturamento dentro do limite do MEI.",
  Atencao: "Atenção: você já usou mais de 80% do limite anual.",
  ExcedidoDentroDaTolerancia:
    "Limite ultrapassado em até 20%: você segue MEI este ano, mas paga DAS sobre o excesso e vira ME em janeiro.",
  ExcedidoForaDaTolerancia:
    "Limite ultrapassado em mais de 20%: o desenquadramento é retroativo a janeiro. Procure um contador.",
};

export function calcularLimite(
  ano: number,
  receitasPorMes: number[],
  abertura: string | null,
  hoje: Date,
): LimiteResumo {
  const limite = limiteDoAno(ano, abertura);
  const faturamento = arred(receitasPorMes.reduce((s, v) => s + v, 0));
  const anoAtual = hoje.getFullYear();
  // Só meses já fechados entram na média: o mês corrente ainda está pela metade.
  const ultimoFechado = ano < anoAtual ? 12 : ano > anoAtual ? 0 : hoje.getMonth();
  const [aA, mA] = abertura ? abertura.split("-").map(Number) : [0, 1];
  const primeiroMes = aA === ano ? mA : 1;
  const proj = ultimoFechado >= primeiroMes
    ? Math.max(faturamento, projecao(receitasPorMes, ultimoFechado, primeiroMes))
    : faturamento;
  const sit = situacao(faturamento, limite);
  return {
    limite,
    faturamento,
    percentual: limite > 0 ? arred((faturamento / limite) * 100, 1) : 0,
    disponivel: Math.max(0, arred(limite - faturamento)),
    projecao: proj,
    situacao: sit,
    mensagem:
      sit === "Tranquilo" && proj > limite
        ? "Você está dentro do limite, mas no ritmo atual vai ultrapassá-lo até dezembro."
        : MENSAGENS[sit],
  };
}
