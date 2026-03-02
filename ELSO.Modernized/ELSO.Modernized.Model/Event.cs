using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELSO.Modernized.Model
{
    [Table("EVNT")]
    public class Event : BaseEntity
    {
        public Event()
        {
            EventMaxCount = new HashSet<EventMaxCount>();
            Registrations = new HashSet<Registration>();
            Patterns = new HashSet<Pattern>();
            Sessions = new HashSet<Session>();
        }

        [Key]
        [Column("EVNT_UID")]
        public int Id { get; set; }

        [Column("CNCLN_DTM", TypeName = "datetime2")]
        public DateTime? CancellationDate { get; set; }

        [Required]
        [StringLength(150)]
        [Column("EVNT_NM")]
        public string EventName { get; set; } = string.Empty;

        [StringLength(4)]
        [Column("EVNT_TYP_CD")]
        public string? ETypeCode { get; set; }

        [StringLength(254)]
        [Column("EVNT_DESC")]
        public string? EventDescription { get; set; }

        public virtual ICollection<EventMaxCount> EventMaxCount { get; set; }

        public virtual ICollection<Registration> Registrations { get; set; }

        public virtual ICollection<Pattern> Patterns { get; set; }

        public virtual ICollection<Session> Sessions { get; set; }

        public virtual EventType? EventType { get; set; }
    }
}
