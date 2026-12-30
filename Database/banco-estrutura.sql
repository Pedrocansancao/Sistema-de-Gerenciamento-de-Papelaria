CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
) CHARACTER SET=utf8mb4;

START TRANSACTION;

ALTER DATABASE CHARACTER SET utf8mb4;

CREATE TABLE `Clientes` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Codigo` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `Nome` longtext CHARACTER SET utf8mb4 NOT NULL,
    `IsEmpresa` tinyint(1) NOT NULL,
    `Credito` decimal(65,30) NOT NULL,
    `Telefone` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Celular` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Endereco` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Email` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Observacoes` longtext CHARACTER SET utf8mb4 NOT NULL,
    `InfoExtra1` longtext CHARACTER SET utf8mb4 NOT NULL,
    `InfoExtra2` longtext CHARACTER SET utf8mb4 NOT NULL,
    `DataNascimento` datetime(6) NULL,
    `Genero` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Rg` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Cpf` longtext CHARACTER SET utf8mb4 NOT NULL,
    `ProdutorRural` tinyint(1) NOT NULL,
    `Pai` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Mae` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Ie` longtext CHARACTER SET utf8mb4 NOT NULL,
    `IsentoIe` tinyint(1) NOT NULL,
    `Cnpj` longtext CHARACTER SET utf8mb4 NOT NULL,
    `NaoContribuinteIcms` tinyint(1) NOT NULL,
    CONSTRAINT `PK_Clientes` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `Fornecedores` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nome` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Telefone` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Cnpj` longtext CHARACTER SET utf8mb4 NOT NULL,
    `NaoContribuinteIcms` tinyint(1) NOT NULL,
    `Ie` longtext CHARACTER SET utf8mb4 NOT NULL,
    `IsentoIe` tinyint(1) NOT NULL,
    `RegimeEspecialIcms` tinyint(1) NOT NULL,
    `Endereco` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Email` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Observacoes` longtext CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_Fornecedores` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `Produtos` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Codigo` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `CodigoExtra` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Ean` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Nome` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Categoria` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Data` datetime(6) NULL,
    `Preco` decimal(65,30) NOT NULL,
    `PrecoCusto` decimal(65,30) NOT NULL,
    `Disponivel` int NOT NULL,
    `LimiteEstoque` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Unidade` longtext CHARACTER SET utf8mb4 NOT NULL,
    `PermiteFracionamento` tinyint(1) NOT NULL,
    `Observacoes` longtext CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_Produtos` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `Usuarios` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nome` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Login` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `SenhaHash` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Email` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Perfil` int NOT NULL,
    `NomeEmpresa` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Cnpj` longtext CHARACTER SET utf8mb4 NOT NULL,
    `InscricaoEstadual` longtext CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_Usuarios` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `ContasPagar` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Vencimento` datetime(6) NOT NULL,
    `Valor` decimal(65,30) NOT NULL,
    `ReferenteA` longtext CHARACTER SET utf8mb4 NOT NULL,
    `FornecedorId` int NULL,
    `Tipo` longtext CHARACTER SET utf8mb4 NOT NULL,
    `PagoEm` datetime(6) NULL,
    `NumDocumento` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Observacoes` longtext CHARACTER SET utf8mb4 NOT NULL,
    `ValorPago` decimal(65,30) NULL,
    CONSTRAINT `PK_ContasPagar` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ContasPagar_Fornecedores_FornecedorId` FOREIGN KEY (`FornecedorId`) REFERENCES `Fornecedores` (`Id`) ON DELETE SET NULL
) CHARACTER SET=utf8mb4;

CREATE TABLE `ProdutosFornecedores` (
    `ProdutoId` int NOT NULL,
    `FornecedorId` int NOT NULL,
    `CodigoRef` longtext CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_ProdutosFornecedores` PRIMARY KEY (`ProdutoId`, `FornecedorId`),
    CONSTRAINT `FK_ProdutosFornecedores_Fornecedores_FornecedorId` FOREIGN KEY (`FornecedorId`) REFERENCES `Fornecedores` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ProdutosFornecedores_Produtos_ProdutoId` FOREIGN KEY (`ProdutoId`) REFERENCES `Produtos` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `Caixas` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Numero` int NOT NULL,
    `IdExtra` longtext CHARACTER SET utf8mb4 NOT NULL,
    `UsuarioAberturaId` int NOT NULL,
    `Abertura` datetime(6) NOT NULL,
    `Fechamento` datetime(6) NULL,
    `UsuarioFechamentoId` int NULL,
    `SaldoInicial` decimal(65,30) NOT NULL,
    `Total` decimal(65,30) NOT NULL,
    `ValorAdicionado` decimal(65,30) NOT NULL,
    `ValorRetirado` decimal(65,30) NOT NULL,
    `DescontosConcedidos` decimal(65,30) NOT NULL,
    `SaldoFinal` decimal(65,30) NULL,
    `SaldoFinalInformado` decimal(65,30) NULL,
    `QuebraCaixa` decimal(65,30) NULL,
    `Reprocessado` tinyint(1) NOT NULL,
    CONSTRAINT `PK_Caixas` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Caixas_Usuarios_UsuarioAberturaId` FOREIGN KEY (`UsuarioAberturaId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Caixas_Usuarios_UsuarioFechamentoId` FOREIGN KEY (`UsuarioFechamentoId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `Vendas` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Numero` int NOT NULL,
    `DataHora` datetime(6) NOT NULL,
    `ClienteId` int NULL,
    `UsuarioId` int NOT NULL,
    `CaixaId` int NULL,
    `ValorProdutos` decimal(65,30) NOT NULL,
    `Desconto` decimal(65,30) NOT NULL,
    `TaxaEntrega` decimal(65,30) NOT NULL,
    `TotalFinal` decimal(65,30) NOT NULL,
    `ValorPago` decimal(65,30) NOT NULL,
    `MeioPagamento` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Status` longtext CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_Vendas` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Vendas_Caixas_CaixaId` FOREIGN KEY (`CaixaId`) REFERENCES `Caixas` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_Vendas_Clientes_ClienteId` FOREIGN KEY (`ClienteId`) REFERENCES `Clientes` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_Vendas_Usuarios_UsuarioId` FOREIGN KEY (`UsuarioId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `CaixaTransacoes` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `CaixaId` int NOT NULL,
    `NumeroTransacao` int NOT NULL,
    `DataHora` datetime(6) NOT NULL,
    `Tipo` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Descricao` longtext CHARACTER SET utf8mb4 NOT NULL,
    `ClienteId` int NULL,
    `VendaId` int NULL,
    `ValorProdutos` decimal(65,30) NOT NULL,
    `Desconto` decimal(65,30) NOT NULL,
    `TaxaEntrega` decimal(65,30) NOT NULL,
    `TotalFinal` decimal(65,30) NOT NULL,
    `ValorPago` decimal(65,30) NOT NULL,
    `MeioPagamento` longtext CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_CaixaTransacoes` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_CaixaTransacoes_Caixas_CaixaId` FOREIGN KEY (`CaixaId`) REFERENCES `Caixas` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_CaixaTransacoes_Clientes_ClienteId` FOREIGN KEY (`ClienteId`) REFERENCES `Clientes` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_CaixaTransacoes_Vendas_VendaId` FOREIGN KEY (`VendaId`) REFERENCES `Vendas` (`Id`) ON DELETE SET NULL
) CHARACTER SET=utf8mb4;

