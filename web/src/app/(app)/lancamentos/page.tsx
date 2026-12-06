"use client";

import { useCallback, useEffect, useState } from "react";
import { Titulo } from "@/components/casca";
import { FormLancamento } from "@/components/form-lancamento";
import { api } from "@/lib/api";
import { dataBR, dinheiro, MESES, NATUREZAS } from "@/lib/formato";
import type { Categoria, Lancamento, Pagina, TipoLancamento } from "@/lib/tipos";

const POR_PAGINA = 20;

export default function Lancamentos() {
  const hoje = new Date();
  const [ano, setAno] = useState(hoje.getFullYear());
  const [mes, setMes] = useState<number | "">(hoje.getMonth() + 1);
  const [tipo, setTipo] = useState<TipoLancamento | "">("");
  const [categoriaId, setCategoriaId] = useState("");
  const [busca, setBusca] = useState("");
  const [pagina, setPagina] = useState(1);
  const [dados, setDados] = useState<Pagina<Lancamento> | null>(null);
  const [categorias, setCategorias] = useState<Categoria[]>([]);
  const [form, setForm] = useState<{ editando: Lancamento | null } | null>(null);

  const carregar = useCallback(async () => {
    setDados(await api().lancamentos({
      ano, mes: mes || undefined, tipo: tipo || undefined, categoriaId: categoriaId || undefined,
      busca: busca || undefined, pagina, tamanhoPagina: POR_PAGINA,
    }));
  }, [ano, mes, tipo, categoriaId, busca, pagina]);

  useEffect(() => { api().categorias().then(setCategorias); }, []);
  useEffect(() => {
    const t = setTimeout(carregar, busca ? 250 : 0);
    return () => clearTimeout(t);
  }, [carregar, busca]);

  async function excluir(l: Lancamento) {
    if (!window.confirm(`Excluir "${l.descricao}"?`)) return;
    await api().removerLancamento(l.id);
    carregar();
  }

  async function exportar() {
    const blob = await api().exportarCsv(ano);
    const a = document.createElement("a");
    a.href = URL.createObjectURL(blob);
    a.download = `caixa-mei-${ano}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  const totalPaginas = dados ? Math.max(1, Math.ceil(dados.total / POR_PAGINA)) : 1;
  const filtro = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPagina(1); };

  return (
    <>
      <Titulo titulo="Lançamentos" subtitulo="Tudo o que entrou e saiu do caixa">
        <button className="botao-sec" onClick={exportar}>Exportar {ano} (CSV)</button>
        <button className="botao" onClick={() => setForm({ editando: null })}>+ Novo lançamento</button>
      </Titulo>

      <div className="cartao mb-5 grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
        <input className="campo lg:col-span-1" placeholder="Buscar descrição" value={busca}
          onChange={(e) => filtro(setBusca)(e.target.value)} />
        <select className="campo" value={ano} onChange={(e) => filtro(setAno)(Number(e.target.value))}>
          {[hoje.getFullYear(), hoje.getFullYear() - 1, hoje.getFullYear() - 2].map((a) => <option key={a}>{a}</option>)}
        </select>
        <select className="campo" value={mes} onChange={(e) => filtro(setMes)(e.target.value ? Number(e.target.value) : "")}>
          <option value="">Ano todo</option>
          {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
        </select>
        <select className="campo" value={tipo} onChange={(e) => filtro(setTipo)(e.target.value as TipoLancamento | "")}>
          <option value="">Entradas e saídas</option>
          <option value="Receita">Só entradas</option>
          <option value="Despesa">Só saídas</option>
        </select>
        <select className="campo" value={categoriaId} onChange={(e) => filtro(setCategoriaId)(e.target.value)}>
          <option value="">Todas as categorias</option>
          {categorias.map((c) => <option key={c.id} value={c.id}>{c.nome}</option>)}
        </select>
      </div>

      <div className="cartao overflow-x-auto p-0">
        <table className="w-full min-w-[640px] text-sm">
          <thead className="border-b border-slate-200 text-left text-xs uppercase tracking-wide text-slate-500">
            <tr>
              <th className="px-5 py-3">Data</th>
              <th className="px-5 py-3">Descrição</th>
              <th className="px-5 py-3">Categoria</th>
              <th className="px-5 py-3 text-right">Valor</th>
              <th className="px-5 py-3" />
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {dados?.itens.map((l) => (
              <tr key={l.id} className="hover:bg-slate-50">
                <td className="whitespace-nowrap px-5 py-3 text-slate-500">{dataBR(l.data)}</td>
                <td className="px-5 py-3">
                  <p className="font-medium">{l.descricao}</p>
                  {l.natureza && (
                    <p className="text-xs text-slate-400">
                      {NATUREZAS[l.natureza]}{l.comNotaFiscal ? " · com nota" : ""}
                    </p>
                  )}
                </td>
                <td className="px-5 py-3 text-slate-600">{l.categoria ?? "—"}</td>
                <td className={`whitespace-nowrap px-5 py-3 text-right font-semibold ${
                  l.tipo === "Receita" ? "text-marca-700" : "text-rose-600"}`}>
                  {l.tipo === "Receita" ? "+" : "−"} {dinheiro(l.valor)}
                </td>
                <td className="whitespace-nowrap px-5 py-3 text-right">
                  <button className="mr-3 text-slate-500 hover:text-slate-900" onClick={() => setForm({ editando: l })}>Editar</button>
                  <button className="text-slate-400 hover:text-rose-600" onClick={() => excluir(l)}>Excluir</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {dados && dados.itens.length === 0 && (
          <p className="p-8 text-center text-slate-500">Nenhum lançamento com esses filtros.</p>
        )}
      </div>

      {dados && dados.total > POR_PAGINA && (
        <div className="mt-4 flex items-center justify-between text-sm text-slate-500">
          <span>{dados.total} lançamentos</span>
          <div className="flex items-center gap-2">
            <button className="botao-sec" disabled={pagina <= 1} onClick={() => setPagina(pagina - 1)}>Anterior</button>
            <span>{pagina} de {totalPaginas}</span>
            <button className="botao-sec" disabled={pagina >= totalPaginas} onClick={() => setPagina(pagina + 1)}>Próxima</button>
          </div>
        </div>
      )}

      {form && (
        <FormLancamento categorias={categorias} editando={form.editando} aoFechar={() => setForm(null)}
          aoSalvar={() => { setForm(null); carregar(); }} />
      )}
    </>
  );
}
