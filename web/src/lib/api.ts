import { calcularLimite } from "./limite-mei";
import type {
  Categoria, FiltroLancamentos, Lancamento, Pagina, Perfil, RelatorioReceitasBrutas,
  ResumoAnual, ResumoMensal, SalvarLancamento, TipoLancamento, CategoriaResumo,
} from "./tipos";

export interface Api {
  readonly demo: boolean;
  entrar(email: string, senha: string): Promise<void>;
  cadastrar(email: string, senha: string): Promise<void>;
  sair(): void;
  logado(): boolean;
  perfil(): Promise<Perfil | null>;
  salvarPerfil(p: Perfil): Promise<Perfil>;
  categorias(): Promise<Categoria[]>;
  criarCategoria(nome: string, tipo: TipoLancamento): Promise<Categoria>;
  removerCategoria(id: string): Promise<void>;
  lancamentos(f: FiltroLancamentos): Promise<Pagina<Lancamento>>;
  criarLancamento(l: SalvarLancamento): Promise<Lancamento>;
  atualizarLancamento(id: string, l: SalvarLancamento): Promise<Lancamento>;
  removerLancamento(id: string): Promise<void>;
  resumoMensal(ano: number, mes: number): Promise<ResumoMensal>;
  resumoAnual(ano: number): Promise<ResumoAnual>;
  receitasBrutas(ano: number, mes: number): Promise<RelatorioReceitasBrutas>;
  exportarCsv(ano: number): Promise<Blob>;
}

export class ErroApi extends Error {}

// ─── API real ────────────────────────────────────────────────────────────────

const CHAVE_TOKEN = "caixa-mei:token";

class HttpApi implements Api {
  readonly demo = false;
  constructor(private readonly base: string) {}

  private async req<T>(caminho: string, init: RequestInit = {}, comoBlob = false): Promise<T> {
    const token = localStorage.getItem(CHAVE_TOKEN);
    const resp = await fetch(this.base + caminho, {
      ...init,
      headers: {
        "Content-Type": "application/json",
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...init.headers,
      },
    });
    if (resp.status === 401 && token) {
      this.sair();
      // Fora de componente React: não há router aqui.
      // eslint-disable-next-line @next/next/no-location-assign-relative-destination
      window.location.href = "/login";
    }
    if (!resp.ok) {
      const corpo = await resp.json().catch(() => null);
      const erros = corpo?.errors ? Object.values(corpo.errors).flat().join(" ") : "";
      throw new ErroApi(corpo?.detail || erros || corpo?.title || `Erro ${resp.status}`);
    }
    if (comoBlob) return (await resp.blob()) as T;
    if (resp.status === 204 || resp.headers.get("content-length") === "0") return null as T;
    return resp.json();
  }

  private json = (method: string, body: unknown): RequestInit => ({ method, body: JSON.stringify(body) });

  async entrar(email: string, senha: string) {
    const r = await this.req<{ accessToken: string }>("/auth/login", this.json("POST", { email, password: senha }));
    localStorage.setItem(CHAVE_TOKEN, r.accessToken);
  }
  async cadastrar(email: string, senha: string) {
    await this.req("/auth/register", this.json("POST", { email, password: senha }));
    await this.entrar(email, senha);
  }
  sair() { localStorage.removeItem(CHAVE_TOKEN); }
  logado() { return !!localStorage.getItem(CHAVE_TOKEN); }

  perfil = () => this.req<Perfil | null>("/perfil");
  salvarPerfil = (p: Perfil) => this.req<Perfil>("/perfil", this.json("PUT", p));
  categorias = () => this.req<Categoria[]>("/categorias");
  criarCategoria = (nome: string, tipo: TipoLancamento) =>
    this.req<Categoria>("/categorias", this.json("POST", { nome, tipo }));
  removerCategoria = (id: string) => this.req<void>(`/categorias/${id}`, { method: "DELETE" });

