using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema; // 👈 добавь это

namespace Djabarov_Payment
{
    [Table("Payment")] // 👈 указываем явное имя таблицы в БД
    public partial class Payment
    {
        public int ID { get; set; }
        public int CategoryID { get; set; }
        public int UserID { get; set; }
        public System.DateTime Date { get; set; }
        public string Name { get; set; }
        public int Num { get; set; }
        public decimal Price { get; set; }

        public virtual Category Category { get; set; }
        public virtual User User { get; set; }
    }
}
