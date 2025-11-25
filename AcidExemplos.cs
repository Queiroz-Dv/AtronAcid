using Microsoft.EntityFrameworkCore;

namespace AtronAcid
{
    public class AcidExemplos : IDisposable
    {
        private readonly string _connectionString;
        private readonly DbContextOptions<BancoSqlDbContext> _options;

        public AcidExemplos()
        {
            var dbName = $"Atron_Test_ACID";

            // Use LocalDB ou seu servidor SQL Server de desenvolvimento
            _connectionString = $"Server=(localdb)\\mssqllocaldb;Database={dbName};Trusted_Connection=True;MultipleActiveResultSets=true";

            // Usando EF Core 6.0.32
            _options = new DbContextOptionsBuilder<BancoSqlDbContext>()
                .UseSqlServer(_connectionString)
                .Options;

            using (var context = new BancoSqlDbContext(_options))
            {
                context.Database.EnsureCreated();
            }
        }

        public void Dispose()
        {
            // 3. CLEANUP: Apaga o banco físico após o teste para não deixar lixo
            using (var context = new BancoSqlDbContext(_options))
            {
                context.Database.EnsureDeleted();
            }
        }

        // --- A: ATOMICIDADE ---
        [Fact]
        public void Atomicidade_DeveReverterTudo_SeOcorrerErro()
        {
            // Arrange: Cria o cenário
            using (var context = new BancoSqlDbContext(_options))
            {
                context.Contas.Add(new ContaBancaria { Titular = "Origem", Saldo = 1000 });
                context.Contas.Add(new ContaBancaria { Titular = "Destino", Saldo = 0 });
                context.SaveChanges();
            }

            // Act: Tenta transferir com erro no meio
            using (var context = new BancoSqlDbContext(_options))
            {
                using (var transaction = context.Database.BeginTransaction())
                {
                    try
                    {
                        var origem = context.Contas.First(c => c.Titular == "Origem");
                        origem.Debitar(100);
                        context.SaveChanges(); // Enviou o UPDATE para o SQL Server

                        // Simula falha
                        throw new Exception("Falha na rede!");
                    }
                    catch
                    {
                        transaction.Rollback(); // Desfaz o que foi enviado ao SQL
                    }
                }
            }

            // Assert: Verifica no banco real
            using (var context = new BancoSqlDbContext(_options))
            {
                var origem = context.Contas.First(c => c.Titular == "Origem");
                // O saldo deve estar intacto (1000), provando que o SQL Server reverteu o UPDATE
                Assert.Equal(1000, origem.Saldo);
            }
        }

        // --- C: CONSISTÊNCIA ---
        [Fact]
        public void Consistencia_BancoNaoAceitaDadosInvalidos()
        {
            // Arrange
            using (var context = new BancoSqlDbContext(_options))
            {
                context.Contas.Add(new ContaBancaria { Titular = "João", Saldo = 50 });
                context.SaveChanges();
            }

            // Act & Assert
            using (var context = new BancoSqlDbContext(_options))
            {
                var conta = context.Contas.First();

                // A regra de negócio impede o estado inválido
                Assert.Throws<InvalidOperationException>(() => conta.Debitar(100));
            }

            using (var context = new BancoSqlDbContext(_options))
            {
                // O estado no banco continua válido
                Assert.Equal(50, context.Contas.First().Saldo);
            }
        }

        // --- I: ISOLAMENTO (Teste de Concorrência Real) ---
        // Este teste simula dois usuários acessando o mesmo registro no SQL Server ao mesmo tempo
        [Fact]
        public async Task Isolamento_TransacoesConcorrentes_DevemSerSeguras()
        {
            // Arrange
            using (var context = new BancoSqlDbContext(_options))
            {
                context.Contas.Add(new ContaBancaria { Titular = "Concorrente", Saldo = 100 });
                context.SaveChanges();
            }

            // Act: Dispara duas threads paralelas tentando sacar a mesma conta
            var task1 = Task.Run(() => RealizarSaque(1, 80));
            var task2 = Task.Run(() => RealizarSaque(1, 80));

            await Task.WhenAll(task1, task2);

            // Assert
            using (var context = new BancoSqlDbContext(_options))
            {
                var conta = context.Contas.Find(1);                
                Assert.True(conta.Saldo >= 0, $"Saldo ficou negativo: {conta.Saldo}. Isolamento falhou.");
            }
        }

        private void RealizarSaque(int id, decimal valor)
        {
            using (var context = new BancoSqlDbContext(_options))
            {
                // Nível Serializable garante o maior isolamento (bloqueia a linha)
                using (var transaction = context.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        var conta = context.Contas.Find(id);
                        if (conta.Saldo >= valor)
                        {
                            conta.Debitar(valor);
                            context.SaveChanges();
                            transaction.Commit();
                        }
                    }
                    catch
                    {
                        // Pode ocorrer Deadlock ou erro de concorrência, que é esperado e seguro (melhor erro que dado corrompido)
                        transaction.Rollback();
                    }
                }
            }
        }

        // --- D: DURABILIDADE ---
        [Fact]
        public void Durabilidade_DadosPersistemAposMorteDoContexto()
        {
            // Act
            using (var context = new BancoSqlDbContext(_options))
            {
                using (var transaction = context.Database.BeginTransaction())
                {
                    context.Contas.Add(new ContaBancaria { Titular = "Dados Preciosos", Saldo = 1000000 });
                    context.SaveChanges();
                    transaction.Commit(); // Commit físico no disco do SQL Server
                }
            }

            // Assert
            // Criamos um NOVO contexto (simulando que a aplicação reiniciou)
            using (var novoContext = new BancoSqlDbContext(_options))
            {
                var conta = novoContext.Contas.FirstOrDefault(c => c.Titular == "Dados Preciosos");
                Assert.NotNull(conta);
                Assert.Equal(1000000, conta.Saldo);
            }
        }
    }
}