  lancamentos(f: FiltroLancamentos) {
    const qs = new URLSearchParams();
    Object.entries(f).forEach(([k, v]) => v !== undefined && v !== "" && qs.set(k, String(v)));
    return this.req<Pagina<Lancamento>>(`/lancamentos?${qs}`);
  }
  criarLancamento = (l: SalvarLancamento) => this.req<Lancamento>("/lancamentos", this.json("POST", l));
  atualizarLancamento = (id: string, l: SalvarLancamento) =>
    this.req<Lancamento>(`/lancamentos/${id}`, this.json("PUT", l));
  removerLancamento = (id: string) => this.req<void>(`/lancamentos/${id}`, { method: "DELETE" });

  resumoMensal = (ano: number, mes: number) => this.req<ResumoMensal>(`/resumos/mensal?ano=${ano}&mes=${mes}`);
  resumoAnual = (ano: number) => this.req<ResumoAnual>(`/resumos/anual?ano=${ano}`);
  receitasBrutas = (ano: number, mes: number) =>
    this.req<RelatorioReceitasBrutas>(`/resumos/receitas-brutas?ano=${ano}&mes=${mes}`);
  exportarCsv = (ano: number) => this.req<Blob>(`/lancamentos/exportar.csv?ano=${ano}`, {}, true);
}

// ─── Modo demonstração (sem back-end, dados no navegador) ───────────────────

const CHAVE_DEMO = "caixa-mei:demo";

const CATEGORIAS_PADRAO: Categoria[] = [
  ["0001-000000000001", "Vendas", "Receita"],
  ["0001-000000000002", "Serviços prestados", "Receita"],
  ["0001-000000000003", "Outras receitas", "Receita"],
  ["0002-000000000001", "DAS", "Despesa"],
  ["0002-000000000002", "Fornecedores", "Despesa"],
  ["0002-000000000003", "Aluguel", "Despesa"],
  ["0002-000000000004", "Internet e telefone", "Despesa"],
  ["0002-000000000005", "Marketing", "Despesa"],
  ["0002-000000000006", "Transporte", "Despesa"],
  ["0002-000000000007", "Outras despesas", "Despesa"],
].map(([sufixo, nome, tipo]) => ({
  id: `8f1c0b52-${sufixo.slice(0, 4)}-4c3e-9a10-${sufixo.slice(5)}`,
  nome, tipo: tipo as TipoLancamento, padrao: true,
}));

interface EstadoDemo {
  perfil: Perfil;
  categorias: Categoria[];
  lancamentos: Lancamento[];
}

