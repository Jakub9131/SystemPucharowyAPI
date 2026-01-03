using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using SystemPucharowyAPI.Data;
using SystemPucharowyAPI.Models;

namespace SystemPucharowyAPI.GraphQL
{
    public class Mutation
    {
        

        public async Task<User> Register([Service] AppDbContext context, string firstName, string lastName, string email, string password)
        {
            var user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                PasswordHash = password
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }

        public async Task<string?> Login([Service] AppDbContext context, [Service] IConfiguration config, string email, string password)
        {
            var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == password);
            if (user == null) return null;

            var key = Encoding.ASCII.GetBytes(config.GetSection("JwtSettings:Secret").Value!);
            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email)
                }),
                Expires = DateTime.UtcNow.AddDays(7),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

       

        public async Task<Tournament> CreateTournament([Service] AppDbContext context, string name)
        {
            var tournament = new Tournament { Name = name, StartDate = DateTime.UtcNow, Status = "Created" };
            context.Tournaments.Add(tournament);
            await context.SaveChangesAsync();
            return tournament;
        }

        public async Task<Tournament?> AddParticipant([Service] AppDbContext context, int tournamentId, int userId)
        {
            var tournament = await context.Tournaments.Include(t => t.Participants).FirstOrDefaultAsync(t => t.Id == tournamentId);
            var user = await context.Users.FindAsync(userId);

            if (tournament != null && user != null)
            {
                tournament.Participants.Add(user);
                await context.SaveChangesAsync();
            }
            return tournament;
        }

        public async Task<Bracket?> StartTournament([Service] AppDbContext context, int tournamentId)
        {
            var tournament = await context.Tournaments.Include(t => t.Participants).FirstOrDefaultAsync(t => t.Id == tournamentId);
            if (tournament == null || tournament.Participants.Count < 2)
                throw new Exception("Potrzeba co najmniej 2 uczestników.");

            var bracket = new Bracket { TournamentId = tournamentId };
            context.Brackets.Add(bracket);

            var participants = tournament.Participants.ToList();
            for (int i = 0; i < participants.Count - 1; i += 2)
            {
                context.Matches.Add(new Match
                {
                    Round = 1,
                    Player1Id = participants[i].Id,
                    Player2Id = participants[i + 1].Id,
                    Bracket = bracket
                });
            }

            tournament.Status = "Ongoing";
            await context.SaveChangesAsync();
            return bracket;
        }

        

        public async Task<Match?> PlayMatch([Service] AppDbContext context, int matchId, int winnerId)
        {
            var match = await context.Matches
                .Include(m => m.Bracket)
                .ThenInclude(b => b!.Matches)
                .FirstOrDefaultAsync(m => m.Id == matchId);

            if (match == null) throw new Exception("Mecz nie istnieje.");

            
            match.WinnerId = winnerId;
            await context.SaveChangesAsync();

            
            var currentRound = match.Round;
            var bracketMatches = match.Bracket!.Matches
                .Where(m => m.Round == currentRound)
                .OrderBy(m => m.Id)
                .ToList();

            int matchIndex = bracketMatches.IndexOf(match);

            
            Match? siblingMatch = (matchIndex % 2 == 0)
                ? bracketMatches.ElementAtOrDefault(matchIndex + 1)
                : bracketMatches.ElementAtOrDefault(matchIndex - 1);

            
            if (siblingMatch != null && siblingMatch.WinnerId != null)
            {
                var alreadyExists = match.Bracket.Matches
                    .Any(m => m.Round == currentRound + 1 &&
                         ((m.Player1Id == match.WinnerId && m.Player2Id == siblingMatch.WinnerId) ||
                          (m.Player1Id == siblingMatch.WinnerId && m.Player2Id == match.WinnerId)));

                if (!alreadyExists)
                {
                    context.Matches.Add(new Match
                    {
                        Round = currentRound + 1,
                        BracketId = match.BracketId,
                        Player1Id = match.WinnerId,
                        Player2Id = siblingMatch.WinnerId
                    });
                    await context.SaveChangesAsync();
                }
            }

            return match;
        }

        public async Task<Tournament?> FinishTournament([Service] AppDbContext context, int tournamentId)
        {
            var tournament = await context.Tournaments.FindAsync(tournamentId);
            if (tournament != null)
            {
                tournament.Status = "Finished";
                await context.SaveChangesAsync();
            }
            return tournament;
        }
    }
}