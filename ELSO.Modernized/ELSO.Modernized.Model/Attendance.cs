using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELSO.Modernized.Model
{
    [Table("PRSRPRTCPN")]
    public class Attendance : BaseEntity
    {
        [Key]
        [Column("PRSRPRTCPN_UID")]
        public int Id { get; set; }

        [Column("RCURPATRN_SESN_UID")]
        public int SessionId { get; set; }

        [Column("PRTCPG_PRSN_ID")]
        public int PersonId { get; set; }

        [Required]
        [StringLength(4)]
        [Column("PRSN_ROLE_CD")]
        public string RoleCode { get; set; } = string.Empty;

        [Column("PRTCPD_DTM", TypeName = "datetime2")]
        public DateTime ParticipatedDate { get; set; }

        public virtual Person Person { get; set; } = null!;

        public virtual Role Role { get; set; } = null!;

        public virtual Session Session { get; set; } = null!;
    }
}