/** Gera ~14 meses de movimento de uma confeitaria fictícia, sempre igual (PRNG com semente). */
function gerarDadosDemo(): EstadoDemo {
  let semente = 42;
  const rnd = () => ((semente = (semente * 16807) % 2147483647) - 1) / 2147483646;
  const cat = (nome: string) => CATEGORIAS_PADRAO.find((c) => c.nome === nome)!;
  const hoje = new Date();
  const lancamentos: Lancamento[] = [];
  const p2 = (n: number) => String(n).padStart(2, "0");
  let id = 0;

  const add = (tipo: TipoLancamento, descricao: string, valor: number, data: string, categoria: string,
    natureza: Lancamento["natureza"] = null, nota = false) => {
    const c = cat(categoria);
    lancamentos.push({
      id: `demo-${++id}`, tipo, descricao, valor: Math.round(valor * 100) / 100, data,
      categoriaId: c.id, categoria: c.nome, natureza: tipo === "Receita" ? natureza ?? "PrestacaoServicos" : null,
      comNotaFiscal: nota,
    });
  };

  for (let i = 13; i >= 0; i--) {
    const d = new Date(hoje.getFullYear(), hoje.getMonth() - i, 1);
    const ano = d.getFullYear();
    const mes = d.getMonth() + 1;
    const ultimoDia = i === 0 ? hoje.getDate() : new Date(ano, mes, 0).getDate();
    const dia = (n: number) => `${ano}-${p2(mes)}-${p2(n)}`;
    const diaSorteado = () => dia(1 + Math.floor(rnd() * ultimoDia));
    // No mês corrente só entra o que já aconteceu até hoje.
    const fracao = ultimoDia / new Date(ano, mes, 0).getDate();
    const fixo = (n: number, f: () => void) => { if (n <= ultimoDia) f(); };
    const sazonal = mes === 12 || mes === 5 ? 1.45 : 1;

    const encomendas = Math.round((9 + Math.floor(rnd() * 7)) * fracao);
    for (let k = 0; k < encomendas; k++) {
      const tipoEncomenda = ["Bolo de aniversário", "Kit festa", "Bolo de casamento", "Docinhos (cento)", "Torta"][
        Math.floor(rnd() * 5)];
      add("Receita", `Encomenda: ${tipoEncomenda}`, (180 + rnd() * 420) * sazonal,
        diaSorteado(), "Vendas", "ProdutosIndustrializados", rnd() > 0.45);
    }
    if (rnd() > 0.4) fixo(12, () =>
      add("Receita", "Revenda de embalagens para festa", 90 + rnd() * 160, dia(12), "Vendas", "RevendaMercadorias"));
    if (rnd() > 0.6) fixo(18, () =>
      add("Receita", "Aula de confeitaria", 250 + rnd() * 150, dia(18), "Serviços prestados", "PrestacaoServicos", true));

    fixo(20, () => add("Despesa", "DAS do mês", 82.05, dia(20), "DAS"));
    fixo(3, () => add("Despesa", "Farinha, açúcar e chocolate", 600 + rnd() * 500 * sazonal, dia(3), "Fornecedores"));
    fixo(9, () => add("Despesa", "Embalagens e fitas", 120 + rnd() * 120, dia(9), "Fornecedores"));
    fixo(10, () => add("Despesa", "Internet e celular", 129.9, dia(10), "Internet e telefone"));
    if (rnd() > 0.5) fixo(15, () => add("Despesa", "Anúncio no Instagram", 50 + rnd() * 100, dia(15), "Marketing"));
    fixo(25, () => add("Despesa", "Gasolina das entregas", 140 + rnd() * 90, dia(25), "Transporte"));
  }

  return {
    perfil: { nomeEmpresa: "Doces da Ana (exemplo)", dataAbertura: `${hoje.getFullYear() - 2}-08-01` },
    categorias: CATEGORIAS_PADRAO,
    lancamentos,
  };
}

class DemoApi implements Api {
  readonly demo = true;

  private ler(): EstadoDemo {
    const salvo = localStorage.getItem(CHAVE_DEMO);
    if (salvo) return JSON.parse(salvo);
    const novo = gerarDadosDemo();
    this.gravar(novo);
    return novo;
  }
  private gravar(e: EstadoDemo) { localStorage.setItem(CHAVE_DEMO, JSON.stringify(e)); }
  private async espera() { await new Promise((r) => setTimeout(r, 120)); }

  async entrar() { localStorage.setItem(CHAVE_TOKEN, "demo"); }
  async cadastrar() { localStorage.setItem(CHAVE_TOKEN, "demo"); }
  sair() { localStorage.removeItem(CHAVE_TOKEN); localStorage.removeItem(CHAVE_DEMO); }
  logado() { return !!localStorage.getItem(CHAVE_TOKEN); }

  async perfil() { return this.ler().perfil; }
  async salvarPerfil(p: Perfil) { const e = this.ler(); e.perfil = p; this.gravar(e); return p; }
  async categorias() { return this.ler().categorias; }

  async criarCategoria(nome: string, tipo: TipoLancamento) {
    const e = this.ler();
    if (e.categorias.some((c) => c.tipo === tipo && c.nome.toLowerCase() === nome.trim().toLowerCase()))
      throw new ErroApi(`Já existe uma categoria "${nome.trim()}".`);
    const c: Categoria = { id: crypto.randomUUID(), nome: nome.trim(), tipo, padrao: false };
    e.categorias.push(c);
    this.gravar(e);
    return c;
  }

