import { Casca } from "@/components/casca";

export default function LayoutApp({ children }: LayoutProps<"/">) {
  return <Casca>{children}</Casca>;
}
