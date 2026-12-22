# WMS

Aplicação desktop para Windows concebida para simplificar e centralizar a configuração, gestão e utilização das funcionalidades de **Remote Desktop Protocol (RDP)** oficialmente suportadas pelo Windows.

> 📖 **Guia de Utilização:** consulte [docs/GUIA_DE_UTILIZACAO.md](docs/GUIA_DE_UTILIZACAO.md) para instruções passo a passo de instalação, configuração de perfis, credenciais seguras e temas.

## Arquitetura da Solução

| Projeto | Responsabilidade |
| :--- | :--- |
| `src/WMS.Core` | Modelos de domínio, validações, regras de negócio e contratos (interfaces). |
| `src/WMS.Infrastructure` | Persistência local (SQLite + EF Core), integração com Windows (Credential Manager, DPAPI, `mstsc.exe`) e cliente de licenciamento. |
| `src/WMS.Desktop` | Interface gráfica Windows em **WPF** organizada com **MVVM**. |
| `src/WMS.Licensing.Contracts` | DTOs partilhados entre a aplicação desktop e a API de licenciamento. |
| `src/WMS.Licensing.Api` | API REST em **ASP.NET Core** + **PostgreSQL** para ativação e validação de licenças. |
| `tests/WMS.Core.Tests` | Testes unitários do domínio. |
| `tests/WMS.Infrastructure.Tests` | Testes de integração da camada de infraestrutura. |
| `tests/WMS.Licensing.Api.Tests` | Testes de integração da API de licenciamento. |

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Windows 10/11 (para executar a interface gráfica `WMS.Desktop` e as integrações nativas do Windows)

## Compilar e Testar

```bash
dotnet restore WMS.slnx
dotnet build WMS.slnx
dotnet test WMS.slnx
```

## Princípios de Segurança e Conformidade

- Utiliza exclusivamente funcionalidades oficialmente suportadas pelo Windows.
- Não inclui bypass de limitações de edição/licenciamento do Windows nem modificações de ficheiros de sistema.
- Credenciais RDP protegidas via **Windows Credential Manager**; dados sensíveis locais protegidos via **DPAPI**.
- O servidor de licenciamento nunca recebe credenciais RDP, endereços remotos nem histórico de ligações.