# Changelog

Todas as mudanças notáveis do projeto **AO Toolbox** serão documentadas neste arquivo.

## [1.3.0] - 2026-11-29

### Adicionado & Evoluído
- **Transformação do *Caerleon Advisor* em `⚖ Planejador de Marketflip`:**
  - Liberdade total para escolher **qualquer Cidade de Compra** (uma cidade específica como *Fort Sterling* / *Martlock* / *Caerleon* ou múltiplas cidades) e **qualquer Mercado de Venda** além de Caerleon: **todas as 5 Cidades Reais (rotas 100% seguras `0 ZV`)**, **Mercado Negro (NPC)**, **Caerleon (Jogadores)**, **Brecilien** e **Flip Local na Mesma Cidade (sem viagem)**.
  - Faixa comparativa dinâmica (compara automaticamente destinos quando uma cidade de compra é fixada, ou melhores rotas diretas `Origem → Destino`) e botão **`🗺`** individual também em cada linha da tabela e no Simulador.
- **Mapa Interativo Reconstruído com 100% dos Dados Oficiais (`world.xml`):**
  - Substituído o grafo aproximado pelas **136 zonas reais** e **250 conexões exatas de portais** extraídas diretamente do cliente oficial do Albion Online (`ao-data/ao-bin-dumps/cluster/world.xml`), eliminando qualquer ligação inexistente entre mapas e posicionando cada zona em sua coordenada real de jogo.
- **Menu Interativo de Ordenação e Filtro nos Cabeçalhos de Coluna:**
  - Clicar no topo de qualquer coluna (em todos os módulos) agora abre um painel estilo planilha com **duas opções explícitas e separadas (`▲ Ordenar de A → Z` e `▼ Ordenar de Z → A`)**, **filtro de texto ao vivo** e **lista de seleção dos valores demonstrados naquela coluna** (com indicador visual `⧩` nas colunas filtradas).
- **Sistema Automático de Backups por Versão (`Backup.bat` + `backups/`):**
  - Arquivado o backup completo da `v1.2.0` (`backups/v1.2.0/`) e integrado o `Backup.bat` ao `Compile.bat` para salvar automaticamente o `.exe` e o `.zip` do código-fonte de cada nova versão compilada (`backups/v1.3.0/`, etc.).

## [1.2.0] - 2026-11-29

### Adicionado
- Introdução inicial do módulo **`🗺 Mapa & Rotas`** e integração de navegação entre módulos.

## [1.1.1] - 2026-11-29

### Melhorado (UI / UX)
- Interface limpa, barras retráteis (`◀ Ocultar Filtros`), exportações CSV e melhorias nos 4 módulos base.

## [1.1.0] - 2026-11-29

### Adicionado
- Módulos **Planejador de Refino**, **Planejador de Crafting** e **Fazendas & Ilhas**.

## [1.0.0] - 2026-11-29

### Adicionado
- Lançamento inicial do **AO Toolbox**.
