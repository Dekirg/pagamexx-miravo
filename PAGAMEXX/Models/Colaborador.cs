using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PAGAMEXX.Models
{
    [Table("Colaboradores")]
    public class Colaborador
    {
        [Key]
        public int IdColaborador { get; set; }

        public int IdEmpresa { get; set; }

        [Required]
        [StringLength(20)]
        public string Documento { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string NombresCompletos { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Cargo { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal SueldoBase { get; set; }

        [Required]
        [StringLength(50)]
        public string RegimenPension { get; set; } = "ONP (13%)";

        public DateTime FechaIngreso { get; set; } = DateTime.Now;

        public bool EstadoActivo { get; set; } = true;
    }
}