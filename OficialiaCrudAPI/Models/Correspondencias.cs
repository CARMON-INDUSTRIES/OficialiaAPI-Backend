using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OficialiaCrudAPI.Models
{
    public class Correspondencias  
    {
        [MaxLength(450)]
        public string? CreadorId { get; set; }

        [MaxLength(256)]
        public string? CreadorNombre { get; set; }

        [MaxLength(250)]
        public string? CreadorArea { get; set; }

        [Key]
        public int Id { get; set; }

        public DateTimeOffset? FechaEnvio { get; set; }

        public DateTimeOffset? FechaCambioEstado { get; set; }

        [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string? TipoDocumento { get; set; }

    [System.ComponentModel.DataAnnotations.MaxLength(250)]
    public string? Calle { get; set; }

    [System.ComponentModel.DataAnnotations.MaxLength(50)]
    public string? Telefono { get; set; }

    public int Folio { get; set; }

        public DateTime Fecha { get; set; }

        public string Dependencia { get; set; }

        public string Remitente { get; set; }

        public string CargoRemitente { get; set; }

        public string Asunto { get; set; }

        public string Destinatario { get; set; }

        public string CargoDestinatario { get; set; }

        public string Documento { get; set; }

        public string? Respuesta { get; set; }

        public int? RespuestaCorrecta { get; set; }
        [ForeignKey("RespuestaCorrecta")]
        public virtual Respuesta? Respuestas { get; set; }

        public DateTime? FechaTerminacion { get; set; }


        [ForeignKey("AreaNavigation")]
        public int Area { get; set; }

        public Area AreaNavigation { get; set; }

        [ForeignKey("ComunidadNavigation")]
        public int Comunidad { get; set; }

        public Comunidades ComunidadNavigation { get; set; }

        [ForeignKey("ImportanciaNavigation")]
        public int Importancia { get; set; }

        public Importancia ImportanciaNavigation { get; set; }

        [ForeignKey("StatusNavigation")]
        public int Status { get; set; }

        public Status StatusNavigation { get; set; }

    }
}
