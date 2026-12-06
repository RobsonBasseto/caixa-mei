import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Caixa MEI · controle financeiro para MEI",
  description:
    "Controle de receitas e despesas para Microempreendedor Individual, com alerta do limite anual e relatório mensal de receitas brutas.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="pt-BR" className="h-full">
      <body className="min-h-full">{children}</body>
    </html>
  );
}
