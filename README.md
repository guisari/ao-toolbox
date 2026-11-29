# ⚔️ AO Toolbox

![Version](https://img.shields.io/badge/version-1.0.0-f0b429)
![License](https://img.shields.io/badge/license-MIT-34d399)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-60a5fa)
![Server](https://img.shields.io/badge/Albion%20Server-Americas%20(West)-ef4444)

**AO Toolbox** é uma suíte desktop nativa, leve e **código aberto (MIT)** para jogadores de **Albion Online** (focada no servidor **Americas / West**).

Projetado com uma **arquitetura modular em abas**, cada funcionalidade vive em seu próprio módulo isolado dentro do mesmo executável (`AOToolbox.exe`), compartilhando recursos globais como o catálogo oficial de itens em **PT-BR / EN-US** e o cache local de ícones.

---

## 🧩 Módulos Inclusos na v1.0.0

### 1. ⚔️ Caerleon Advisor (Mercado Negro & Caerleon)
Analisador completo de arbitragem e alocação inteligente de orçamento entre as Cidades Reais (`Martlock`, `Bridgewatch`, `Fort Sterling`, `Lymhurst`, `Thetford`, `Brecilien`) e **Caerleon** (**Mercado Negro NPC** e **Mercado de Jogadores**):
- **Plano de Compra Otimizado por Orçamento:** Informe quanto de prata deseja investir e receba uma carteira diversificada de itens e quantidades para comprar.
- **Comparativo de Viagem Única vs. Multi-Cidades:** Compare instantaneamente o lucro líquido saindo de cada Cidade Real e a quantidade de Zonas Vermelhas no trajeto.
- **Cálculo Exato de Taxas do Jogo:** Suporte a conta com ou sem **Premium** (`4%` vs `8%` de imposto), *Compra Instantânea* vs *Pedido de Compra (`+2,5%`)*, e *Venda Instantânea* vs *Pedido de Venda (`+2,5%`)* — incluindo compatibilidade de qualidades superiores nas ordens de compra do Mercado Negro.
- **Filtro Anti-Manipulação (Histórico de 7 Dias):** Verifica o volume diário real e o preço médio dos últimos 7 dias na API do *Albion Online Data Project* (`west.albion-online-data.com`), sinalizando e filtrando ordens artificialmente infladas.
- **Ferramentas In-Game:** Botões de 1 clique (`Copiar PT` / `Copiar EN`) para colar direto na busca do mercado dentro do Albion, *Simulador Interativo de Quantidade & Taxas* e exportação para **CSV**.

---

## 🚀 Como Usar

### Opção A: Baixar a Release Pronta
1. Acesse a aba **[Releases](../../releases)** deste repositório.
2. Baixe `AOToolbox.exe` da versão mais recente (`v1.0.0`) e execute com dois cliques — não requer instalar Python, Node.js ou .NET SDK externo.

### Opção B: Compilar do Código-Fonte (Zero Dependências Externas)
Qualquer instalação padrão do Windows 10 ou Windows 11 já inclui o compilador nativo do `.NET Framework 4.8`. Basta clonar o repositório e rodar:

```bat
Compile.bat
```
O executável nativo `AOToolbox.exe` será gerado na raiz do projeto em menos de 2 segundos.

---

## 🏗️ Arquitetura Modular (Como Adicionar Novas Abas)

O projeto é organizado para manter cada ferramenta desacoplada das demais:

```text
src/
├── Core/                         # Infraestrutura compartilhada (Catálogo PT-BR, Cache de Ícones, Tema WPF, Persistência)
│   └── IToolboxModule.cs         # Interface padrão implementada por cada aba/ferramenta
├── Shell/
│   └── ShellWindow.cs            # Janela principal com barra de navegação superior entre módulos
└── Modules/
    └── CaerleonAdvisor/          # Módulo 1: Caerleon & Black Market Advisor (100% isolado)
```

Para adicionar uma nova ferramenta no futuro (ex.: *Calculadora de Refino*, *Crafting com Foco*, *Ilhas*, *Builds*):
1. Crie uma pasta `src/Modules/<NovoModulo>/` implementando `IToolboxModule`.
2. Registre o módulo na lista `modules` em `src/Program.cs`.
3. Suas configurações serão salvas automaticamente de forma isolada em `cache/settings_<id-do-modulo>.json`.

---

## 📊 Fonte de Dados

Os preços e históricos de mercado são obtidos através da API pública e colaborativa do **[Albion Online Data Project](https://www.albion-online-data.com/)** (`west.albion-online-data.com`) e os nomes localizados via `ao-data/ao-bin-dumps`.

## 📄 Licença

Distribuído sob a licença **MIT**. Veja o arquivo [LICENSE](LICENSE) para mais detalhes.
