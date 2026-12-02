using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PAGAMEXX.Models
{
    [Table("RecibosHonorarios")]
    public class ReciboHonorario
    {
        [Key]
        public int IdRecibo { get; set; }

        public int IdEmpresa { get; set; } = 1;

        [Required]
        [StringLength(20)]
        public string SerieNumero { get; set; } = string.Empty; // Ej: E001-12

        [Required]
        [StringLength(20)]
        public string RucEmisor { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string NombreEmisor { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Concepto { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18, 2)")]
        public decimal MontoTotal { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Retencion { get; set; } // 8% si supera S/ 1,500

        [Column(TypeName = "decimal(18, 2)")]
        public decimal MontoNeto { get; set; }

        public DateTime FechaEmision { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string EstadoPago { get; set; } = "Pagado";
    }
}
