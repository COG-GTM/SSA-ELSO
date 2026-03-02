using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELSO.Modernized.Model
{
    [Table("RCURPATRN")]
    public class Pattern : BaseEntity
    {
        public Pattern()
        {
            Sessions = new HashSet<Session>();
        }

        [Key]
        [Column("RCURPATRN_UID")]
        public int Id { get; set; }

        [Column("EFF_STDTM", TypeName = "datetime2")]
        public DateTime StartDate { get; set; }

        [Column("RCURPSINTVL_CNT")]
        public int PatternStartCount { get; set; }

        [Column("RCURPATRN_CNT")]
        public int PatternCount { get; set; }

        [Column("EFF_ENDTM", TypeName = "datetime2")]
        public DateTime? EndDate { get; set; }

        [Column("CNCLD_DTM", TypeName = "datetime2")]
        public DateTime? CancellationDate { get; set; }

        [Column("RCURPATRN_TYP_UID")]
        public int PatternTypeId { get; set; }

        [Column("EVNT_UID")]
        public int EventId { get; set; }

        public virtual Event Event { get; set; } = null!;

        public virtual ICollection<Session> Sessions { get; set; }

        public virtual PatternType PatternType { get; set; } = null!;
    }
}
