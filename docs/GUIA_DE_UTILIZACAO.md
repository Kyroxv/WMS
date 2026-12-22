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

## 7. Resolução de Problemas Comuns

- **`No .NET SDKs were found` ao correr `dotnet run`:** instale o .NET 10 SDK (`winget install Microsoft.DotNet.SDK.10`) e reinicie o PowerShell.
- **Erro ao ligar ao computador remoto:** confirme que o computador de destino tem o Ambiente de Trabalho Remoto ativado, está acessível na rede e que a porta (padrão `3389`) não está bloqueada na firewall.
