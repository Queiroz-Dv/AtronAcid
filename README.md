# AtronAcid - Demonstração de Transações ACID com EF Core

![.NET](https://img.shields.io/badge/.NET%208-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)
![EF Core](https://img.shields.io/badge/Entity%20Framework%20Core-512BD4?style=for-the-badge&logo=.net&logoColor=white)
![SQL Server](https://img.shields.io/badge/Microsoft%20SQL%20Server-CC2927?style=for-the-badge&logo=microsoft-sql-server&logoColor=white)
![xUnit](https://img.shields.io/badge/xUnit.net-100000?style=for-the-badge&logo=xunit&logoColor=white)

Este projeto é uma implementação prática e educacional demonstrando as propriedades **ACID** (Atomicidade, Consistência, Isolamento e Durabilidade) em transações de banco de dados, utilizando **C#**, **Entity Framework Core** e **SQL Server**.

O objetivo é provar, através de testes de integração automatizados (Xunit), como o banco de dados e o ORM se comportam em cenários de falha, concorrência e persistência.

## 🚀 Tecnologias Utilizadas

* **.NET 8** (ou versão compatível com seu projeto)
* **Entity Framework Core** (ORM)
* **SQL Server** (Banco de dados relacional para testes reais)
* **Xunit** (Framework de testes unitários/integração)

## 📚 Conceitos Abordados (ACID)

O projeto contém testes específicos para cada pilar do acrônimo ACID:

### ⚛️ A - Atomicidade (Atomicity)
Garante que uma transação é tratada como uma unidade única e indivisível.
* **Cenário de Teste:** Uma transferência bancária onde o débito ocorre, mas o crédito falha devido a um erro simulado.
* **Resultado Esperado:** O sistema executa um `Rollback`, revertendo o débito inicial e deixando o saldo inalterado, provando que "ou vai tudo, ou não vai nada".

### ⚖️ C - Consistência (Consistency)
Garante que a transação leve o banco de dados de um estado válido para outro estado válido, respeitando as regras de negócio.
* **Cenário de Teste:** Tentativa de debitar um valor maior que o saldo disponível.
* **Resultado Esperado:** A regra de negócio na entidade `ContaBancaria` impede a operação antes mesmo da persistência, ou o banco rejeita dados que violem *constraints*, mantendo a integridade dos dados.

### 🔒 I - Isolamento (Isolation)
Garante que transações concorrentes não interfiram umas nas outras antes de serem finalizadas.
* **Cenário de Teste:** Duas threads paralelas (`Task.Run`) tentando sacar dinheiro da mesma conta simultaneamente.
* **Resultado Esperado:** O bloqueio de banco de dados (Locking) ou o nível de isolamento impede que ambos leiam o mesmo saldo antigo ao mesmo tempo, evitando o problema de *Lost Update* (atualização perdida).

### 💾 D - Durabilidade (Durability)
Garante que, uma vez que uma transação foi confirmada (`Commit`), os dados estão salvos permanentemente, mesmo em caso de falha ou reinicialização.
* **Cenário de Teste:** Gravação de um saldo milionário e descarte imediato do contexto da aplicação.
* **Resultado Esperado:** Ao criar uma nova instância do contexto (simulando uma nova conexão ou reinício), os dados persistem e são recuperados corretamente do SQL Server.

## 🛠️ Como Executar o Projeto

### Pré-requisitos
1.  **SQL Server** instalado (pode ser a versão **LocalDB** que vem com o Visual Studio ou uma instância Docker/Servidor).
2.  **.NET SDK** instalado.

### Passos
1.  Clone este repositório:
    ```bash
    git clone [https://github.com/Queiroz-Dv/AtronAcid.git](https://github.com/Queiroz-Dv/AtronAcid.git)
    ```
2.  Navegue até a pasta do projeto e restaure as dependências:
    ```bash
    cd AtronAcid
    dotnet restore
    ```
3.  Configure a string de conexão (se necessário).
    * *Nota: O código atual está configurado para usar `(localdb)\\mssqllocaldb`. Se você usa uma instância diferente do SQL Server, altere a string de conexão no arquivo `AcidExemplos.cs`.*

4.  Execute os testes:
    ```bash
    dotnet test
    ```

## 📂 Estrutura do Código

* **`ContaBancaria.cs`**: Entidade de domínio que contém a lógica de negócios (ex: validação de saldo insuficiente).
* **`BancoSqlDbContext.cs`**: Contexto do Entity Framework configurado para mapear as tabelas.
* **`AcidExemplos.cs`**: Contém a suíte de testes. Cada teste (`[Fact]`) instancia um banco de dados limpo, executa o cenário ACID e faz as asserções.

---

**Desenvolvido por Queiroz**
*Projeto para fins de estudo de arquitetura de software e comportamento transacional.*