CREATE TABLE `ItensVenda` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `VendaId` int NOT NULL,
    `ProdutoId` int NOT NULL,
    `Quantidade` int NOT NULL,
    `ValorUnitario` decimal(65,30) NOT NULL,
    `Desconto` decimal(65,30) NOT NULL,
    CONSTRAINT `PK_ItensVenda` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ItensVenda_Produtos_ProdutoId` FOREIGN KEY (`ProdutoId`) REFERENCES `Produtos` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_ItensVenda_Vendas_VendaId` FOREIGN KEY (`VendaId`) REFERENCES `Vendas` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE INDEX `IX_Caixas_UsuarioAberturaId` ON `Caixas` (`UsuarioAberturaId`);

CREATE INDEX `IX_Caixas_UsuarioFechamentoId` ON `Caixas` (`UsuarioFechamentoId`);

CREATE INDEX `IX_CaixaTransacoes_CaixaId` ON `CaixaTransacoes` (`CaixaId`);

CREATE INDEX `IX_CaixaTransacoes_ClienteId` ON `CaixaTransacoes` (`ClienteId`);

CREATE INDEX `IX_CaixaTransacoes_VendaId` ON `CaixaTransacoes` (`VendaId`);

CREATE UNIQUE INDEX `IX_Clientes_Codigo` ON `Clientes` (`Codigo`);

CREATE INDEX `IX_ContasPagar_FornecedorId` ON `ContasPagar` (`FornecedorId`);

CREATE INDEX `IX_ItensVenda_ProdutoId` ON `ItensVenda` (`ProdutoId`);

CREATE INDEX `IX_ItensVenda_VendaId` ON `ItensVenda` (`VendaId`);

CREATE UNIQUE INDEX `IX_Produtos_Codigo` ON `Produtos` (`Codigo`);

CREATE INDEX `IX_ProdutosFornecedores_FornecedorId` ON `ProdutosFornecedores` (`FornecedorId`);

CREATE UNIQUE INDEX `IX_Usuarios_Login` ON `Usuarios` (`Login`);

CREATE INDEX `IX_Vendas_CaixaId` ON `Vendas` (`CaixaId`);

CREATE INDEX `IX_Vendas_ClienteId` ON `Vendas` (`ClienteId`);

