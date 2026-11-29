# ⚔️ AO Toolbox

![Version](https://img.shields.io/badge/version-1.2.0-f0b429)
![License](https://img.shields.io/badge/license-MIT-34d399)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-60a5fa)
![Server](https://img.shields.io/badge/Albion%20Server-Americas%20(West)-ef4444)

**AO Toolbox** é uma suíte desktop nativa, leve e **código aberto (MIT)** para jogadores de **Albion Online** (focada no servidor **Americas / West**).

Projetado com uma **arquitetura modular em abas**, cada funcionalidade vive em seu próprio módulo isolado dentro do mesmo executável (`AOToolbox.exe`), compartilhando recursos globais como o cliente de mercado Americas, o catálogo oficial de itens em **PT-BR / EN-US**, o vínculo de navegação de rotas e o cache local de ícones.

---

## 🧩 Módulos Inclusos (`v1.2.0`)

### 1. ⚔ Caerleon Advisor (Mercado Negro & Caerleon)
- Alocador inteligente de orçamento entre Cidades Reais e **Caerleon** (**Mercado Negro NPC** e **Mercado de Jogadores**).
- Comparativo de viagem única vs. multi-cidades, acompanhamento em tempo real dos itens comprados, filtro anti-manipulação via histórico de 7 dias, Simulador de Quantidade e exportação CSV.
- **Vínculo Direto com Mapa Interativo (`🗺 Ver Mapa`):** Envia com 1 clique a rota recomendada (incluindo múltiplas cidades de coleta e o valor exato da carga) diretamente para o planejador cartográfico.

### 2. 🗺 Mapa Interativo & Planejador de Rotas (Continente Real)
- Mapa vetorial interativo do **Continente Real** com zoom via scroll, arrastar (pan), inspeção de biomas/segurança ao passar o mouse e seleção rápida por clique (`Clique Esq.` = Origem, `Ctrl+Clique` = Parada, `Clique Dir.` = Destino).
- Algoritmo **Dijkstra Multi-Critério** com 4 modos táticos: **Via Subterrâneo (`Caerleon Underway`)**, **Superfície Anti-Gank** (evita gargalos críticos como *Wyre Forest*), **Mais Curta** e **100% Segura (Só Zonas Azuis/Amarelas)**.
- **Otimizador de Rotas Multi-Cidades:** Ordena automaticamente múltiplas paradas pelas Zonas Azuis/Amarelas do anel externo antes de fazer uma única entrada final em Zona Vermelha rumo a Caerleon.
- **Consultor de Montaria & Risco de Carga:** Recomenda montarias ideais (passiva de peso vs. carga segura) e dicas anti-gank conforme o valor em prata transportado.

### 3. ⛏ Planejador e Calculadora de Refino
- Cálculo ao vivo de todas as linhas de refino (`T3` a `T8`, `.0` a `.4`: **Tábuas**, **Barras de Metal**, **Couro**, **Tecido** e **Blocos de Pedra**).
- Aplica automaticamente a **Taxa de Retorno (RRR)** oficial por Cidade Bônus (`36,7%` sem Foco | `53,9%` com Foco + bônus diários), eficiência de Foco (`Prata / Foco`), comparativo direto *Com Foco vs. Sem Foco*, cópia rápida em PT-BR e exportação CSV.

### 4. 🔨 Planejador e Calculadora de Crafting
- Avalia equipamentos (`T4` a `T8`, `.0` a `.3`) **mais receitas de Culinária (`Caerleon`) e Alquimia (`Brecilien`)** considerando lotes reais (`10` pratos / `5` poções por receita).
- Mapeia automaticamente as **7 Cidades com Bônus de Crafting (+15% → `24,8%` sem Foco | `47,9%` com Foco)** ou aceita **RRR customizado de Hideout**.

### 5. 🌾 Guias e Calculadoras de Fazendas & Ilhas
- **Hortas, Ervas & Pastos (`T1` a `T8`):** Preços ao vivo, bônus `+10%` por cidade, retorno exato de sementes (`1.000` → `125` foco/slot), **Simulador de Payback de Ilha**, exportação CSV e **Guias Completos Integrados**.

---

## ⌨️ Experiência de Uso & Atalhos (`v1.2.0`)

- **Ordenação Completa em Todas as Colunas (`A–Z` / `Z–A` e Numérica):** Clique em qualquer cabeçalho de tabela (com indicador visual `▲` / `▼`) ou nos botões rápidos `A→Z` / `Z→A`.
- **Interface Limpa e Retrátil:** Seções avançadas recolhíveis e botão `◀ Ocultar Filtros` em todos os módulos para expandir tabelas e mapas em tela cheia.
- **Atalhos Globais:** `F5` atualiza preços ao vivo da aba aberta • `Ctrl+F` foca a barra de busca • `Ctrl+1` a `Ctrl+5` alterna entre os módulos (`Ctrl+6` abre a Central de Módulos).

---

## 🚀 Como Compilar ou Executar

Qualquer Windows 10 ou Windows 11 já inclui o compilador nativo do `.NET Framework 4.8`. Basta baixar `AOToolbox.exe` na aba **[Releases](../../releases)** ou compilar localmente executando:

```bat
Compile.bat
```

## 📄 Licença

Distribuído sob a licença **MIT**. Veja o arquivo [LICENSE](LICENSE) para mais detalhes.
