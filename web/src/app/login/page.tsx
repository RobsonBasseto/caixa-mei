"use client";

import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { api } from "@/lib/api";

export default function Login() {
  const router = useRouter();
  const [modo, setModo] = useState<"entrar" | "cadastrar">("entrar");
  const [email, setEmail] = useState("");
  const [senha, setSenha] = useState("");
  const [erro, setErro] = useState("");
  const [enviando, setEnviando] = useState(false);
  const demo = api().demo;

  async function enviar(e?: FormEvent) {
    e?.preventDefault();
    setErro("");
    setEnviando(true);
    try {
      if (modo === "entrar") await api().entrar(email, senha);
      else await api().cadastrar(email, senha);
      router.replace("/");
    } catch (err) {
      setErro(modo === "entrar" ? "E-mail ou senha incorretos." : (err as Error).message);
      setEnviando(false);
    }
  }

  return (
    <div className="grid min-h-screen lg:grid-cols-2">
      <div className="hidden flex-col justify-between bg-marca-900 p-12 text-white lg:flex">
        <p className="flex items-center gap-2 text-lg font-bold">
          <span className="grid h-8 w-8 place-items-center rounded-lg bg-white text-marca-900">R$</span> Caixa MEI
        </p>
        <div>
          <h1 className="text-4xl font-bold leading-tight">O caixa do seu MEI organizado, sem planilha.</h1>
          <ul className="mt-6 space-y-2 text-marca-100">
            <li>✓ Entradas e saídas por categoria</li>
            <li>✓ Alerta antes de estourar o limite de R$ 81 mil</li>
            <li>✓ Relatório mensal de receitas brutas pronto para imprimir</li>
          </ul>
        </div>
        <p className="text-sm text-marca-100/70">Projeto open source · .NET 10 + Next.js</p>
      </div>

      <div className="grid place-items-center p-6">
        <div className="w-full max-w-sm">
          <h2 className="text-2xl font-bold">{modo === "entrar" ? "Entrar" : "Criar conta"}</h2>

          {demo ? (
            <div className="mt-6 space-y-4">
              <p className="rounded-xl bg-amber-50 p-4 text-sm text-amber-900">
                Esta é a versão de demonstração: os dados são de exemplo e ficam só no seu navegador.
              </p>
              <button className="botao w-full" onClick={() => enviar()}>Ver a demonstração</button>
            </div>
          ) : (
            <form onSubmit={enviar} className="mt-6 space-y-4">
              <div>
                <label className="rotulo" htmlFor="email">E-mail</label>
                <input id="email" type="email" className="campo" value={email} onChange={(e) => setEmail(e.target.value)} required />
              </div>
              <div>
                <label className="rotulo" htmlFor="senha">Senha</label>
                <input id="senha" type="password" className="campo" value={senha} onChange={(e) => setSenha(e.target.value)}
                  required minLength={8} />
                {modo === "cadastrar" && (
                  <p className="mt-1 text-xs text-slate-500">Mínimo de 8 caracteres, com maiúscula, minúscula e número.</p>
                )}
              </div>
              {erro && <p className="rounded-xl bg-rose-50 p-3 text-sm text-rose-800">{erro}</p>}
              <button className="botao w-full" disabled={enviando}>
                {enviando ? "Aguarde..." : modo === "entrar" ? "Entrar" : "Criar conta"}
              </button>
              <button type="button" className="w-full text-sm text-slate-500 hover:text-slate-900"
                onClick={() => { setModo(modo === "entrar" ? "cadastrar" : "entrar"); setErro(""); }}>
                {modo === "entrar" ? "Não tem conta? Cadastre-se" : "Já tem conta? Entrar"}
              </button>
            </form>
          )}
        </div>
      </div>
    </div>
  );
}
