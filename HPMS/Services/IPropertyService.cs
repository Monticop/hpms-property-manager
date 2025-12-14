// Services/IPropertyService.cs
using HPMS.Areas.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Services
{
    public interface IPropertyService
    {
        Task<List<Property>> GetPropertiesByUserAsync(string userId, HPMS.Areas.Identity.Data.UserRole role);
        Task<Property> GetPropertyByIdAsync(int id);
        Task CreatePropertyAsync(Property property);
        Task UpdatePropertyAsync(Property property);
        Task<List<Unit>> GetUnitsByPropertyAsync(int propertyId);
    }

    public class PropertyService : IPropertyService
    {
        private readonly ApplicationDbContext _context;

        public PropertyService(ApplicationDbContext context)
        {
            _context = context;
        }

        // UPDATE: Use the same fully qualified name in the implementation
        public async Task<List<Property>> GetPropertiesByUserAsync(string userId, HPMS.Areas.Identity.Data.UserRole role)
        {
            var query = _context.Properties
                .Include(p => p.Units)
                .Include(p => p.Owner)
                .AsQueryable();

            return role switch
            {
                HPMS.Areas.Identity.Data.UserRole.PropertyOfficer => await query.Where(p => p.SiteAssignedId.ToString() == userId).ToListAsync(),
                HPMS.Areas.Identity.Data.UserRole.Supervisor => await query.Where(p => p.SiteAssigned.SupervisorId == userId).ToListAsync(),
                HPMS.Areas.Identity.Data.UserRole.Tenant => await query.Where(p => p.Units.Any(u => u.TenantId == userId)).ToListAsync(),
                HPMS.Areas.Identity.Data.UserRole.Owner => await query.Where(p => p.OwnerId == userId).ToListAsync(),
                _ => await query.ToListAsync() // SuperAdmin and Manager see all
            };
        }

        // In your IPropertyService implementation, make sure to handle null cases:
        public async Task<Property> GetPropertyByIdAsync(int id)
        {
            var property = await _context.Properties.FindAsync(id);
            if (property == null)
            {
                // Return a default value or throw appropriate exception
                throw new ArgumentException($"Property with ID {id} not found");
                // OR return null if your method signature allows it (use Property? return type)
            }
            return property;
        }

        public async Task CreatePropertyAsync(Property property)
        {
            _context.Properties.Add(property);
            await _context.SaveChangesAsync();
        }

        public async Task UpdatePropertyAsync(Property property)
        {
            _context.Properties.Update(property);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Unit>> GetUnitsByPropertyAsync(int propertyId)
        {
            return await _context.Units
                .Include(u => u.Tenant)
                .Where(u => u.PropertyId == propertyId)
                .ToListAsync();
        }
    }
}