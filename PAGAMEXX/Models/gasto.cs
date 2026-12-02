using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PAGAMEXX.Models
{
    [Table("Gasto")]
    public class Gasto
    {
        [Key]
        public int IdGasto { get; set; }

        public int IdEmpresa { get; set; }

        [Required]
        [StringLength(150)]
        public string Concepto { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Proveedor { get; set; } = string.Empty;

        [Column(TypeName = "decimal(10, 2)")]
        public decimal Monto { get; set; }

        public DateTime FechaPago { get; set; }

        [StringLength(50)]
        public string Categoria { get; set; } = "Operativo";
    }
}
