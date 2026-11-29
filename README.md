# ⚔️ AO Toolbox

![Version](https://img.shields.io/badge/version-1.1.0-f0b429)
![License](https://img.shields.io/badge/license-MIT-34d399)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-60a5fa)
![Server](https://img.shields.io/badge/Albion%20Server-Americas%20(West)-ef4444)

**AO Toolbox** é uma suíte desktop nativa, leve e **código aberto (MIT)** para jogadores de **Albion Online** (focada no servidor **Americas / West**).

Projetado com uma **arquitetura modular em abas**, cada funcionalidade vive em seu próprio módulo isolado dentro do mesmo executável (`AOToolbox.exe`), compartilhando recursos globais como o cliente de mercado Americas, o catálogo oficial de itens em **PT-BR / EN-US** e o cache local de ícones.

---

## 🧩 Módulos Inclusos (`v1.1.0`)

### 1. ⚔️ Caerleon Advisor (Mercado Negro & Caerleon)
- Alocador inteligente de orçamento entre Cidades Reais e **Caerleon** (**Mercado Negro NPC** e **Mercado de Jogadores**).
- Comparativo de viagem única vs. multi-cidades, cálculo exato de taxas, filtro anti-manipulação via histórico de 7 dias, Simulador de Quantidade e exportação CSV.

### 2. ⛏️ Planejador e Calculadora de Refino
- Cálculo ao vivo de todas as linhas de refino (`T3` a `T8`, `.0` a `.4`: **Tábuas**, **Barras de Metal**, **Couro**, **Tecido** e **Blocos de Pedra**).
- Aplica automaticamente a **Taxa de Retorno de Recursos (RRR)** oficial por Cidade Bônus (`36,7%` sem Foco | `53,9%` com Foco + bônus diários de `+10%`/`+20%`).
- Calcula **Eficiência de Foco** real baseada nas suas especializações `T4`–`T8` na Tábua do Destino (`Prata / Foco`), taxa de nutrição da estação e gera o **Plano Passo a Passo de Compra do Lote** (descontando os retornos sucessivos de RRR).

### 3. 🔨 Planejador e Calculadora de Crafting
- Avalia dezenas de equipamentos (`T4` a `T8`, `.0` a `.3`: Placa, Couro, Tecido, Armas de Guerreiro/Caçador/Mago, Bolsas, Capas e Secundárias).
- Mapeia automaticamente as **7 Cidades com Bônus de Crafting (+15% → `24,8%` sem Foco | `47,9%` com Foco)** ou aceita **RRR customizado de Hideout (Zona Preta)**.
- Compara venda nas **Cidades Reais** (zero risco de Zona Vermelha) contra o **Mercado Negro (Caerleon)** e gera a lista exata de materiais do lote.

### 4. 🌾 Guias e Calculadoras de Fazendas & Ilhas
- **Hortas & Jardins de Ervas (`T1` a `T8`):** Calcula colheita diária, bônus local de `+10%` por cidade, retorno exato de sementes sem regar (`0%`–`93,3%`) vs. regando com Foco (`200%`–`106,7%`), custo de Foco escalonado (`1.000` até `125` foco/semente no `100/100`) e projeção de lucro de 30 dias.
- **Pastos e Criação de Animais (`T3` a `T8`):** Compara produção contínua de **Ovos e Leite** contra **Criação p/ Abate no Açougue (Carnes Cruas)** aplicando a economia de `50%` da **Comida Favorita**.
- **Guias Completos Integrados:** Tabelas oficiais de bônus por cidade, quando vale a pena usar Foco na ilha vs. guardar para Refino/Craft, regra da comida favorita e expansão de ilhas.

---

## 🚀 Como Compilar ou Executar

### Compilar do Código-Fonte (Zero Dependências Externas)
Qualquer Windows 10 ou Windows 11 já inclui o compilador nativo do `.NET Framework 4.8`. Basta executar:

```bat
Compile.bat
```
O executável nativo `AOToolbox.exe` será gerado na raiz do projeto em ~2 segundos.

---

## 🏗️ Estrutura Modular do Projeto

```text
src/
├── Core/                         # Infraestrutura compartilhada (AmericasMarketClient, Catálogo PT-BR, Cache de Ícones, Tema WPF)
├── Shell/
│   └── ShellWindow.cs            # Janela principal com barra de abas superior entre módulos
└── Modules/
    ├── CaerleonAdvisor/          # Módulo 1: Arbitragem Caerleon & Black Market
    ├── RefiningPlanner/          # Módulo 2: Planejador e Calculadora de Refino
    ├── CraftingPlanner/          # Módulo 3: Planejador e Calculadora de Crafting
    └── FarmingGuide/             # Módulo 4: Guias e Calculadoras de Fazendas & Ilhas
```

## 📄 Licença

Distribuído sob a licença **MIT**. Veja o arquivo [LICENSE](LICENSE) para mais detalhes.
