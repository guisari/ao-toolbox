# ⚔️ AO Toolbox

![Version](https://img.shields.io/badge/version-1.4.0-f0b429)
![License](https://img.shields.io/badge/license-MIT-34d399)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-60a5fa)
![Server](https://img.shields.io/badge/Albion%20Server-Americas%20(West)-ef4444)

**AO Toolbox** é uma suíte desktop nativa, leve e **código aberto (MIT)** para jogadores de **Albion Online** (focada no servidor **Americas / West**).

Projetado com uma **arquitetura modular em abas**, cada funcionalidade vive em seu próprio módulo isolado dentro do mesmo executável (`AOToolbox.exe`), compartilhando recursos globais como o cliente de mercado Americas, o catálogo oficial de itens em **PT-BR / EN-US**, o sistema global de filtros de colunas e o cache local de ícones.

---

## 🧩 Módulos Inclusos (`v1.4.0`)

### 1. ⚖ Planejador de Marketflip (Mercado Negro & Caerleon)
- Arbitragem otimizada de orçamento permitindo definir em qual Cidade Real fazer a compra (*Martlock*, *Bridgewatch*, *Fort Sterling*, *Lymhurst*, *Thetford* ou *Brecilien*) rumo ao **Mercado Negro (NPC)** ou **Caerleon (Jogadores)**.
- Comparativo por cidade de compra, acompanhamento de compras, filtro anti-manipulação via histórico de 7 dias, Simulador de Quantidade, exportação CSV e **vínculo direto com 1 clique (`🗺`) para o Mapa Interativo**.

### 2. 🗺 Mapa Interativo do Continente Real & Filtro de Recursos
- Aparência cartográfica estilo jogo com imagem de terreno e costas gerada a partir das coordenadas oficiais `worldmapposition` (`ao-bin-dumps / world.xml`), brasões das facções, estradas e losangos de segurança (`III` a `VII`).
- **Filtro Interativo de Recursos (`Madeira`, `Minério`, `Fibra`, `Pelego` e `Pedra`):** Destaca visualmente no mapa todas as zonas que possuem o recurso e Tier desejado (`T2+`, `T4+`, `T5+`, `T6+`, `Só T7`), diferenciando abundância primária (`★★★`), secundária (`★★`) e terciária (`★`) com ícones oficiais do Albion.
- Algoritmo **Dijkstra Multi-Critério** com as **136 zonas e 250 conexões reais** (*Via The Underway*, *Superfície Anti-Gank*, *Mais Curta* e *100% Segura Azul/Amarela*) e consultor de montarias.

### 3. ⛏ Planejador e Calculadora de Refino
- Cálculo ao vivo de todas as linhas de refino (`T3` a `T8`, `.0` a `.4`: **Tábuas**, **Barras de Metal**, **Couro**, **Tecido** e **Blocos de Pedra**), RRR oficial (`36,7%` / `53,9%`) e `Prata / Foco`.

### 4. 🔨 Planejador e Calculadora de Crafting
- Avalia equipamentos (`T4` a `T8`, `.0` a `.3`), **Culinária (`Caerleon`) e Alquimia (`Brecilien`)**, mapeando as 7 cidades bônus (`24,8%` / `47,9%`) ou Hideouts.

### 5. 🌾 Guias e Calculadoras de Fazendas & Ilhas
- **Hortas, Ervas & Pastos (`T1` a `T8`):** Preços ao vivo, bônus `+10%` por cidade, retorno exato de sementes, **Simulador de Payback de Ilha** e guias integrados.

---

## ⌨️ Experiência de Uso & Filtros Avançados (`v1.3.0`)

- **Menu Interativo em Todas as Colunas (`Ordenar A→Z`, `Ordenar Z→A` + `Filtro de Valores`):** Clique sobre o cabeçalho de qualquer coluna em qualquer tabela para abrir opções separadas de ordenação crescente/decrescente, busca textual na coluna e checklist dos valores demonstrados.
- **Backups Automáticos por Versão (`backups/`):** Cada compilação gera automaticamente um snapshot completo da versão (`AOToolbox_vX.Y.Z.exe` + código-fonte `.zip`) em `backups/vX.Y.Z/`.

---

## 🚀 Como Compilar ou Executar

Qualquer Windows 10 ou Windows 11 já inclui o compilador nativo do `.NET Framework 4.8`. Basta executar:

```bat
Compile.bat
```

## 📄 Licença

Distribuído sob a licença **MIT**. Veja o arquivo [LICENSE](LICENSE) para mais detalhes.
