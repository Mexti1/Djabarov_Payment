using System;
using System.Data.Entity;

namespace Djabarov_Payment
{
    /// <summary>
    /// Контекст базы данных (Singleton)
    /// </summary>
    public class Entities : DbContext
    {
        private static Entities _context;

        public Entities()
            : base("name=DefaultConnection") // Строка подключения из App.config
        {
        }

        /// <summary>
        /// Возвращает общий экземпляр контекста (Singleton)
        /// </summary>
        public static Entities GetContext()
        {
            if (_context == null)
                _context = new Entities();

            return _context;
        }

        // 🔹 Таблицы базы данных — классы уже существуют в ADO.NET модели
        public virtual DbSet<User> Users { get; set; }
        public virtual DbSet<Category> Category { get; set; }
        public virtual DbSet<Payment> Payment { get; set; }
    }
}
