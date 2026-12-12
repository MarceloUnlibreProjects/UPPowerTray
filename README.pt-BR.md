<div align="center">

<img src="docs/assets/Gamepad.png" alt="" width="64">

# UP PowerTray

**Troque o plano de energia em um clique pelo ícone ao lado do relógio.**

Windows 10 / 11 &nbsp; · &nbsp; v2.2.0 &nbsp; · &nbsp; C# / Windows Forms &nbsp; · &nbsp; 53.5 KiB

[English](README.md) &nbsp; | &nbsp; **Português**

[**Baixar para Windows ↓**](docs/downloads/UPPowerTray.exe?raw=true) &nbsp; · &nbsp; [Guia interativo](https://marcelounlibreprojects.github.io/UPPowerTray/?lang=pt) &nbsp; · &nbsp; [Relatar um problema](https://github.com/MarceloUnlibreProjects/UPPowerTray/issues)

![Configurações com três planos marcados](docs/assets/settings-pt.png)

</div>

Na captura, a folha verde indica o plano ativo. O controle roxo mostra a prévia de Alto desempenho, que está em edição. Os nomes dos planos dependem do Windows.

## Primeiros passos

1. **Baixe o aplicativo**<br>
   Salve **UPPowerTray.exe** em uma pasta fixa e abra com dois cliques. O aplicativo funciona no Windows 10 e 11 com .NET Framework 4.x. Dispensa instalador e conta.

2. **Escolha seus planos**<br>
   Marque os planos que quer alternar. Arraste os seis pontos para reordenar. Pelo teclado, marque com **Espaço** e mova a linha com **Alt + ↑ / ↓**. Selecione pelo menos um plano.

3. **Personalize os ícones**<br>
   Clique no nome do plano e escolha um dos 12 símbolos e uma das 11 cores. O botão multicolorido permite criar outra cor. O contorno lilás mostra o plano em edição. O selo verde **Ativo** indica o plano em uso no Windows.

4. **Salve e alterne**<br>
   Clique em **Salvar**. O plano atual continua ativo até você clicar no ícone da bandeja. **Cancelar**, **Esc** e **×** descartam as edições pendentes e mantêm o aplicativo ao lado do relógio.

## Controles da bandeja

![Menu do clique direito](docs/assets/menu-pt.png)

- **Clique simples**<br>
   Avança para o próximo plano marcado. Depois do último, volta ao primeiro. Se o plano ativo estiver fora da sequência, o clique ativa o primeiro da lista marcada. Com um só plano marcado, o clique ativa esse plano.

- **Clique duplo**<br>
   Abre as configurações sem trocar o plano. Para uma troca imediata no clique simples, desative **Abrir janela com dois cliques**. Com a opção ligada, o aplicativo aguarda o intervalo de clique duplo do Windows.

- **Clique direito**<br>
   Escolha qualquer plano instalado, até os desmarcados. **Abrir janela** mostra as configurações. **Sair** encerra o aplicativo e mantém o último plano ativo. Os nomes vêm do Windows e podem aparecer em outro idioma.

## Configurações e dúvidas

<details>
<summary><b>Como mudar o idioma?</b></summary>

O programa inicia em inglês. Escolha **Português** ou **English** na janela e salve. As caixas de diálogo do Windows seguem o idioma do sistema.

</details>

<details>
<summary><b>Como iniciar sem abrir a janela?</b></summary>

Ative **Iniciar com o Windows** e salve. Essa opção vem desativada e registra o executável com o argumento **--tray** para sua conta. Abrir o arquivo manualmente traz a janela de configurações de volta.

</details>

<details>
<summary><b>Onde está o ícone?</b></summary>

Abra a seta **^** perto do relógio e arraste o ícone para a barra. No Windows 11, o programa tenta exibir seu próprio ícone na primeira abertura se não houver escolha anterior. A versão do Explorer e as políticas do sistema podem afetar o resultado.

</details>

<details>
<summary><b>Por que um plano não aparece ou não muda?</b></summary>

Confira as Opções de Energia do Windows ou execute `powercfg /list`. Reabra as configurações após criar ou renomear planos. O UP PowerTray só alterna os planos existentes e preserva suas definições. Se o Windows bloquear a troca, confira as permissões e as políticas de energia. Trocas externas aparecem em até cinco segundos.

</details>

<details>
<summary><b>O que fica salvo?</b></summary>

Identificadores, ordem, seleção, ícones, cores, idioma e clique duplo ficam em `%LOCALAPPDATA%\UPPowerTray\config.xml`. A inicialização usa `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. A visibilidade no Windows 11 usa a entrada do aplicativo em `HKCU\Control Panel\NotifyIconSettings`. O programa funciona offline. O botão GitHub abre o navegador.

</details>

<details>
<summary><b>Como atualizar ou mover?</b></summary>

Salve e escolha **Sair** no menu da bandeja antes de substituir o arquivo. Se usava o Gaming Tray, encerre-o primeiro. A nova versão lê a configuração antiga enquanto não houver uma nova. Salve uma vez no destino definitivo com a opção de inicialização desejada.

</details>

<details>
<summary><b>Como remover?</b></summary>

Desative **Iniciar com o Windows**, salve, escolha **Sair** e apague o executável. Para limpar as preferências, remova também o arquivo de configuração. Se atualizou do Gaming Tray, pode haver uma cópia antiga em `%LOCALAPPDATA%\GamingTray\config.xml`.

</details>

<details>
<summary><b>Como verificar o arquivo baixado?</b></summary>

No PowerShell, entre na pasta do download e execute `Get-FileHash .\UPPowerTray.exe -Algorithm SHA256`. Compare o resultado da versão 2.2.0 com o valor abaixo.

```text
2315ECF69912C6490B8F02C4402BBD9D142FB917C75C91F9A2DAA18647428348
```

</details>

<details>
<summary><b>Como compilar e testar?</b></summary>

Na pasta do código-fonte, em Windows de 64 bits com o compilador do .NET Framework, encerre o aplicativo e execute `.\build.ps1` no PowerShell. O resultado é `UPPowerTray.exe`. Execute `.\tests\Run.ps1 -Tray` para testar configurações e cliques simulados. Acrescente `-TestVisibility` no Windows 11 para testar a visibilidade de um ícone temporário.

</details>

## Créditos

[Unlibre Projects](https://github.com/MarceloUnlibreProjects) · [@MarceloUnlibreProjects](https://github.com/MarceloUnlibreProjects)

![Janela de créditos](docs/assets/credits-pt.png)
