# Changelog

Todas as mudanças notáveis do projeto **AO Toolbox** serão documentadas neste arquivo.

## [1.4.1] - 2026-11-30

### Corrigido & Melhorado
- **Cálculo Estrito de Rota Mais Curta (Menor Nº de Mapas):**
  - Ajustado o algoritmo Dijkstra em `RoyalContinentGraph` para minimizar matematicamente o número exato de saltos de mapa (`1.0` por transição), usando segurança e alinhamento geométrico exclusivamente como desempate entre caminhos de mesmo tamanho (ex.: *Thetford → Caerleon* reduzido de 11 para **7 saltos**, *Fort Sterling → Caerleon* reduzido de 8 para **6 saltos**, *Lymhurst → Caerleon* reduzido de 8 para **7 saltos**).
  - Definida a estratégia **`Mais Curta (Menor Nº de Mapas — Padrão)`** como padrão em todo o Mapa Interativo, atalhos rápidos e botões `🗺` do Planejador de Marketflip (com migração automática de preferências salvas anteriormente), mantendo modos opcionais para *100% Segura* e *Menor Exposição Vermelha*.
- **Backup Automático:** Versão `v1.4.1` arquivada automaticamente em `backups/v1.4.1/`.

## [1.4.0] - 2026-11-29

### Melhorado & Adicionado
- **Mapa Interativo Estilo Jogo + Filtro Visual de Recursos:**
  - Nova renderização cartográfica de alta resolução do **Continente Real** (`RoyalTerrainRenderer`) alinhada às coordenadas oficiais `worldmapposition` da tela `M` do Albion Online (oceano cartografado, linha costeira, relevo sombreado dos 5 biomas, rosa dos ventos, estradas de pedra, brasões de facção e losangos `◇` de segurança com numerais romanos `III`–`VII`).
  - **Filtro de Coleta de Recursos no Mapa:** Barra superior interativa com ícones oficiais de **Madeira**, **Minério**, **Fibra**, **Pelego** e **Pedra**, filtro por Tier (`T2+`, `T4+`, `T5+`, `T6+`, `Só T7`) e opção `Só ★★★ (Abundante)`, iluminando no mapa onde encontrar cada recurso.
- **Planejador de Marketflip Enxuto e Focado:**
  - Mantida a escolha flexível da Cidade de Compra e restaurado o foco de destino exclusivamente em **Mercado Negro (NPC)**, **Caerleon (Jogadores)** ou **Ambos**, garantindo consultas rápidas e recomendações de alta liquidez.
- **Backup Automático:** Snapshot completo da `v1.4.0` arquivado em `backups/v1.4.0/` (mantendo `v1.2.0` e `v1.3.0`).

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
