using Microsoft.AspNetCore.Http;

namespace ELSO.Modernized.Web.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string GetPin()
        {
            var name = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
            return name?.Split('\\').LastOrDefault() ?? string.Empty;
        }
    }
}
