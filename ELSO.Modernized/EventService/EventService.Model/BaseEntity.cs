using System.ComponentModel.DataAnnotations.Schema;

namespace EventService.Model;

public abstract class BaseEntity
{
    public BaseEntity()
    {
        CreatedDate = DateTime.Now;
        ModifiedDate = DateTime.Now;
    }

    [Column("INSRT_TS", TypeName = "datetime2")]
    public DateTime CreatedDate { get; set; }

    [Column("LU_TS", TypeName = "datetime2")]
    public DateTime ModifiedDate { get; set; }
}