  async removerCategoria(id: string) {
    const e = this.ler();
    if (e.lancamentos.some((l) => l.categoriaId === id))
      throw new ErroApi("Essa categoria tem lançamentos. Mova os lançamentos antes de excluir.");
    e.categorias = e.categorias.filter((c) => c.id !== id || c.padrao);
    this.gravar(e);
  }

  async lancamentos(f: FiltroLancamentos) {
    await this.espera();
    const busca = f.busca?.trim().toLowerCase();
    const filtrados = this.ler().lancamentos
      .filter((l) => !f.ano || l.data.startsWith(`${f.ano}-${f.mes ? String(f.mes).padStart(2, "0") : ""}`))
      .filter((l) => !f.tipo || l.tipo === f.tipo)
      .filter((l) => !f.categoriaId || l.categoriaId === f.categoriaId)
      .filter((l) => !busca || l.descricao.toLowerCase().includes(busca))
      .sort((a, b) => b.data.localeCompare(a.data));
    const pagina = f.pagina ?? 1;
    const tamanho = f.tamanhoPagina ?? 50;
    return {
      itens: filtrados.slice((pagina - 1) * tamanho, pagina * tamanho),
      total: filtrados.length, numeroPagina: pagina, tamanhoPagina: tamanho,
    };
  }

  private validar(l: SalvarLancamento, e: EstadoDemo) {
    if (l.descricao.trim().length < 2) throw new ErroApi("A descrição deve ter entre 2 e 120 caracteres.");
    if (!(l.valor > 0)) throw new ErroApi("O valor deve ser maior que zero.");
    const c = e.categorias.find((x) => x.id === l.categoriaId);
    if (c && c.tipo !== l.tipo)
      throw new ErroApi(`A categoria "${c.nome}" não é de ${l.tipo === "Receita" ? "receita" : "despesa"}.`);
    return {
      ...l,
      descricao: l.descricao.trim(),
      categoria: c?.nome ?? null,
      natureza: l.tipo === "Receita" ? l.natureza ?? "PrestacaoServicos" : null,
      comNotaFiscal: l.tipo === "Receita" && l.comNotaFiscal,
    };
  }

  async criarLancamento(l: SalvarLancamento) {
    const e = this.ler();
    const novo: Lancamento = { id: crypto.randomUUID(), ...this.validar(l, e) };
    e.lancamentos.push(novo);
    this.gravar(e);
    return novo;
  }

  async atualizarLancamento(id: string, l: SalvarLancamento) {
    const e = this.ler();
    const i = e.lancamentos.findIndex((x) => x.id === id);
    if (i < 0) throw new ErroApi("Lançamento não encontrado.");
    e.lancamentos[i] = { id, ...this.validar(l, e) };
    this.gravar(e);
    return e.lancamentos[i];
  }

  async removerLancamento(id: string) {
    const e = this.ler();
    e.lancamentos = e.lancamentos.filter((l) => l.id !== id);
    this.gravar(e);
  }

  async resumoMensal(ano: number, mes: number): Promise<ResumoMensal> {
    await this.espera();
    const doMes = (await this.lancamentos({ ano, mes, tamanhoPagina: 10_000 })).itens;
    const porCategoria = (tipo: TipoLancamento) => {
      const itens = doMes.filter((l) => l.tipo === tipo);
      const total = itens.reduce((s, l) => s + l.valor, 0);
      const grupos = new Map<string, CategoriaResumo>();
      for (const l of itens) {
        const g = grupos.get(l.categoriaId ?? "") ??
          { categoriaId: l.categoriaId, categoria: l.categoria ?? "Sem categoria", total: 0, percentual: 0 };
        g.total += l.valor;
        grupos.set(l.categoriaId ?? "", g);
      }
      return [...grupos.values()]
        .map((g) => ({ ...g, total: r2(g.total), percentual: total ? Math.round((g.total / total) * 1000) / 10 : 0 }))
        .sort((a, b) => b.total - a.total);
    };
    const receitas = r2(doMes.filter((l) => l.tipo === "Receita").reduce((s, l) => s + l.valor, 0));
    const despesas = r2(doMes.filter((l) => l.tipo === "Despesa").reduce((s, l) => s + l.valor, 0));
    return {
      ano, mes, receitas, despesas, saldo: r2(receitas - despesas),
      receitasPorCategoria: porCategoria("Receita"), despesasPorCategoria: porCategoria("Despesa"),
    };
  }

