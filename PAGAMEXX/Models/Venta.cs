using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PAGAMEXX.Models
{
    [Table("Venta")]
    public class Venta
    {
        [Key]
        public int IdVenta { get; set; }

        [Required]
        public int IdEmpresa { get; set; }

        [Required(ErrorMessage = "El nombre o Razón Social del cliente es obligatorio.")]
        [StringLength(150, ErrorMessage = "El cliente no puede superar los 150 caracteres.")]
        public string Cliente { get; set; } = string.Empty;

        [StringLength(11, MinimumLength = 11, ErrorMessage = "El RUC debe tener exactamente 11 dígitos.")]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "El RUC debe tener exactamente 11 dígitos numéricos.")]
        public string? RucCliente { get; set; }

        [Required(ErrorMessage = "El tipo de comprobante es obligatorio.")]
        [StringLength(50)]
        public string TipoComprobante { get; set; } = "Factura";

        [Required(ErrorMessage = "El número de comprobante es obligatorio.")]
        [StringLength(20, ErrorMessage = "El número de comprobante no puede superar los 20 caracteres.")]
        public string NumeroComprobante { get; set; } = string.Empty;

        [Required(ErrorMessage = "La fecha de emisión es obligatoria.")]
        public DateTime FechaEmision { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MontoBase { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Igv { get; set; }

        [Required(ErrorMessage = "El monto total es obligatorio.")]
        [Range(0.01, 999999999.99, ErrorMessage = "El monto total debe ser mayor a S/ 0.00.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal MontoTotal { get; set; }

        [StringLength(20)]
        public string Estado { get; set; } = "Emitido";

        [ForeignKey("IdEmpresa")]
        public virtual Empresa? Empresa { get; set; }
    }
}
