# Changelog

Todas as mudanças notáveis do projeto **AO Toolbox** serão documentadas neste arquivo.

## [1.1.0] - 2026-11-29

### Adicionado
- **Cliente Compartilhado `AmericasMarketClient` (`Core`):** Motor centralizado com compressão GZip, paralelismo controlado e cache inteligente para servir todos os módulos do aplicativo.
- **Módulo `⛏️ Planejador de Refino`:**
  - Calculadora de lucro para Tábuas, Barras de Metal, Couro, Tecido e Blocos de Pedra (`T3`–`T8`, `.0`–`.4`).
  - Cálculo exato de RRR (`36,7%` / `53,9%` + bônus diário), eficiência de Foco por especialização `T4`–`T8`, taxa de nutrição e planejador interativo de compra de lotes.
- **Módulo `🔨 Planejador de Crafting`:**
  - Calculadora de receitas de equipamentos (`T4`–`T8`, `.0`–`3`) com mapeamento automático das 7 cidades bônus (`24,8%` / `47,9%`) e suporte a RRR customizado de Hideout.
  - Comparação de venda entre Cidades Reais e Mercado Negro, cálculo de `Prata / Foco` e gerador de lista de materiais por lote.
- **Módulo `🌾 Fazendas & Ilhas`:**
  - Calculadoras ao vivo para Hortas (`T1`–`T8`), Jardins de Ervas (`T2`–`T8`) e Criação de Animais no Pasto (produção contínua de Leite/Ovos vs. Abate no Açougue com Comida Favorita).
  - Guia completo integrado dentro do aplicativo com tabelas de bônus `+10%` por cidade, estratégia de Foco (`1.000` → `125` foco/semente) e expansão de ilhas.

## [1.0.0] - 2026-11-29

### Adicionado
- Lançamento inicial do **AO Toolbox** com arquitetura modular (`IToolboxModule` + `ShellWindow`) e módulo **Caerleon Advisor**.
