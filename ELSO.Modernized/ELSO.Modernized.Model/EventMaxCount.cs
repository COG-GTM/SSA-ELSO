using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELSO.Modernized.Model
{
    [Table("EVNT_PRSN_ROLE_MAX_CNT")]
    public class EventMaxCount : BaseEntity
    {
        [Key]
        [Column("PRSN_ROLE_CD", Order = 0)]
        [StringLength(4)]
        public string RoleCode { get; set; } = string.Empty;

        [Key]
        [Column("EVNT_UID", Order = 1)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int EventId { get; set; }

        [Column("MAX_PRSN_CNT")]
        public int eventMaxCount { get; set; }

        public virtual Event Event { get; set; } = null!;

        public virtual Role Role { get; set; } = null!;
    }
}
