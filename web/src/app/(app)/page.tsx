"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { Titulo } from "@/components/casca";
import { FormLancamento } from "@/components/form-lancamento";
import { GraficoMensal, MedidorLimite } from "@/components/graficos";
import { api } from "@/lib/api";
import { dinheiro, MESES } from "@/lib/formato";
import type { Categoria, ResumoAnual, ResumoMensal, TipoLancamento } from "@/lib/tipos";

export default function Painel() {
  const hoje = new Date();
  const [ano, setAno] = useState(hoje.getFullYear());
  const mes = ano === hoje.getFullYear() ? hoje.getMonth() + 1 : 12;
  const [anual, setAnual] = useState<ResumoAnual | null>(null);
  const [mensal, setMensal] = useState<ResumoMensal | null>(null);
  const [categorias, setCategorias] = useState<Categoria[]>([]);
  const [novo, setNovo] = useState<TipoLancamento | null>(null);

  const [versao, setVersao] = useState(0);
  const recarregar = () => setVersao((v) => v + 1);

  useEffect(() => {
    let ativo = true;
    Promise.all([api().resumoAnual(ano), api().resumoMensal(ano, mes), api().categorias()]).then(([a, m, c]) => {
      if (ativo) { setAnual(a); setMensal(m); setCategorias(c); }
    });
    return () => { ativo = false; };
  }, [ano, mes, versao]);

  return (
    <>
      <Titulo titulo="Painel" subtitulo={`Resumo de ${MESES[mes - 1].toLowerCase()} e do ano de ${ano}`}>
        <select className="campo w-auto" value={ano} onChange={(e) => setAno(Number(e.target.value))}>
          {[hoje.getFullYear(), hoje.getFullYear() - 1, hoje.getFullYear() - 2].map((a) => <option key={a}>{a}</option>)}
        </select>
        <button className="botao" onClick={() => setNovo("Receita")}>+ Entrada</button>
        <button className="botao-sec" onClick={() => setNovo("Despesa")}>+ Saída</button>
      </Titulo>

      {!anual || !mensal ? (
        <p className="text-slate-500">Carregando...</p>
      ) : (
        <div className="grid gap-5 lg:grid-cols-3">
          <Cartao rotulo={`Entradas em ${MESES[mes - 1].toLowerCase()}`} valor={mensal.receitas} cor="text-marca-700" />
          <Cartao rotulo={`Saídas em ${MESES[mes - 1].toLowerCase()}`} valor={mensal.despesas} cor="text-rose-600" />
          <Cartao rotulo="Sobrou no mês" valor={mensal.saldo} cor={mensal.saldo >= 0 ? "text-slate-900" : "text-rose-600"} />

          <section className="cartao lg:col-span-2">
            <div className="mb-4 flex items-baseline justify-between">
              <h2 className="font-semibold">Mês a mês</h2>
              <p className="text-sm text-slate-500">Saldo do ano: <b className="text-slate-900">{dinheiro(anual.saldo)}</b></p>
            </div>
            <GraficoMensal meses={anual.meses} />
          </section>

          <section className="cartao">
            <h2 className="mb-4 font-semibold">Limite do MEI em {ano}</h2>
            <MedidorLimite limite={anual.limiteMei} />
          </section>

          <section className="cartao lg:col-span-3">
            <div className="mb-4 flex items-baseline justify-between">
              <h2 className="font-semibold">Para onde foi o dinheiro em {MESES[mes - 1].toLowerCase()}</h2>
              <Link href="/lancamentos" className="text-sm font-semibold text-marca-700 hover:underline">Ver lançamentos</Link>
            </div>
            {mensal.despesasPorCategoria.length === 0 ? (
              <p className="text-sm text-slate-500">Nenhuma saída no mês.</p>
            ) : (
              <ul className="space-y-3">
                {mensal.despesasPorCategoria.map((c) => (
                  <li key={c.categoria}>
                    <div className="mb-1 flex justify-between text-sm">
                      <span>{c.categoria}</span>
                      <span className="font-semibold">{dinheiro(c.total)} <span className="font-normal text-slate-400">· {c.percentual.toLocaleString("pt-BR")}%</span></span>
                    </div>
                    <div className="h-2 rounded-full bg-slate-100">
                      <div className="h-full rounded-full bg-rose-400" style={{ width: `${c.percentual}%` }} />
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}

      {novo && (
        <FormLancamento categorias={categorias} tipoInicial={novo} aoFechar={() => setNovo(null)}
          aoSalvar={() => { setNovo(null); recarregar(); }} />
      )}
    </>
  );
}

function Cartao({ rotulo, valor, cor }: { rotulo: string; valor: number; cor: string }) {
  return (
    <div className="cartao">
      <p className="text-sm text-slate-500">{rotulo}</p>
      <p className={`mt-1 text-2xl font-bold ${cor}`}>{dinheiro(valor)}</p>
    </div>
  );
}
