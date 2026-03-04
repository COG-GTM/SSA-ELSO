using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventService.Model;

[Table("EVNT_TYP_CD_REF")]
public partial class EventType : BaseEntity
{
    public EventType()
    {
        Events = new HashSet<Event>();
    }

    [Key]
    [StringLength(4)]
    [Column("EVNT_TYP_CD")]
    public string ETypeCode { get; set; } = string.Empty;

    [Required]
    [StringLength(254)]
    [Column("EVNT_TYP_CDESC")]
    public string EventDescp { get; set; } = string.Empty;

    [Column("EFF_STDTM", TypeName = "datetime2")]
    public DateTime StartDate { get; set; }

    [Column("EFF_ENDTM", TypeName = "datetime2")]
    public DateTime? EndDate { get; set; }

    public virtual ICollection<Event> Events { get; set; }
}
