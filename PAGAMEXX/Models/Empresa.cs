using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PAGAMEXX.Models
{
    [Table("Empresa")]
    public class Empresa
    {
        [Key]
        public int IdEmpresa { get; set; }

        [Required]
        [StringLength(20)]
        public string RUC { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string RazonSocial { get; set; } = string.Empty;

        [StringLength(255)]
        public string? Direccion { get; set; }

        public bool Estado { get; set; } = true;

        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}