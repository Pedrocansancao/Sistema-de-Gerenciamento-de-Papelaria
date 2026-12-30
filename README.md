# Sistema de Gerenciamento de Papelaria

![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge)

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge)

![WPF](https://img.shields.io/badge/WPF-0078D4?style=for-the-badge)

![MySQL](https://img.shields.io/badge/MySQL-4479A1?style=for-the-badge)

![Entity Framework](https://img.shields.io/badge/Entity%20Framework%20Core-8.0-512BD4?style=for-the-badge)

## Sobre o projeto

Sistema desktop de gerenciamento comercial desenvolvido para atender às necessidades reais de uma papelaria, centralizando operações de vendas, estoque, cadastros, controle financeiro e administração do estabelecimento.

O projeto foi desenvolvido utilizando C# e .NET 8, com interface gráfica em WPF e integração com banco de dados MySQL por meio do Entity Framework Core.

Seu principal objetivo é automatizar processos comerciais, reduzir atividades manuais e facilitar o gerenciamento das operações diárias da empresa.

## Funcionalidades

### Gestão de vendas
- Registro e acompanhamento de vendas.
- Controle de descontos e taxas de entrega.
- Múltiplas formas de pagamento.
- Trocas e devoluções de produtos.
- Impressão e reimpressão de comprovantes sem valor fiscal.
- Histórico de transações.

### Gestão de produtos e estoque
- Cadastro, edição e exclusão de produtos.
- Controle de estoque.
- Importação de produtos por planilhas Excel.
- Controle de validade de produtos.
- Cadastro de códigos de barras, NCM e CEST.
- Relacionamento entre produtos e fornecedores.

### Gestão de clientes e fornecedores
- Cadastro e gerenciamento de clientes.
- Cadastro e gerenciamento de fornecedores.
- Consulta de informações cadastrais.
- Relacionamento com operações comerciais.

### Gestão financeira
- Abertura e fechamento de caixa.
- Controle de movimentações financeiras.
- Retirada de valores do caixa.
- Gerenciamento de contas a pagar.
- Controle de boletos.
- Relatórios financeiros e comerciais.

### Autenticação e segurança
- Autenticação de usuários.
- Controle de acesso por perfil.
- Armazenamento de senhas utilizando PBKDF2 com SHA-256.
- Utilização de salt aleatório e 600.000 iterações.
- Recuperação de senha por e-mail.
- Senhas temporárias com prazo de validade.
- Troca obrigatória de senha inicial.

### Backup
- Backup manual do banco de dados.
- Backup automático ao fechar o sistema.
- Compactação dos arquivos de backup.
- Configuração de diretórios de armazenamento.
- Suporte a pastas sincronizadas com serviços de armazenamento em nuvem.

### Dashboard e relatórios
- Painel de gerenciamento.
- Relatórios resumidos de vendas.
- Relatórios por produto.
- Relatórios por meio de pagamento.
- Filtros por período.
- Relatórios de movimentações de caixa.

## Tecnologias utilizadas
| Tecnologia | Finalidade |
|---|---|
| C# | Linguagem de programação |
| .NET 8 | Plataforma de desenvolvimento |
| WPF | Interface gráfica desktop |
| XAML | Estruturação da interface |
| MySQL | Banco de dados relacional |
| Entity Framework Core 8 | Mapeamento objeto-relacional |
| Pomelo MySQL | Integração entre EF Core e MySQL |
| LINQ | Consultas e manipulação de dados |
| ExcelDataReader | Importação de planilhas |
| SMTP | Envio de e-mails |
| PBKDF2 | Derivação de hashes de senhas |
| Git | Controle de versão |

## Banco de dados

O sistema utiliza um banco de dados relacional MySQL, composto por 12 tabelas de negócio e uma tabela de controle de migrations do Entity Framework Core.

A modelagem contempla:
- Chaves primárias e estrangeiras.
- Relacionamentos entre entidades.
- Chaves compostas.
- Índices únicos.
- Integridade referencial.
- Migrations para evolução da estrutura.
- Regras de exclusão e preservação de históricos.

### Principais entidades
- Produtos
- Clientes
- Fornecedores
- ProdutosFornecedores
- Usuarios
- Vendas
- ItensVenda
- Caixas
- CaixaTransacoes
- ContasPagar
- Boletos
- ControlesValidade

O arquivo [`Database/banco-estrutura.sql`](Database/banco-estrutura.sql) disponibiliza a estrutura do banco sem registros comerciais reais.

## Organização do projeto

O código está organizado por responsabilidade e as telas por módulo funcional, mantendo os arquivos XAML junto aos respectivos code-behind.

```text
Papelaria/
├── Data/                 # Contexto e configuração do EF Core
├── Database/             # Script SQL de estrutura
├── Helpers/              # Funções auxiliares de segurança
├── Models/               # Modelos de dados
│   └── Entities/         # Entidades persistidas
├── Repositories/         # Operações de acesso a dados
├── Services/             # Serviços e operações da aplicação
├── Migrations/           # Evolução do esquema do banco
├── Resources/            # Estilos XAML compartilhados
├── Views/                # Interface gráfica por módulo
│   ├── Clientes/
│   ├── Configuracoes/
│   ├── Dashboard/
│   ├── Dialogs/
│   ├── Financeiro/
│   ├── Fornecedores/
│   ├── Produtos/
│   ├── Relatorios/
│   ├── Usuarios/
│   └── Vendas/
├── imagens/              # Recursos gráficos
├── App.xaml
├── MainWindow.xaml
├── Papelaria.csproj
├── Papelaria.sln
└── README.md
```

## Conhecimentos aplicados

Durante o desenvolvimento deste projeto, foram aplicados conhecimentos em:
- Programação orientada a objetos.
- Desenvolvimento de aplicações desktop.
- Implementação de regras de negócio.
- Modelagem de bancos de dados relacionais.
- Operações CRUD.
- Persistência e manipulação de dados.
- Mapeamento objeto-relacional (ORM).
- Autenticação e autorização de usuários.
- Tratamento de exceções.
- Programação assíncrona.
- Integração com serviços de e-mail.
- Automação de backups.
- Controle de versão.

## Como executar o projeto

### Pré-requisitos

- Windows e .NET 8 SDK.
- MySQL Server 8 em ambiente de teste.
- Visual Studio com suporte a desenvolvimento desktop .NET (opcional para execução via terminal).
- MySQL Workbench ou ferramenta equivalente para importar o SQL.
- Utilitário `mysqldump` para utilizar os recursos de backup.

### 1. Clonar o repositório

```bash
git clone https://github.com/Pedrocansancao/Sistema-de-Gerenciamento-de-Papelaria.git
cd Sistema-de-Gerenciamento-de-Papelaria
```

### 2. Preparar o banco de dados

Importe [`Database/banco-estrutura.sql`](Database/banco-estrutura.sql) em uma instância MySQL de teste. Utilize um usuário dedicado, com permissões adequadas ao banco de demonstração. Não utilize o banco de produção.

### 3. Configurar a conexão e a autenticação

Consulte [`Data/PapelariaContext.cs`](Data/PapelariaContext.cs) para identificar a configuração de conexão e [`Services/UsuarioService.cs`](Services/UsuarioService.cs) para verificar a inicialização do administrador.

Exemplo de formato de conexão, com valores fictícios:

```text
Server=127.0.0.1;Port=3306;Database=papelaria;User=SEU_USUARIO;Password=SUA_SENHA;
```

Mantenha credenciais reais fora do código versionado. Se a configuração utilizar variáveis de ambiente, defina-as localmente antes de executar a aplicação. Altere a senha inicial do administrador no primeiro acesso.

### 4. Configurar o serviço de e-mail (recuperação de senha)

Consulte [`Services/EmailService.cs`](Services/EmailService.cs) para configurar o remetente SMTP e a senha de aplicativo em ambiente local. Não publique credenciais de e-mail.

### 5. Restaurar, compilar e executar

```bash
dotnet restore Papelaria.csproj
dotnet build Papelaria.csproj
dotnet run --project Papelaria.csproj
```

## Privacidade e proteção de dados

Este repositório disponibiliza uma versão preparada para apresentação profissional.

A versão de portfólio destina-se à demonstração em ambiente isolado, sem credenciais de produção ou dados comerciais identificáveis.

O arquivo SQL disponibilizado contém a estrutura do banco, sem registros reais de clientes, fornecedores, vendas ou movimentações financeiras.

## Status do projeto

Desenvolvimento concluído em dezembro de 2026.

Projeto desenvolvido para atender às necessidades de um estabelecimento comercial real e disponibilizado como parte do portfólio profissional.

## Autor

**Pedro Cansanção**

GitHub: [Pedrocansancao](https://github.com/Pedrocansancao)
