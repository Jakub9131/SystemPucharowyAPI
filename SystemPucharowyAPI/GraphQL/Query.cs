using System.Security.Claims;
using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using SystemPucharowyAPI.Data;
using SystemPucharowyAPI.Models;

namespace SystemPucharowyAPI.GraphQL
{
    public class Query
    {
        
        public IQueryable<Tournament> GetTournaments([Service] AppDbContext context)
        {
            return context.Tournaments
                .Include(t => t.Participants)
                .Include(t => t.Bracket)
                    .ThenInclude(b => b!.Matches);
        }

        
        public IQueryable<User> GetUsers([Service] AppDbContext context) => context.Users;

        
        [Authorize]
        public async Task<List<Match>> GetMyMatches(
            [Service] AppDbContext context,
            ClaimsPrincipal claimsPrincipal)
        {
            
            var userIdClaim = claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                throw new GraphQLException("Nieautoryzowany dostęp lub brak ID w tokenie.");
            }

            
            return await context.Matches
                .Include(m => m.Player1)
                .Include(m => m.Player2)
                .Include(m => m.Winner)
                .Include(m => m.Bracket)
                    .ThenInclude(b => b.Tournament)
                .Where(m => m.Player1Id == userId || m.Player2Id == userId)
                .ToListAsync();
        }
    }
}