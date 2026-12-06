"use client";

import { useEffect, useState, type FormEvent } from "react";
import { Titulo } from "@/components/casca";
import { api } from "@/lib/api";
import type { Categoria, TipoLancamento } from "@/lib/tipos";

export default function Perfil() {
  const [nomeEmpresa, setNomeEmpresa] = useState("");
  const [dataAbertura, setDataAbertura] = useState("");
  const [msgPerfil, setMsgPerfil] = useState("");
  const [categorias, setCategorias] = useState<Categoria[]>([]);
  const [novaCategoria, setNovaCategoria] = useState("");
  const [tipoCategoria, setTipoCategoria] = useState<TipoLancamento>("Despesa");
  const [erroCategoria, setErroCategoria] = useState("");

  useEffect(() => {
    api().perfil().then((p) => { if (p) { setNomeEmpresa(p.nomeEmpresa); setDataAbertura(p.dataAbertura); } });
    api().categorias().then(setCategorias);
  }, []);

  async function salvarPerfil(e: FormEvent) {
    e.preventDefault();
    try {
      await api().salvarPerfil({ nomeEmpresa, dataAbertura });
      setMsgPerfil("Dados salvos.");
    } catch (err) {
      setMsgPerfil((err as Error).message);
    }
  }

  async function criarCategoria(e: FormEvent) {
    e.preventDefault();
    setErroCategoria("");
    try {
      await api().criarCategoria(novaCategoria, tipoCategoria);
      setNovaCategoria("");
      setCategorias(await api().categorias());
    } catch (err) {
      setErroCategoria((err as Error).message);
    }
  }

  async function remover(c: Categoria) {
    setErroCategoria("");
    try {
      await api().removerCategoria(c.id);
      setCategorias(await api().categorias());
    } catch (err) {
      setErroCategoria((err as Error).message);
    }
  }

  return (
    <>
      <Titulo titulo="Empresa e categorias" />
      <div className="grid gap-5 lg:grid-cols-2">
        <form onSubmit={salvarPerfil} className="cartao space-y-4">
          <h2 className="font-semibold">Dados do MEI</h2>
          <div>
            <label className="rotulo" htmlFor="nome">Nome da empresa</label>
            <input id="nome" className="campo" value={nomeEmpresa} onChange={(e) => setNomeEmpresa(e.target.value)} required />
          </div>
          <div>
            <label className="rotulo" htmlFor="abertura">Data de abertura do CNPJ</label>
            <input id="abertura" type="date" className="campo" value={dataAbertura}
              onChange={(e) => setDataAbertura(e.target.value)} required />
            <p className="mt-1 text-xs text-slate-500">
              No ano de abertura o limite é proporcional: R$ 6.750 por mês de atividade.
            </p>
          </div>
          <div className="flex items-center gap-3">
            <button className="botao">Salvar</button>
            {msgPerfil && <span className="text-sm text-slate-500">{msgPerfil}</span>}
          </div>
        </form>

        <section className="cartao">
          <h2 className="mb-4 font-semibold">Categorias</h2>
          <form onSubmit={criarCategoria} className="mb-4 flex gap-2">
            <input className="campo" placeholder="Nova categoria" value={novaCategoria}
              onChange={(e) => setNovaCategoria(e.target.value)} required minLength={2} />
            <select className="campo w-auto" value={tipoCategoria}
              onChange={(e) => setTipoCategoria(e.target.value as TipoLancamento)}>
              <option value="Despesa">Saída</option>
              <option value="Receita">Entrada</option>
            </select>
            <button className="botao">Criar</button>
          </form>
          {erroCategoria && <p className="mb-3 rounded-xl bg-rose-50 p-3 text-sm text-rose-800">{erroCategoria}</p>}
          {(["Receita", "Despesa"] as const).map((t) => (
            <div key={t} className="mb-4">
              <p className="rotulo">{t === "Receita" ? "Entradas" : "Saídas"}</p>
              <ul className="flex flex-wrap gap-2">
                {categorias.filter((c) => c.tipo === t).map((c) => (
                  <li key={c.id} className="flex items-center gap-1 rounded-full bg-slate-100 px-3 py-1 text-sm">
                    {c.nome}
                    {!c.padrao && (
                      <button aria-label={`Excluir ${c.nome}`} className="ml-1 text-slate-400 hover:text-rose-600"
                        onClick={() => remover(c)}>×</button>
                    )}
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </section>
      </div>
    </>
  );
}
