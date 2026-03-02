using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELSO.Modernized.Model
{
    [Table("PRSN")]
    public class Person : BaseEntity
    {
        public Person()
        {
            Registrations = new HashSet<Registration>();
            PersonRoles = new HashSet<PersonRole>();
            Attendances = new HashSet<Attendance>();
            Organization = "SSA";
        }

        [Key]
        [Column("PRSN_UID")]
        public int Id { get; set; }

        [Required]
        [StringLength(62), Column("ORG_NM")]
        public string Organization { get; set; }

        [Required]
        [StringLength(62), Column("FNM")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(62), Column("LNM")]
        public string LastName { get; set; } = string.Empty;

        [StringLength(126), Column("EMAILADDR")]
        public string? Email { get; set; }

        [StringLength(30), Column("PHNNUM")]
        public string? Phone { get; set; }

        public bool LGCY_ADMINR_SW { get; set; }

        [StringLength(6)]
        public string? SSA_PIN { get; set; }

        public virtual ICollection<Registration> Registrations { get; set; }

        public virtual ICollection<PersonRole> PersonRoles { get; set; }

        public virtual ICollection<Attendance> Attendances { get; set; }
    }
}
