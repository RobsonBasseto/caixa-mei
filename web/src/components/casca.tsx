"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useSyncExternalStore, type ReactNode } from "react";
import { api } from "@/lib/api";

const LINKS = [
  { href: "/", rotulo: "Painel" },
  { href: "/lancamentos", rotulo: "Lançamentos" },
  { href: "/relatorio", rotulo: "Relatório mensal" },
  { href: "/perfil", rotulo: "Empresa e categorias" },
];

const semAssinatura = () => () => {};

/** Layout das páginas logadas: navegação + proteção de rota no cliente. */
export function Casca({ children }: { children: ReactNode }) {
  const router = useRouter();
  const caminho = usePathname();
  // null no servidor (sem localStorage); true/false no navegador.
  const logado = useSyncExternalStore(semAssinatura, () => api().logado(), () => null);

  useEffect(() => {
    if (logado === false) router.replace("/login");
  }, [logado, router]);

  if (!logado) return null;

  return (
    <div className="min-h-screen md:flex">
      <aside className="nao-imprimir border-b border-slate-200 bg-white md:fixed md:inset-y-0 md:w-60 md:border-b-0 md:border-r">
        <div className="flex items-center justify-between px-5 py-4 md:block">
          <Link href="/" className="flex items-center gap-2 text-lg font-bold text-marca-900">
            <span className="grid h-8 w-8 place-items-center rounded-lg bg-marca-600 text-white">R$</span>
            Caixa MEI
          </Link>
          {api().demo && (
            <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs font-semibold text-amber-800 md:mt-3 md:inline-block">
              Modo demonstração
            </span>
          )}
        </div>
        <nav className="flex gap-1 overflow-x-auto px-3 pb-3 md:flex-col md:pb-0">
          {LINKS.map((l) => (
            <Link
              key={l.href}
              href={l.href}
              className={`whitespace-nowrap rounded-xl px-3 py-2 text-sm font-medium transition ${
                caminho === l.href ? "bg-marca-50 text-marca-700" : "text-slate-600 hover:bg-slate-100"
              }`}
            >
              {l.rotulo}
            </Link>
          ))}
          <button
            onClick={() => { api().sair(); router.replace("/login"); }}
            className="whitespace-nowrap rounded-xl px-3 py-2 text-left text-sm font-medium text-slate-500 hover:bg-slate-100 md:mt-4"
          >
            Sair
          </button>
        </nav>
      </aside>
      <main className="flex-1 px-4 py-6 md:ml-60 md:px-10 md:py-8">
        <div className="mx-auto max-w-6xl">{children}</div>
      </main>
    </div>
  );
}

export function Titulo({ titulo, subtitulo, children }: { titulo: string; subtitulo?: string; children?: ReactNode }) {
  return (
    <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">{titulo}</h1>
        {subtitulo && <p className="mt-1 text-sm text-slate-500">{subtitulo}</p>}
      </div>
      {children && <div className="nao-imprimir flex flex-wrap items-center gap-2">{children}</div>}
    </div>
  );
}
