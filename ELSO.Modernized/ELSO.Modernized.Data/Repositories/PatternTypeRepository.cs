using System.Linq;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Data.Repositories
{
    public class PatternTypeRepository : Repository<PatternType>
    {
        public PatternTypeRepository(ELSODbContext context)
            : base(context)
        {
        }

        public PatternType? GetByDescription(string desc)
        {
            var type = _context.PatternTypes
               .Where(s => s.PatternDescp.ToLower() == desc.ToLower())
               .FirstOrDefault();
            return type;
        }
    }
}