CREATE INDEX `IX_Vendas_UsuarioId` ON `Vendas` (`UsuarioId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260811212333_CriacaoInicial', '8.0.10');

COMMIT;

START TRANSACTION;

CREATE TABLE `Boletos` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Numero` int NOT NULL,
    `ClienteId` int NOT NULL,
    `Valor` decimal(65,30) NOT NULL,
    `DataVenda` datetime(6) NOT NULL,
    `PagoEm` datetime(6) NULL,
    `VendaId` int NULL,
    CONSTRAINT `PK_Boletos` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Boletos_Clientes_ClienteId` FOREIGN KEY (`ClienteId`) REFERENCES `Clientes` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Boletos_Vendas_VendaId` FOREIGN KEY (`VendaId`) REFERENCES `Vendas` (`Id`) ON DELETE SET NULL
) CHARACTER SET=utf8mb4;

CREATE INDEX `IX_Boletos_ClienteId` ON `Boletos` (`ClienteId`);

CREATE INDEX `IX_Boletos_VendaId` ON `Boletos` (`VendaId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260818202933_AdicionarBoletos', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Usuarios` MODIFY COLUMN `NomeEmpresa` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Usuarios` MODIFY COLUMN `InscricaoEstadual` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Usuarios` MODIFY COLUMN `Email` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Usuarios` MODIFY COLUMN `Cnpj` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `ProdutosFornecedores` MODIFY COLUMN `CodigoRef` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `CaixaTransacoes` MODIFY COLUMN `Descricao` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Caixas` MODIFY COLUMN `IdExtra` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260819210035_PermitirCamposOpcionais', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Vendas` MODIFY COLUMN `Status` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Vendas` MODIFY COLUMN `MeioPagamento` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Usuarios` MODIFY COLUMN `SenhaHash` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Usuarios` MODIFY COLUMN `Nome` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Usuarios` MODIFY COLUMN `Login` varchar(255) CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `Unidade` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `Observacoes` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `Nome` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `LimiteEstoque` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `Ean` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `CodigoExtra` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `Codigo` varchar(255) CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` MODIFY COLUMN `Categoria` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Fornecedores` MODIFY COLUMN `Telefone` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Fornecedores` MODIFY COLUMN `Observacoes` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Fornecedores` MODIFY COLUMN `Nome` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Fornecedores` MODIFY COLUMN `Ie` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Fornecedores` MODIFY COLUMN `Endereco` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Fornecedores` MODIFY COLUMN `Email` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Fornecedores` MODIFY COLUMN `Cnpj` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `ContasPagar` MODIFY COLUMN `Tipo` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `ContasPagar` MODIFY COLUMN `ReferenteA` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `ContasPagar` MODIFY COLUMN `Observacoes` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `ContasPagar` MODIFY COLUMN `NumDocumento` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Telefone` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Rg` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Pai` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Observacoes` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Nome` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Mae` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `InfoExtra2` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `InfoExtra1` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Ie` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Genero` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Endereco` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Email` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Cpf` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Codigo` varchar(255) CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Cnpj` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Clientes` MODIFY COLUMN `Celular` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `CaixaTransacoes` MODIFY COLUMN `Tipo` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `CaixaTransacoes` MODIFY COLUMN `MeioPagamento` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260819212143_TornarTextosOpcionais', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Vendas` MODIFY COLUMN `UsuarioId` int NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260823234108_PermitirUsuarioOpcionalNaVenda', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Produtos` ADD `Excluido` tinyint(1) NOT NULL DEFAULT FALSE;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260911210401_AdicionarProdutoExcluido', '8.0.10');

COMMIT;

START TRANSACTION;

CREATE TABLE `ControlesValidade` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ProdutoNome` longtext CHARACTER SET utf8mb4 NULL,
    `Codigo` longtext CHARACTER SET utf8mb4 NULL,
    `Validade` datetime(6) NOT NULL,
    `Fornecedor` longtext CHARACTER SET utf8mb4 NULL,
    `Baixado` tinyint(1) NOT NULL,
    CONSTRAINT `PK_ControlesValidade` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260921204908_AdicionarControleValidade', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Caixas` MODIFY COLUMN `UsuarioAberturaId` int NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20260926004438_TornarUsuarioAberturaCaixaOpcional', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `ContasPagar` ADD `FornecedorNome` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261023205420_AdicionarFornecedorNomeContaPagar', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Usuarios` ADD `DeveTrocarSenha` tinyint(1) NOT NULL DEFAULT FALSE;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261125214744_AddDeveTrocarSenha', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Usuarios` ADD `SenhaTemporariaExpiraEm` datetime(6) NULL;

ALTER TABLE `Usuarios` ADD `SenhaTemporariaHash` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261130213846_AddSenhaTemporaria', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Produtos` ADD `Cest` longtext CHARACTER SET utf8mb4 NULL;

ALTER TABLE `Produtos` ADD `Ncm` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261229004525_AdicionaNcmCest', '8.0.10');

COMMIT;

START TRANSACTION;

ALTER TABLE `Produtos` ADD `Tributacao` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261230020030_AdicionaTributacao', '8.0.10');

COMMIT;
