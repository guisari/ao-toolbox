# Changelog

Todas as mudanças notáveis do projeto **AO Toolbox** serão documentadas neste arquivo.

## [1.1.1] - 2026-11-29

### Melhorado (UI / UX)
- **Ordenação Completa de Colunas (`A–Z` / `Z–A` e Numérica):**
  - Todos os cabeçalhos de tabelas em todos os 4 módulos agora possuem `SortMemberPath` dedicado, destaque visual ao passar o mouse e setas indicadoras (`▲` / `▼`), além de botões rápidos `A→Z` / `Z→A` nas barras de ferramentas.
  - Colunas compostas foram desmembradas (ex.: Cidade separada de Preço) para permitir ordenação alfabética e numérica independente.
- **Interface Mais Limpa e Espaçosa:**
  - Novas barras de rolagem escuras finas (`8px`), abas minimalistas, tipografia limpa sem excesso de ícones e caixas de busca com marcador de texto (*placeholder*) e botão `✕` para limpar.
  - Filtros secundários organizados em seções retráteis (`Expander`) e novo botão **`◀ Ocultar Filtros`** em todos os módulos para visualização das tabelas em tela cheia.
  - Atalhos globais de teclado: `F5` (atualizar preços ao vivo), `Ctrl+F` (buscar na aba atual) e `Ctrl+1..4` (alternar rapidamente entre módulos).

### Adicionado nos Módulos
- **Caerleon Advisor:** Contador ao vivo do progresso de itens marcados como comprados + filtro rápido (*Só Venda Instantânea* / *Só Alta Confiança*).
- **Planejador de Refino:** Botões de cópia rápida (`Copiar Refinado` / `Copiar Bruto`), exportação para **CSV** e comparativo direto *Com Foco vs. Sem Foco* na calculadora de lote.
- **Planejador de Crafting:** Adicionadas receitas de **Culinária (`Caerleon`, lotes de 10)** e **Alquimia (`Brecilien`, lotes de 5)**, além de exportação para **CSV**.
- **Fazendas & Ilhas:** Busca instantânea em Hortas e Animais, cópia rápida de nomes, exportação **CSV** e **Calculadora de Payback de Compra/Expansão de Ilha**.

## [1.1.0] - 2026-11-29

### Adicionado
- Módulos **Planejador de Refino**, **Planejador de Crafting** e **Fazendas & Ilhas**, além do cliente compartilhado `AmericasMarketClient`.

## [1.0.0] - 2026-11-29

### Adicionado
- Lançamento inicial do **AO Toolbox** com arquitetura modular (`IToolboxModule` + `ShellWindow`) e módulo **Caerleon Advisor**.