  async resumoAnual(ano: number): Promise<ResumoAnual> {
    await this.espera();
    const doAno = (await this.lancamentos({ ano, tamanhoPagina: 100_000 })).itens;
    const meses = Array.from({ length: 12 }, (_, i) => {
      const m = doAno.filter((l) => Number(l.data.slice(5, 7)) === i + 1);
      const receitas = r2(m.filter((l) => l.tipo === "Receita").reduce((s, l) => s + l.valor, 0));
      const despesas = r2(m.filter((l) => l.tipo === "Despesa").reduce((s, l) => s + l.valor, 0));
      return { mes: i + 1, receitas, despesas, saldo: r2(receitas - despesas) };
    });
    const receitas = r2(meses.reduce((s, m) => s + m.receitas, 0));
    const despesas = r2(meses.reduce((s, m) => s + m.despesas, 0));
    return {
      ano, receitas, despesas, saldo: r2(receitas - despesas), meses,
      limiteMei: calcularLimite(ano, meses.map((m) => m.receitas), this.ler().perfil.dataAbertura, new Date()),
    };
  }

  async receitasBrutas(ano: number, mes: number): Promise<RelatorioReceitasBrutas> {
    const r = (await this.lancamentos({ ano, mes, tipo: "Receita", tamanhoPagina: 10_000 })).itens;
    const soma = (n: Lancamento["natureza"], nota: boolean) =>
      r2(r.filter((l) => l.natureza === n && l.comNotaFiscal === nota).reduce((s, l) => s + l.valor, 0));
    const base = {
      revendaComNota: soma("RevendaMercadorias", true), revendaSemNota: soma("RevendaMercadorias", false),
      industrializadosComNota: soma("ProdutosIndustrializados", true),
      industrializadosSemNota: soma("ProdutosIndustrializados", false),
      servicosComNota: soma("PrestacaoServicos", true), servicosSemNota: soma("PrestacaoServicos", false),
    };
    const totalRevenda = r2(base.revendaComNota + base.revendaSemNota);
    const totalIndustrializados = r2(base.industrializadosComNota + base.industrializadosSemNota);
    const totalServicos = r2(base.servicosComNota + base.servicosSemNota);
    return {
      ano, mes, empresa: this.ler().perfil.nomeEmpresa, ...base, totalRevenda, totalIndustrializados, totalServicos,
      totalGeral: r2(totalRevenda + totalIndustrializados + totalServicos),
    };
  }

  async exportarCsv(ano: number) {
    const itens = (await this.lancamentos({ ano, tamanhoPagina: 100_000 })).itens;
    const linhas = itens.map((l) =>
      [l.data.split("-").reverse().join("/"), l.tipo, l.descricao, l.categoria ?? "", l.natureza ?? "",
        l.comNotaFiscal ? "Sim" : "Não", l.valor.toFixed(2).replace(".", ",")].join(";"));
    return new Blob(["﻿Data;Tipo;Descrição;Categoria;Natureza;Nota fiscal;Valor\n" + linhas.join("\n")],
      { type: "text/csv;charset=utf-8" });
  }
}

const r2 = (v: number) => Math.round(v * 100) / 100;

let instancia: Api | null = null;

/** Com NEXT_PUBLIC_API_URL usa a API .NET; sem ela, roda o modo demonstração no navegador. */
export function api(): Api {
  if (!instancia) {
    const base = process.env.NEXT_PUBLIC_API_URL;
    instancia = base ? new HttpApi(base.replace(/\/$/, "")) : new DemoApi();
  }
  return instancia;
}
