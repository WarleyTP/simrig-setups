# SimRig Setups

**Troque de volante sem remapear tudo.** Salve o mapeamento de controles de cada combinação de base + aro e carregue com um clique, jogo por jogo.

**Switch wheels without remapping everything.** Save the control mapping for each wheelbase + rim combo and load it with one click, game by game. → [English below](#english)

> ⚠️ **Somente PC (Windows 10/11).** O SimRig Setups troca arquivos de configuração dos jogos no computador. **Não funciona em consoles/videogames** (PlayStation, Xbox, Switch).

![SimRig Setups](docs/screenshot-pt-BR.png)

## Download

1. Baixe o arquivo `.zip` da versão mais recente em **[Releases](../../releases/latest)**.
2. Extraia em qualquer pasta (ex.: `Documentos\SimRig Setups`).
3. Abra **SimRig Setups.exe**. Não precisa instalar nada: o .NET Framework 4.8 já vem no Windows 10/11.

> O Windows pode mostrar o aviso "O Windows protegeu o computador" porque o app ainda não tem assinatura digital. Clique em **Mais informações → Executar assim mesmo**.

## O que ele faz

- **Setups por jogo e por equipamento**: ex. *T818 + SF1000*, *R16 Ultra + KS Pro*, cada um com o logo da marca.
- **Carregar com um clique**: copia o mapeamento salvo para os arquivos do jogo. Antes, faz **backup automático** do que estava lá.
- **Avisa se o jogo estiver aberto** (o jogo regravaria os controles ao sair).
- **⟳ Atualizar e 🗑 Excluir** em cada setup: fez um ajuste fino no jogo? Um clique em **⟳** (ou no selo **EM USO · ⟳ ATUALIZAR**, ou no botão **⟳ Atualizar setup em uso**) grava a mudança no setup.
- **Copiar e renomear** setups para criar variações a partir de um existente; o selo **ALTERADO · SALVAR** aparece quando o jogo tem ajustes ainda não salvos.
- **Adicionar jogo** procura os jogos numa pasta ou partição e preenche tudo sozinho (nome, banner, processo e arquivos de controle).
- **Importa** os perfis que você já tem no **Content Manager** (Assetto Corsa) e no **ACC**.
- **Acompanha o Content Manager** (Assetto Corsa, somente leitura): mostra em uso o setup do carro selecionado lá, quantos carros usam cada volante e avisa quando um preset mudou (**MUDOU NO CM · ⟳**). O Content Manager nunca é alterado.
- **10 idiomas**, **cor de destaque** configurável e logos das marcas (Thrustmaster, Moza, Fanatec, Logitech, Simagic, Simucube, Asetek, Cammus, PXN, Conspit, Turtle Beach, Heusinkveld…).

![Content Manager](docs/content-manager.png)

### Jogos com configuração automática

| Jogo | Arquivos de controle |
|---|---|
| Le Mans Ultimate | `UserData\player\direct input.json`, `current controls.json` |
| Assetto Corsa EVO | `Saved Games\ACE\input_*` (versões antigas: `Documentos\ACE`) |
| Assetto Corsa Competizione | `Documentos\Assetto Corsa Competizione\Config\controls.json` |
| Assetto Corsa | `Documentos\Assetto Corsa\cfg\controls.ini` |
| KartKraft | `%LOCALAPPDATA%\project_k\Saved\Config\WindowsNoEditor\Input.ini` |
| F1 2020 a F1 25 | perfil do jogo no Steam (`userdata\…\remote\savegame@profile*`) |
| iRacing | `Documentos\iRacing\controls.cfg`, `joyCalib.yaml` |

Outros jogos podem ser adicionados: o app sugere os arquivos que parecem ser de controles e você confirma.

## Como usar

1. Abra o jogo e mapeie os controles para o volante que está usando. Feche o jogo.
2. No SimRig Setups, clique em **💾 Salvar setup atual** e informe marca, base e aro.
3. Repita para cada combinação. Para trocar, feche o jogo e clique em **CARREGAR** no cartão desejado.

**Onde ficam os dados:** na própria pasta do app (modo portátil). Se a pasta não permitir gravação (ex.: *Arquivos de Programas*), os dados vão para `Documentos\SimRig Setups`.

## Idiomas

Português (Brasil e Portugal), English, Español, Français, Deutsch, Nederlands, Italiano, 日本語 e 简体中文.
Para criar outro idioma, copie um arquivo de [`src/idiomas`](src/idiomas), traduza e salve com o código do idioma (ex.: `ko.txt`). Contribuições são bem-vindas!

## Compilar a partir do código

Não precisa de Visual Studio: usa o compilador C# que já vem no Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

O app é gerado em `dist\`.

## Apoie o projeto

O SimRig Setups é gratuito. Se ele te ajuda, considere [pagar um café pelo PayPal](https://www.paypal.com/donate/?hosted_button_id=FFBQFLBQYPTZN). ☕

## Aviso

Projeto independente, sem vínculo com Thrustmaster, Moza, Fanatec, Logitech, Simagic, Simucube, Asetek, Kunos Simulazioni, Studio 397, Motorsport Games, EA/Codemasters, iRacing ou qualquer outro fabricante. Marcas e logos pertencem aos seus donos e **não são distribuídos** com o app: os logos de jogos vêm do cache do Steam do próprio usuário, os de Fanatec e Moza do software do fabricante instalado no PC, e qualquer logo pode ser escolhido pelo usuário.

Use por sua conta e risco: o app sempre faz backup antes de trocar arquivos, mas guarde cópias dos seus perfis importantes.

## Licença

[MIT](LICENSE)

---

<a id="english"></a>
## English

> ⚠️ **PC only (Windows 10/11).** SimRig Setups swaps game configuration files on your computer. **It does not work on consoles** (PlayStation, Xbox, Switch).

![SimRig Setups](docs/screenshot-en.png)

**Download:** get the latest `.zip` from **[Releases](../../releases/latest)**, extract it anywhere and run **SimRig Setups.exe** (no install needed; .NET Framework 4.8 ships with Windows 10/11). If Windows SmartScreen warns you, click **More info → Run anyway**.

**Features**
- Setups per game and per hardware (e.g. *T818 + SF1000*, *R16 Ultra + KS Pro*), with brand logos.
- One-click load with **automatic backup**; warns if the game is running.
- **⟳ Update and 🗑 Delete** on every setup: fine-tuned something in the game? One click on **⟳** (or the **IN USE · ⟳ UPDATE** badge, or the **⟳ Update setup in use** button) stores it.
- **Copy and rename** setups; the **CHANGED · SAVE** badge appears when the game has unsaved adjustments.
- **Add game** scans a folder or drive and fills everything in (name, banner, process, control files).
- **Imports** your existing **Content Manager** (Assetto Corsa) and **ACC** profiles.
- **Follows Content Manager** (Assetto Corsa, read-only): shows the setup of the car selected there as in use, how many cars use each wheel, and flags presets that changed (**CHANGED IN CM · ⟳**). Content Manager is never modified.
- **10 languages**, configurable **accent color**, brand logos for the main sim racing manufacturers.

**Automatic setup:** Le Mans Ultimate, Assetto Corsa EVO, Assetto Corsa Competizione, Assetto Corsa, KartKraft, F1 2020–F1 25 and iRacing. Other games can be added manually with suggested files.

**How to use:** map the controls in the game and close it → click **💾 Save current setup** → repeat for each combo → to switch, close the game and click **LOAD**.

**Build from source:** `powershell -ExecutionPolicy Bypass -File build.ps1` (output in `dist\`).

**Support:** the app is free. If it helps you, you can [buy me a coffee via PayPal](https://www.paypal.com/donate/?hosted_button_id=FFBQFLBQYPTZN). ☕

**Disclaimer:** independent project, not affiliated with any hardware maker or game studio. Trademarks and logos belong to their owners and are **not distributed** with the app. Use at your own risk; the app always backs up before swapping files.

**License:** [MIT](LICENSE)
