using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELSO.Modernized.Model
{
    [Table("PRSN_ROLE_CD_REF")]
    public class Role : BaseEntity
    {
        public Role()
        {
            RoleEventCount = new HashSet<EventMaxCount>();
            Registrations = new HashSet<Registration>();
            PersonRoles = new HashSet<PersonRole>();
            Attendances = new HashSet<Attendance>();
        }

        [Key]
        [StringLength(4)]
        [Column("PRSN_ROLE_CD")]
        public string Code { get; set; } = string.Empty;

        [Column("EVNT_SCP_SW")]
        public bool IsEventRole { get; set; }

        [Required]
        [StringLength(254)]
        [Column("PRSN_ROLE_CDESC")]
        public string Description { get; set; } = string.Empty;

        [Column("EFF_STDTM", TypeName = "datetime2")]
        public DateTime StartDate { get; set; }

        [Column("EFF_ENDTM", TypeName = "datetime2")]
        public DateTime? EndDate { get; set; }

        public virtual ICollection<EventMaxCount> RoleEventCount { get; set; }

        public virtual ICollection<Registration> Registrations { get; set; }

        public virtual ICollection<PersonRole> PersonRoles { get; set; }

        public virtual ICollection<Attendance> Attendances { get; set; }
    }
}
