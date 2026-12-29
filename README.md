

\# Sistema de Gerenciamento de Papelaria



!\[C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge)

!\[.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge)

!\[WPF](https://img.shields.io/badge/WPF-0078D4?style=for-the-badge)

!\[MySQL](https://img.shields.io/badge/MySQL-4479A1?style=for-the-badge)

!\[Entity Framework](https://img.shields.io/badge/Entity\_Framework\_Core-8.0-512BD4?style=for-the-badge)



\## Sobre o projeto



Sistema desktop de gerenciamento comercial desenvolvido para atender às necessidades reais de uma papelaria, centralizando operações de vendas, estoque, cadastros, controle financeiro e administração do estabelecimento.



O projeto foi desenvolvido utilizando C# e .NET 8, com interface gráfica em WPF e integração com banco de dados MySQL por meio do Entity Framework Core.



Seu principal objetivo é automatizar processos comerciais, reduzir atividades manuais e facilitar o gerenciamento das operações diárias da empresa.



\## Funcionalidades



\### Gestão de vendas



\- Registro e acompanhamento de vendas.

\- Controle de descontos e taxas de entrega.

\- Múltiplas formas de pagamento.

\- Trocas e devoluções de produtos.

\- Impressão e reimpressão de comprovantes sem valor fiscal.

\- Histórico de transações.



\### Gestão de produtos e estoque



\- Cadastro, edição e exclusão de produtos.

\- Controle de estoque.

\- Importação de produtos por planilhas Excel.

\- Controle de validade de produtos.

\- Cadastro de códigos de barras, NCM e CEST.

\- Relacionamento entre produtos e fornecedores.



\### Gestão de clientes e fornecedores



\- Cadastro e gerenciamento de clientes.

\- Cadastro e gerenciamento de fornecedores.

\- Consulta de informações cadastrais.

\- Relacionamento com operações comerciais.



\### Gestão financeira



\- Abertura e fechamento de caixa.

\- Controle de movimentações financeiras.

\- Retirada de valores do caixa.

\- Gerenciamento de contas a pagar.

\- Controle de boletos.

\- Relatórios financeiros e comerciais.



\### Autenticação e segurança



\- Autenticação de usuários.

\- Controle de acesso por perfil.

\- Armazenamento de senhas utilizando PBKDF2 com SHA-256.

\- Utilização de salt aleatório e 600.000 iterações.

\- Recuperação de senha por e-mail.

\- Senhas temporárias com prazo de validade.

\- Troca obrigatória de senha inicial.



\### Backup



\- Backup manual do banco de dados.

\- Backup automático ao fechar o sistema.

\- Compactação dos arquivos de backup.

\- Configuração de diretórios de armazenamento.

\- Suporte a pastas sincronizadas com serviços de armazenamento em nuvem.



\### Dashboard e relatórios



\- Painel de gerenciamento.

\- Relatórios resumidos de vendas.

\- Relatórios por produto.

\- Relatórios por meio de pagamento.

\- Filtros por período.

\- Relatórios de movimentações de caixa.



\## Tecnologias utilizadas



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



\## Banco de dados



O sistema utiliza um banco de dados relacional MySQL, composto por 12 tabelas de negócio e uma tabela de controle de migrations do Entity Framework Core.



A modelagem contempla:



\- Chaves primárias e estrangeiras.

\- Relacionamentos entre entidades.

\- Chaves compostas.

\- Índices únicos.

\- Integridade referencial.

\- Migrations para evolução da estrutura.

\- Regras de exclusão e preservação de históricos.



\### Principais entidades



\- Produtos

\- Clientes

\- Fornecedores

\- ProdutosFornecedores

\- Usuarios

\- Vendas

\- ItensVenda

\- Caixas

\- CaixaTransacoes

\- ContasPagar

\- Boletos

\- ControlesValidade



O arquivo `banco-estrutura.sql` disponibiliza a estrutura do banco sem registros comerciais reais.



\## Organização do projeto



&#x20;   Papelaria/

&#x20;   ├── Dados/

&#x20;   │   ├── PapelariaContext.cs

&#x20;   │   ├── PapelariaContextFactory.cs

&#x20;   │   ├── UsuarioService.cs

&#x20;   │   ├── EmailService.cs

&#x20;   │   ├── SenhaHelper.cs

&#x20;   │   └── BackupService.cs

&#x20;   ├── Migrations/

&#x20;   ├── imagens/

&#x20;   ├── App.xaml

&#x20;   ├── MainWindow.xaml

&#x20;   ├── Papelaria.csproj

&#x20;   ├── Papelaria.sln

&#x20;   ├── banco-estrutura.sql

&#x20;   ├── .gitignore

&#x20;   └── README.md



\## Conhecimentos aplicados



Durante o desenvolvimento deste projeto, foram aplicados conhecimentos em:



\- Programação orientada a objetos.

\- Desenvolvimento de aplicações desktop.

\- Implementação de regras de negócio.

\- Modelagem de bancos de dados relacionais.

\- Operações CRUD.

\- Persistência e manipulação de dados.

\- Mapeamento objeto-relacional (ORM).

\- Autenticação e autorização de usuários.

\- Tratamento de exceções.

\- Programação assíncrona.

\- Integração com serviços de e-mail.

\- Automação de backups.

\- Controle de versão.



\## Como executar o projeto



\### Pré-requisitos



\- Windows.

\- .NET 8 SDK.

\- Visual Studio com suporte ao desenvolvimento desktop .NET.

\- MySQL Server 8.

\- MySQL Workbench ou outra ferramenta de gerenciamento MySQL.



\### 1. Clonar o repositório



&#x20;   git clone https://github.com/Pedrocansancao/Sistema-de-Gerenciamento-de-Papelaria.git



&#x20;   cd Sistema-de-Gerenciamento-de-Papelaria



\### 2. Configurar o banco de dados



Execute o arquivo `banco-estrutura.sql` em um ambiente MySQL de teste.



\### 3. Configurar a conexão



No arquivo `Dados/PapelariaContext.cs`, configure as credenciais do banco de dados local.



&#x20;   Server=127.0.0.1;

&#x20;   Port=3306;

&#x20;   Database=papelaria;

&#x20;   User=SEU\_USUARIO;

&#x20;   Password=SUA\_SENHA;



\### 4. Configurar o serviço de e-mail



Para utilizar a recuperação de senha, configure o endereço de e-mail e a senha de aplicativo no arquivo `Dados/EmailService.cs`.



Nunca publique credenciais reais no repositório.



\### 5. Restaurar as dependências



&#x20;   dotnet restore



\### 6. Compilar o projeto



&#x20;   dotnet build



\### 7. Executar a aplicação



&#x20;   dotnet run



\### Acesso inicial



Quando o banco de dados não possui usuários cadastrados, o sistema cria automaticamente um administrador inicial.



\- Usuário: admin

\- Senha: admin



A aplicação sinaliza a necessidade de troca de senha no primeiro acesso. Utilize essa configuração apenas em ambiente de demonstração.



\## Privacidade e proteção de dados



Este repositório disponibiliza uma versão preparada para apresentação profissional.



As credenciais originais do banco de dados e do serviço de e-mail foram substituídas por valores de exemplo, assim como os dados comerciais utilizados no cabeçalho dos comprovantes.



O arquivo SQL disponibilizado contém a estrutura do banco, sem registros reais de clientes, fornecedores, vendas ou movimentações financeiras.



\## Status do projeto



Desenvolvimento concluído em dezembro de 2026.



Projeto desenvolvido para atender às necessidades de um estabelecimento comercial real e disponibilizado como parte do portfólio profissional.



\## Autor



\*\*Pedro Cansanção\*\*



GitHub: \[Pedrocansancao](https://github.com/Pedrocansancao)



