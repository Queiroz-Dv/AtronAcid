using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace AtronAcid
{ 
    public class ContaBancaria
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Titular { get; set; }

        public decimal Saldo { get; set; }

        // Regra de consistência
        public void Debitar(decimal valor)
        {
            if (Saldo - valor < 0) throw new InvalidOperationException("Saldo insuficiente.");
            Saldo -= valor;
        }

        public void Creditar(decimal valor) => Saldo += valor;
    }

    // 2. O Contexto
    public class BancoSqlDbContext : DbContext
    {
        public DbSet<ContaBancaria> Contas { get; set; }

        public BancoSqlDbContext(DbContextOptions<BancoSqlDbContext> options) : base(options) { }
    }
}
