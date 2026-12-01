using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Home;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class HomeService : IHomeService
    {
        private readonly ApplicationDbContext dbContext;

        public HomeService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<HomeViewModel> GetUserRoomsAsync(string userId)
        {
            var chatRooms = await this.dbContext.ChatRoomsUsers
                .AsNoTracking()
                .Where(cu => cu.ChatUserId == userId)
                .Join(
                    this.dbContext.ChatRooms,
                    cu => cu.ChatRoomId,
                    c => c.Id,
                    (cu, c) => c)
                .OrderBy(c => c.Id)
                .Select(c => new ChatRoomModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Owner = c.Owner.UserName,
                    OwnerId = c.OwnerId,
                })
                .ToListAsync();

            return new HomeViewModel
            {
                ChatRooms = chatRooms,
            };
        }
    }
}
