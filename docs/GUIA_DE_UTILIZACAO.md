# Guia de Utilização — WMS

Bem-vindo ao **WMS**, uma aplicação para Windows concebida para simplificar, organizar e proteger as suas ligações de **Ambiente de Trabalho Remoto (RDP)** utilizando exclusivamente funcionalidades oficialmente suportadas pelo Windows.

---

## 1. Requisitos e Execução no Windows

### Pré-requisitos
- Windows 10 ou Windows 11.
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (para executar a partir do código-fonte).

### Como abrir o WMS
No PowerShell, dentro da pasta do projeto:
```powershell
git pull
dotnet run --project src/WMS.Desktop
```

Na primeira execução, o WMS cria automaticamente a sua base de dados local em:
`%LOCALAPPDATA%\WMS\wms.db`

---

## 2. Gerir Perfis RDP

Na secção **Perfis RDP**:

1. **Criar um novo perfil**
   - Clique em **+ Novo Perfil**.
   - Preencha **Nome do Perfil** (ex.: `PC Escritório`), **Endereço (Host ou IP)** (ex.: `192.168.1.50` ou `servidor.empresa.local`) e a **Porta RDP** (por defeito `3389`).
   - Opcionalmente, indique o **Utilizador** e o **Domínio**.
   - Clique em **Guardar**.
2. **Ligar ao computador remoto**
   - Selecione o perfil na lista à esquerda e clique em **▶ Ligar Agora**.
   - O WMS gera um ficheiro temporário seguro e abre o cliente oficial do Windows (`mstsc.exe`).
3. **Pesquisar rapidamente**
   - Escreva qualquer parte do nome, IP ou utilizador na caixa de pesquisa — a lista filtra automaticamente.
4. **Importar e Exportar `.rdp`**
   - **Importar .rdp:** importa ligações `.rdp` que já tenha guardadas no seu PC (ignorando qualquer palavra-passe embutida por segurança).
   - **Exportar .rdp:** guarda um ficheiro `.rdp` padrão pronto a usar no Windows.

---

## 3. Credenciais Seguras (Cofre Windows)

O WMS **nunca** guarda palavras-passe em texto simples na base de dados nem nos ficheiros `.rdp`.

- Para guardar uma palavra-passe de forma segura:
  1. Preencha o **Endereço (Host)** e o **Utilizador** do perfil.
  2. Introduza a palavra-passe na secção **2. Credenciais Seguras (Cofre Windows)**.
  3. Clique em **Guardar no Cofre Windows**.
- A credencial fica protegida nativamente pelo **Windows Credential Manager** (`TERMSRV/<host>`) e é reconhecida automaticamente pelo `mstsc.exe`.
- Pode removê-la a qualquer momento clicando em **Remover do Cofre**.

---

## 4. Diagnóstico do Sistema

Na secção **Diagnóstico**, o WMS faz uma verificação **apenas de leitura** do seu Windows:

- Verifica se o cliente oficial (`mstsc.exe`) está disponível.
- Identifica a edição do Windows (**Home**, **Pro**, **Enterprise**, **Education** ou **Server**).
- Verifica se o serviço de Ambiente de Trabalho Remoto (`TermService`) e a proteção **NLA** estão ativos.

> **Nota sobre Windows Home:** O Windows Home permite ligar-se a outros computadores (**cliente RDP**), mas não suporta oficialmente receber ligações RDP (**servidor RDP**). O WMS informa esta limitação de forma clara e nunca tenta contorná-la.

---

## 5. Temas e Definições

- **Troca rápida de tema:** use o seletor **TEMA** no fundo da barra lateral esquerda para alternar instantaneamente entre **Claro**, **Escuro**, **Meia-Noite** e **Oceano**.
- **Guardar preferências:** na secção **Definições**, clique em **Guardar Definições** para memorizar o tema escolhido, a pasta padrão de exportação `.rdp` e as opções de arranque.

---

## 6. Licença e Privacidade

Na secção **Licença**:
- Cada instalação gera um **ID da Instalação** aleatório e anónimo (UUID).
- Introduza a sua chave de ativação e clique em **Ativar Licença**.
- A licença é validada online a cada **24 horas**, com **72 horas de tolerância offline** caso fique sem Internet.
- **Privacidade:** o servidor de licenciamento nunca recebe palavras-passe, endereços IP dos seus computadores remotos nem histórico de ligações.

---

## 7. Instalação Automatizada e Ambiente Virtual de Testes

### Assistente de Instalação (`Instalar-WMS.ps1`)
O pacote de download do WMS inclui o script **`Instalar-WMS.ps1`** (também disponível em `scripts/Instalar-WMS.ps1`), que automatiza:
1. A instalação de `WMS.Desktop.exe` em `%LOCALAPPDATA%\WMS\App` e a criação de um atalho **WMS** no Ambiente de Trabalho.
2. A verificação passiva da edição do Windows e do cliente oficial `mstsc.exe`.
3. A instalação opcional e automática do **Oracle VirtualBox** (via `winget`) caso queira criar um computador virtual local para testar ligações RDP reais.

Para executar o assistente, clique com o botão direito em `Instalar-WMS.ps1` → **Executar com o PowerShell** (ou corra `.\Instalar-WMS.ps1` no PowerShell).

### Como testar com um Computador Virtual (VM) real
1. **VirtualBox + Ubuntu com `xrdp` (Recomendado — funciona em Windows Home e Pro):**
   - Instale o VirtualBox (automaticamente pelo `Instalar-WMS.ps1` ou em https://www.virtualbox.org/).
   - Crie uma VM com Ubuntu/Linux Mint (2 GB RAM, 20 GB disco) com rede em modo **Placa em modo Bridge (Bridged Adapter)**.
   - Dentro do Ubuntu, abra o Terminal e instale o servidor RDP:
     ```bash
     sudo apt update && sudo apt install -y xrdp
     sudo systemctl enable --now xrdp
     hostname -I
     ```
   - Use o IP devolvido por `hostname -I` no WMS e clique em **▶ Ligar Agora**.
2. **Hyper-V (Windows Pro / Enterprise):**
   - Ative o **Hyper-V** em *Ativar ou desativar funcionalidades do Windows* e crie uma VM Windows 10/11 com Ambiente de Trabalho Remoto ativo.
3. **Outro PC na mesma rede Wi-Fi:**
   - Ative o *Ambiente de Trabalho Remoto* nas Definições do segundo PC (Windows Pro) e ligue-se ao IP local dele através do WMS.

---

## 8. Resolução de Problemas Comuns

- **`No .NET SDKs were found` ao correr `dotnet run`:** instale o .NET 10 SDK (`winget install Microsoft.DotNet.SDK.10`) e reinicie o PowerShell.
- **Erro ao ligar ao computador remoto:** confirme que o computador de destino existe, tem o Ambiente de Trabalho Remoto (ou `xrdp`) ativo, está acessível na rede e que a porta (padrão `3389`) não está bloqueada na firewall.
