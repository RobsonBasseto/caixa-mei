import { dinheiro, MESES_CURTOS } from "@/lib/formato";
import type { LimiteResumo, MesResumo, SituacaoLimite } from "@/lib/tipos";

/** Barras de receitas e despesas por mês, em SVG puro (sem biblioteca de gráficos). */
export function GraficoMensal({ meses }: { meses: MesResumo[] }) {
  const max = Math.max(1, ...meses.flatMap((m) => [m.receitas, m.despesas]));
  const altura = 180;
  return (
    <div>
      <div className="mb-3 flex gap-4 text-xs text-slate-500">
        <span className="flex items-center gap-1.5"><i className="h-2.5 w-2.5 rounded-sm bg-marca-500" /> Receitas</span>
        <span className="flex items-center gap-1.5"><i className="h-2.5 w-2.5 rounded-sm bg-rose-400" /> Despesas</span>
      </div>
      <div className="grid grid-cols-12 items-end gap-1.5 sm:gap-3" style={{ height: altura }}>
        {meses.map((m) => (
          <div key={m.mes} className="group relative flex h-full items-end justify-center gap-0.5">
            <div className="w-1/2 rounded-t bg-marca-500 transition group-hover:bg-marca-600"
              style={{ height: `${(m.receitas / max) * 100}%` }} />
            <div className="w-1/2 rounded-t bg-rose-400 transition group-hover:bg-rose-500"
              style={{ height: `${(m.despesas / max) * 100}%` }} />
            <div className="pointer-events-none absolute bottom-full z-10 mb-2 hidden w-40 rounded-lg bg-slate-900 p-2 text-xs text-white shadow-lg group-hover:block">
              <p className="font-semibold">{MESES_CURTOS[m.mes - 1]}</p>
              <p>Receitas: {dinheiro(m.receitas)}</p>
              <p>Despesas: {dinheiro(m.despesas)}</p>
              <p>Saldo: {dinheiro(m.saldo)}</p>
            </div>
          </div>
        ))}
      </div>
      <div className="mt-2 grid grid-cols-12 gap-1.5 text-center text-[11px] text-slate-500 sm:gap-3">
        {meses.map((m) => <span key={m.mes}>{MESES_CURTOS[m.mes - 1]}</span>)}
      </div>
    </div>
  );
}

const CORES: Record<SituacaoLimite, { barra: string; fundo: string; texto: string }> = {
  Tranquilo: { barra: "bg-marca-500", fundo: "bg-marca-50", texto: "text-marca-900" },
  Atencao: { barra: "bg-amber-500", fundo: "bg-amber-50", texto: "text-amber-900" },
  ExcedidoDentroDaTolerancia: { barra: "bg-orange-500", fundo: "bg-orange-50", texto: "text-orange-900" },
  ExcedidoForaDaTolerancia: { barra: "bg-rose-600", fundo: "bg-rose-50", texto: "text-rose-900" },
};

export function MedidorLimite({ limite }: { limite: LimiteResumo }) {
  const cor = CORES[limite.situacao];
  const projecaoPct = limite.limite > 0 ? Math.min(100, (limite.projecao / limite.limite) * 100) : 0;
  return (
    <div>
      <div className="flex items-baseline justify-between">
        <p className="text-3xl font-bold">{limite.percentual.toLocaleString("pt-BR")}%</p>
        <p className="text-sm text-slate-500">de {dinheiro(limite.limite)}</p>
      </div>
      <div className="relative mt-3 h-3 overflow-hidden rounded-full bg-slate-100">
        <div className={`h-full rounded-full ${cor.barra}`} style={{ width: `${Math.min(100, limite.percentual)}%` }} />
        {limite.projecao > 0 && (
          <div className="absolute inset-y-0 w-0.5 bg-slate-700" style={{ left: `${projecaoPct}%` }}
            title={`Projeção para dezembro: ${dinheiro(limite.projecao)}`} />
        )}
      </div>
      <dl className="mt-4 grid grid-cols-2 gap-3 text-sm">
        <div><dt className="text-slate-500">Faturado</dt><dd className="font-semibold">{dinheiro(limite.faturamento)}</dd></div>
        <div><dt className="text-slate-500">Ainda cabe</dt><dd className="font-semibold">{dinheiro(limite.disponivel)}</dd></div>
        <div className="col-span-2">
          <dt className="text-slate-500">Projeção até dezembro <span className="text-xs">(traço na barra)</span></dt>
          <dd className="font-semibold">{dinheiro(limite.projecao)}</dd>
        </div>
      </dl>
      <p className={`mt-4 rounded-xl p-3 text-sm ${cor.fundo} ${cor.texto}`}>{limite.mensagem}</p>
    </div>
  );
}
