"use client";

import { useState, type FormEvent } from "react";
import { api } from "@/lib/api";
import { hojeISO, NATUREZAS } from "@/lib/formato";
import type { Categoria, Lancamento, NaturezaReceita, TipoLancamento } from "@/lib/tipos";

interface Props {
  categorias: Categoria[];
  editando?: Lancamento | null;
  tipoInicial?: TipoLancamento;
  aoFechar: () => void;
  aoSalvar: () => void;
}

export function FormLancamento({ categorias, editando, tipoInicial = "Receita", aoFechar, aoSalvar }: Props) {
  const [tipo, setTipo] = useState<TipoLancamento>(editando?.tipo ?? tipoInicial);
  const [descricao, setDescricao] = useState(editando?.descricao ?? "");
  const [valor, setValor] = useState(editando ? String(editando.valor).replace(".", ",") : "");
  const [data, setData] = useState(editando?.data ?? hojeISO());
  const [categoriaId, setCategoriaId] = useState(editando?.categoriaId ?? "");
  const [natureza, setNatureza] = useState<NaturezaReceita>(editando?.natureza ?? "PrestacaoServicos");
  const [nota, setNota] = useState(editando?.comNotaFiscal ?? false);
  const [erro, setErro] = useState("");
  const [salvando, setSalvando] = useState(false);

  const doTipo = categorias.filter((c) => c.tipo === tipo);

  async function enviar(e: FormEvent) {
    e.preventDefault();
    setErro("");
    setSalvando(true);
    const dados = {
      tipo, descricao, data,
      valor: Number(valor.replace(/\./g, "").replace(",", ".")),
      categoriaId: categoriaId || null,
      natureza: tipo === "Receita" ? natureza : null,
      comNotaFiscal: tipo === "Receita" && nota,
    };
    try {
      if (editando) await api().atualizarLancamento(editando.id, dados);
      else await api().criarLancamento(dados);
      aoSalvar();
    } catch (err) {
      setErro((err as Error).message);
    } finally {
      setSalvando(false);
    }
  }

  return (
    <div className="fixed inset-0 z-50 grid place-items-center bg-slate-900/40 p-4" onClick={aoFechar}>
      <form onSubmit={enviar} onClick={(e) => e.stopPropagation()}
        className="w-full max-w-lg space-y-4 rounded-2xl bg-white p-6 shadow-xl">
        <h2 className="text-lg font-bold">{editando ? "Editar lançamento" : "Novo lançamento"}</h2>

        {!editando && (
          <div className="grid grid-cols-2 gap-2 rounded-xl bg-slate-100 p-1">
            {(["Receita", "Despesa"] as const).map((t) => (
              <button type="button" key={t} onClick={() => { setTipo(t); setCategoriaId(""); }}
                className={`rounded-lg py-2 text-sm font-semibold transition ${
                  tipo === t ? (t === "Receita" ? "bg-marca-600 text-white" : "bg-rose-500 text-white") : "text-slate-600"
                }`}>
                {t === "Receita" ? "Entrada" : "Saída"}
              </button>
            ))}
          </div>
        )}

        <div>
          <label className="rotulo" htmlFor="descricao">Descrição</label>
          <input id="descricao" className="campo" value={descricao} onChange={(e) => setDescricao(e.target.value)}
            placeholder={tipo === "Receita" ? "Ex.: Encomenda de bolo" : "Ex.: Compra de material"} required autoFocus />
        </div>

        <div className="grid grid-cols-2 gap-3">
          <div>
            <label className="rotulo" htmlFor="valor">Valor (R$)</label>
            <input id="valor" className="campo" inputMode="decimal" value={valor}
              onChange={(e) => setValor(e.target.value)} placeholder="0,00" required />
          </div>
          <div>
            <label className="rotulo" htmlFor="data">Data</label>
            <input id="data" type="date" className="campo" value={data} onChange={(e) => setData(e.target.value)} required />
          </div>
        </div>

        <div>
          <label className="rotulo" htmlFor="categoria">Categoria</label>
          <select id="categoria" className="campo" value={categoriaId} onChange={(e) => setCategoriaId(e.target.value)}>
            <option value="">Sem categoria</option>
            {doTipo.map((c) => <option key={c.id} value={c.id}>{c.nome}</option>)}
          </select>
        </div>

        {tipo === "Receita" && (
          <div className="grid gap-3 sm:grid-cols-[1fr_auto] sm:items-end">
            <div>
              <label className="rotulo" htmlFor="natureza">Natureza (relatório mensal)</label>
              <select id="natureza" className="campo" value={natureza}
                onChange={(e) => setNatureza(e.target.value as NaturezaReceita)}>
                {Object.entries(NATUREZAS).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
              </select>
            </div>
            <label className="flex items-center gap-2 pb-2 text-sm">
              <input type="checkbox" checked={nota} onChange={(e) => setNota(e.target.checked)}
                className="h-4 w-4 accent-marca-600" />
              Emiti nota fiscal
            </label>
          </div>
        )}

        {erro && <p className="rounded-xl bg-rose-50 p-3 text-sm text-rose-800">{erro}</p>}

        <div className="flex justify-end gap-2 pt-2">
          <button type="button" className="botao-sec" onClick={aoFechar}>Cancelar</button>
          <button className="botao" disabled={salvando}>{salvando ? "Salvando..." : "Salvar"}</button>
        </div>
      </form>
    </div>
  );
}
