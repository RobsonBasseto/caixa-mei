"use client";

import { useEffect, useState } from "react";
import { Titulo } from "@/components/casca";
import { api } from "@/lib/api";
import { dinheiro, MESES } from "@/lib/formato";
import type { RelatorioReceitasBrutas } from "@/lib/tipos";

/** Relatório Mensal de Receitas Brutas no mesmo layout do modelo oficial do MEI. */
export default function Relatorio() {
  const hoje = new Date();
  const anterior = new Date(hoje.getFullYear(), hoje.getMonth() - 1, 1);
  const [ano, setAno] = useState(anterior.getFullYear());
  const [mes, setMes] = useState(anterior.getMonth() + 1);
  const [r, setR] = useState<RelatorioReceitasBrutas | null>(null);

  useEffect(() => { api().receitasBrutas(ano, mes).then(setR); }, [ano, mes]);

  const blocos = r && [
    { titulo: "Revenda de mercadorias (comércio)", com: r.revendaComNota, sem: r.revendaSemNota, total: r.totalRevenda },
    { titulo: "Venda de produtos industrializados (indústria)", com: r.industrializadosComNota, sem: r.industrializadosSemNota, total: r.totalIndustrializados },
    { titulo: "Prestação de serviços", com: r.servicosComNota, sem: r.servicosSemNota, total: r.totalServicos },
  ];

  return (
    <>
      <Titulo titulo="Relatório mensal de receitas brutas"
        subtitulo="O MEI precisa preencher este relatório todo mês e guardar junto com as notas.">
        <select className="campo w-auto" value={mes} onChange={(e) => setMes(Number(e.target.value))}>
          {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
        </select>
        <select className="campo w-auto" value={ano} onChange={(e) => setAno(Number(e.target.value))}>
          {[hoje.getFullYear(), hoje.getFullYear() - 1, hoje.getFullYear() - 2].map((a) => <option key={a}>{a}</option>)}
        </select>
        <button className="botao" onClick={() => window.print()}>Imprimir</button>
      </Titulo>

      {r && blocos && (
        <div className="cartao mx-auto max-w-3xl p-8 print:border-0 print:shadow-none">
          <div className="mb-6 border-b border-slate-200 pb-4">
            <p className="text-xs uppercase tracking-wide text-slate-500">Empresa</p>
            <p className="font-semibold">{r.empresa ?? "Preencha em Empresa e categorias"}</p>
            <p className="mt-2 text-xs uppercase tracking-wide text-slate-500">Período de apuração</p>
            <p className="font-semibold">{MESES[r.mes - 1]} de {r.ano}</p>
          </div>

          {blocos.map((b, i) => (
            <div key={b.titulo} className="mb-6">
              <p className="mb-2 text-sm font-bold">{["I", "II", "III"][i]}. {b.titulo}</p>
              <dl className="divide-y divide-slate-100 text-sm">
                <Linha rotulo="Com dispensa de emissão de documento fiscal" valor={b.sem} />
                <Linha rotulo="Com documento fiscal emitido" valor={b.com} />
                <Linha rotulo="Total" valor={b.total} forte />
              </dl>
            </div>
          ))}

          <div className="flex justify-between rounded-xl bg-marca-50 p-4 font-bold text-marca-900">
            <span>IV. Total geral das receitas brutas no mês (I + II + III)</span>
            <span>{dinheiro(r.totalGeral)}</span>
          </div>

          <div className="mt-12 grid grid-cols-2 gap-8 text-center text-xs text-slate-500">
            <div className="border-t border-slate-400 pt-2">Local e data</div>
            <div className="border-t border-slate-400 pt-2">Assinatura do empresário</div>
          </div>
        </div>
      )}
    </>
  );
}

function Linha({ rotulo, valor, forte }: { rotulo: string; valor: number; forte?: boolean }) {
  return (
    <div className={`flex justify-between py-2 ${forte ? "font-semibold" : "text-slate-600"}`}>
      <dt>{rotulo}</dt>
      <dd>{dinheiro(valor)}</dd>
    </div>
  );
}
