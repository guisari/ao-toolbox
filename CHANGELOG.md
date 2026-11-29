# Changelog

Todas as mudanças notáveis do projeto **AO Toolbox** serão documentadas neste arquivo.

O formato segue [Keep a Changelog](https://keepachangelog.com/pt-BR/1.0.0/) e o projeto adota [Versionamento Semântico](https://semver.org/lang/pt-BR/).

## [1.0.0] - 2026-11-29

### Adicionado
- **Arquitetura Modular (`AO Toolbox Core & Shell`):**
  - Estrutura extensível baseada em `IToolboxModule` e `ShellWindow` com navegação superior em abas para isolar cada ferramenta do aplicativo.
  - Central **Módulos & Sobre** para visualização de módulos ativos, status do servidor Americas e manutenção de cache.
  - Catálogo global compartilhado com sincronização automática de nomes oficiais em **PT-BR** e **EN-US** (`ao-bin-dumps`).
  - Cache assíncrono em disco e memória para ícones oficiais de itens e armazenamento isolado de preferências por módulo (`ModuleSettingsStore`).
- **Módulo `Caerleon Advisor` (`v1.0.0`):**
  - Análise em tempo real do servidor **Americas (`west.albion-online-data.com`)** para o **Mercado Negro (NPC)** e **Mercado de Caerleon**.
  - Alocador inteligente de orçamento com diversificação configurável por item e comparativo entre Cidades Reais (`Martlock`, `Bridgewatch`, `Fort Sterling`, `Lymhurst`, `Thetford`, `Brecilien`).
  - Cálculo exato de impostos (`4%` com Premium / `8%` sem Premium) e taxas de listagem/pedido (`2,5%`).
  - Validação contra histórico de 7 dias para cálculo de liquidez diária e proteção contra ordens artificialmente infladas.
  - Janela nativa de **Simulador & Raio-X de Taxas**, botões de cópia rápida (`Copiar PT` / `Copiar EN`) e exportação para **CSV**.
